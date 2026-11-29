using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Core.Validation;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Core.Services;

/// <summary>
/// Billing use cases. A job has at most one invoice. While it is a draft it can be edited, and its
/// part lines follow the job. When it is generated (issued) it gets a financial-year invoice number,
/// the parts are copied onto it and it becomes final.
/// </summary>
public sealed partial class BillingService(
    IUnitOfWorkFactory unitOfWorkFactory,
    TimeProvider timeProvider,
    ILogger<BillingService> logger)
{
    public const string LabourLineDescription = "Labour & Service Charge";
    public const int AwaitingBillingLimit = 200;

    public async Task<PagedResult<InvoiceListItem>> SearchInvoicesAsync(InvoiceListQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        await using var unitOfWork = unitOfWorkFactory.Create();
        return await unitOfWork.Invoices.SearchAsync(query, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<JobListItem>> GetJobsAwaitingBillingAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = unitOfWorkFactory.Create();
        return await unitOfWork.Jobs.GetAwaitingBillingAsync(searchText, AwaitingBillingLimit, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Loads the billing screen for a job: its parts plus the existing draft or issued invoice, if any.</summary>
    public async Task<BillingSheet> GetBillingSheetAsync(int jobId, CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = unitOfWorkFactory.Create();

        var job = await unitOfWork.Jobs.GetReadOnlyAsync(jobId, cancellationToken).ConfigureAwait(false) ?? throw JobNotFound();
        var invoice = await unitOfWork.Invoices.GetByJobIdForUpdateAsync(jobId, cancellationToken).ConfigureAwait(false);

        if (invoice is { Status: InvoiceStatus.Issued })
        {
            // An issued invoice is final: show exactly what was billed, not the job's current parts.
            return new BillingSheet(
                job.Id, job.JobNumber, job.JobDate, job.Status, invoice.Customer.Name, invoice.Customer.MobileNumber,
                invoice.Lines.Where(l => l.LineType == InvoiceLineType.Part).OrderBy(l => l.SortOrder)
                    .Select(l => new BillingPartLine(l.ItemCode, l.Description, l.Quantity, l.UnitPrice)).ToList(),
                invoice.Id, invoice.InvoiceNumber, invoice.Status, invoice.InvoiceDate,
                invoice.LabourCharge, invoice.Discount, invoice.TaxRate, FeesOf(invoice));
        }

        var parts = job.Parts.OrderBy(p => p.Id)
            .Select(p => new BillingPartLine(p.PartCode, p.PartName, p.Quantity, p.UnitPrice))
            .ToList();

        if (invoice is not null)
        {
            return new BillingSheet(
                job.Id, job.JobNumber, job.JobDate, job.Status, job.Customer.Name, job.Customer.MobileNumber, parts,
                invoice.Id, invoice.InvoiceNumber, invoice.Status, invoice.InvoiceDate,
                invoice.LabourCharge, invoice.Discount, invoice.TaxRate, FeesOf(invoice));
        }

        var settings = await unitOfWork.ShopSettings.GetAsync(cancellationToken).ConfigureAwait(false);
        return new BillingSheet(
            job.Id, job.JobNumber, job.JobDate, job.Status, job.Customer.Name, job.Customer.MobileNumber, parts,
            null, null, null, null, 0m, 0m, settings.DefaultTaxRate, []);
    }

    /// <summary>Saves the bill as an editable draft.</summary>
    public Task<InvoiceSaveResult> SaveDraftAsync(SaveInvoiceRequest request, CancellationToken cancellationToken = default) =>
        SaveAsync(request, issue: false, cancellationToken);

    /// <summary>Saves and issues the bill: assigns the invoice number and makes it final.</summary>
    public Task<InvoiceSaveResult> GenerateAsync(SaveInvoiceRequest request, CancellationToken cancellationToken = default) =>
        SaveAsync(request, issue: true, cancellationToken);

    /// <summary>Builds a printable preview from unsaved values, without saving anything.</summary>
    public async Task<InvoiceDocument> CreatePreviewAsync(SaveInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await using var unitOfWork = unitOfWorkFactory.Create();
        var job = await unitOfWork.Jobs.GetReadOnlyAsync(request.JobId, cancellationToken).ConfigureAwait(false) ?? throw JobNotFound();
        var existing = await unitOfWork.Invoices.GetByJobIdForUpdateAsync(request.JobId, cancellationToken).ConfigureAwait(false);
        if (existing is { Status: InvoiceStatus.Issued })
        {
            return await GetInvoiceDocumentAsync(unitOfWork, existing.Id, cancellationToken).ConfigureAwait(false);
        }

        EnsureValid(request, job.PartsTotal);
        var settings = await unitOfWork.ShopSettings.GetAsync(cancellationToken).ConfigureAwait(false);

        var preview = new Invoice
        {
            Customer = job.Customer,
            TechnicianJob = job,
            InvoiceDate = timeProvider.GetLocalNow().DateTime,
        };
        Apply(preview, job, request);

        return ToDocument(preview, ShopSettingsService.ToProfile(settings));
    }

    public async Task<InvoiceDocument> GetInvoiceDocumentAsync(int invoiceId, CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = unitOfWorkFactory.Create();
        return await GetInvoiceDocumentAsync(unitOfWork, invoiceId, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<InvoiceDocument> GetInvoiceDocumentAsync(IUnitOfWork unitOfWork, int invoiceId, CancellationToken cancellationToken)
    {
        var invoice = await unitOfWork.Invoices.GetReadOnlyAsync(invoiceId, cancellationToken).ConfigureAwait(false)
            ?? throw new BusinessRuleException("This invoice could not be found. Refresh the list and try again.");
        var settings = await unitOfWork.ShopSettings.GetAsync(cancellationToken).ConfigureAwait(false);
        return ToDocument(invoice, ShopSettingsService.ToProfile(settings));
    }

    private async Task<InvoiceSaveResult> SaveAsync(SaveInvoiceRequest request, bool issue, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await using var unitOfWork = unitOfWorkFactory.Create();
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var job = await unitOfWork.Jobs.GetReadOnlyAsync(request.JobId, cancellationToken).ConfigureAwait(false) ?? throw JobNotFound();
        EnsureValid(request, job.PartsTotal);

        var invoice = await unitOfWork.Invoices.GetByJobIdForUpdateAsync(request.JobId, cancellationToken).ConfigureAwait(false);
        if (invoice is { Status: InvoiceStatus.Issued })
        {
            throw new BusinessRuleException($"Invoice {invoice.InvoiceNumber} has already been generated for this job and can no longer be changed.");
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var nowLocal = timeProvider.GetLocalNow().DateTime;

        if (invoice is null)
        {
            invoice = new Invoice { CreatedAt = nowUtc, TechnicianJobId = job.Id };
            unitOfWork.Invoices.Add(invoice);
        }

        invoice.CustomerId = job.CustomerId;
        invoice.InvoiceDate = nowLocal;
        invoice.UpdatedAt = nowUtc;
        Apply(invoice, job, request);

        if (issue)
        {
            if (invoice.GrandTotal <= 0)
            {
                throw new BusinessRuleException("The bill total is ₹0.00. Add parts, a labour fee or other fees before generating the bill.");
            }

            var number = await unitOfWork.Sequences
                .NextValueAsync(DocumentNumbers.InvoiceSequence(nowLocal), cancellationToken)
                .ConfigureAwait(false);
            invoice.InvoiceNumber = DocumentNumbers.FormatInvoiceNumber(nowLocal, number);
            invoice.Status = InvoiceStatus.Issued;
            invoice.PaymentStatus = PaymentStatus.Unpaid;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        if (issue)
        {
            LogInvoiceIssued(invoice.InvoiceNumber!, job.JobNumber, invoice.GrandTotal);
        }
        else
        {
            LogDraftSaved(job.JobNumber);
        }

        return new InvoiceSaveResult(invoice.Id, invoice.Status, invoice.InvoiceNumber, invoice.InvoiceDate);
    }

    /// <summary>Copies the job's parts and the requested fees onto the invoice and recalculates its totals.</summary>
    private static void Apply(Invoice invoice, TechnicianJob job, SaveInvoiceRequest request)
    {
        invoice.Lines.Clear();
        var sortOrder = 0;

        foreach (var part in job.Parts.OrderBy(p => p.Id))
        {
            invoice.Lines.Add(new InvoiceLine
            {
                LineType = InvoiceLineType.Part,
                SortOrder = sortOrder++,
                ItemCode = part.PartCode,
                Description = part.PartName,
                Quantity = part.Quantity,
                UnitPrice = part.UnitPrice,
            });
        }

        foreach (var fee in request.OtherFees)
        {
            invoice.Lines.Add(new InvoiceLine
            {
                LineType = InvoiceLineType.Fee,
                SortOrder = sortOrder++,
                Description = TextInput.Required(fee.Name),
                Quantity = 1,
                UnitPrice = InvoiceCalculator.RoundMoney(fee.Amount),
            });
        }

        var totals = InvoiceCalculator.Calculate(
            partsSubtotal: invoice.Lines.Where(l => l.LineType == InvoiceLineType.Part).Sum(l => l.LineTotal),
            labourCharge: request.LabourCharge,
            otherFeesTotal: invoice.Lines.Where(l => l.LineType == InvoiceLineType.Fee).Sum(l => l.LineTotal),
            discount: request.Discount,
            taxRatePercent: request.TaxRate);

        invoice.LabourCharge = totals.LabourCharge;
        invoice.SubTotal = totals.SubTotal;
        invoice.Discount = totals.Discount;
        invoice.TaxRate = totals.TaxRate;
        invoice.TaxAmount = totals.TaxAmount;
        invoice.GrandTotal = totals.GrandTotal;
    }

    private static InvoiceDocument ToDocument(Invoice invoice, ShopProfile shop)
    {
        var lines = new List<InvoiceDocumentLine>();
        var number = 1;

        foreach (var line in invoice.Lines.Where(l => l.LineType == InvoiceLineType.Part).OrderBy(l => l.SortOrder))
        {
            lines.Add(new InvoiceDocumentLine(number++, line.Description, line.ItemCode, line.Quantity, line.UnitPrice));
        }

        if (invoice.LabourCharge > 0)
        {
            lines.Add(new InvoiceDocumentLine(number++, LabourLineDescription, null, 1, invoice.LabourCharge));
        }

        foreach (var line in invoice.Lines.Where(l => l.LineType == InvoiceLineType.Fee).OrderBy(l => l.SortOrder))
        {
            lines.Add(new InvoiceDocumentLine(number++, line.Description, null, line.Quantity, line.UnitPrice));
        }

        var totals = InvoiceCalculator.Calculate(
            invoice.Lines.Where(l => l.LineType == InvoiceLineType.Part).Sum(l => l.LineTotal),
            invoice.LabourCharge,
            invoice.Lines.Where(l => l.LineType == InvoiceLineType.Fee).Sum(l => l.LineTotal),
            invoice.Discount,
            invoice.TaxRate);

        var job = invoice.TechnicianJob;
        var device = job is null
            ? null
            : TextInput.Clean(string.Join(' ', new[] { job.DeviceCategory, job.Brand, job.Model }.Where(s => !string.IsNullOrWhiteSpace(s))));

        return new InvoiceDocument(
            shop,
            IsDraft: invoice.Status != InvoiceStatus.Issued,
            invoice.InvoiceNumber,
            invoice.InvoiceDate,
            job?.JobNumber,
            device,
            invoice.Customer.CustomerCode,
            invoice.Customer.Name,
            invoice.Customer.MobileNumber,
            invoice.Customer.Address,
            lines,
            totals,
            AmountInWords.ToIndianRupees(totals.GrandTotal));
    }

    private static List<FeeLine> FeesOf(Invoice invoice) =>
        invoice.Lines.Where(l => l.LineType == InvoiceLineType.Fee).OrderBy(l => l.SortOrder)
            .Select(l => new FeeLine(l.Description, l.LineTotal)).ToList();

    private static void EnsureValid(SaveInvoiceRequest request, decimal partsSubtotal)
    {
        var errors = InvoiceValidator.Validate(request, partsSubtotal);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    private static BusinessRuleException JobNotFound() =>
        new("This job could not be found. It may have been removed. Refresh the list and try again.");

    [LoggerMessage(Level = LogLevel.Information, Message = "Invoice {InvoiceNumber} generated for job {JobNumber} (total {GrandTotal})")]
    private partial void LogInvoiceIssued(string invoiceNumber, string jobNumber, decimal grandTotal);

    [LoggerMessage(Level = LogLevel.Information, Message = "Draft bill saved for job {JobNumber}")]
    private partial void LogDraftSaved(string jobNumber);
}
