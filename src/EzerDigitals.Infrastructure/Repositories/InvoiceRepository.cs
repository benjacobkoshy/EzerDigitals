using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EzerDigitals.Infrastructure.Repositories;

internal sealed class InvoiceRepository(ApplicationDbContext context) : IInvoiceRepository
{
    public async Task<PagedResult<InvoiceListItem>> SearchAsync(InvoiceListQuery query, CancellationToken cancellationToken)
    {
        var invoices = Filter(query);

        var pageSize = Math.Clamp(query.PageSize, 1, TechnicianJobRepository.MaxPageSize);
        var totalCount = await invoices.CountAsync(cancellationToken).ConfigureAwait(false);
        var lastPage = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var page = Math.Clamp(query.Page, 1, lastPage);

        var items = await Project(Order(invoices).Skip((page - 1) * pageSize).Take(pageSize))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new PagedResult<InvoiceListItem>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<InvoiceListItem>> ListForExportAsync(InvoiceListQuery query, CancellationToken cancellationToken) =>
        await Project(Order(Filter(query))).ToListAsync(cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<PaymentListItem>> ListPaymentsForExportAsync(CancellationToken cancellationToken) =>
        await context.Payments
            .AsNoTracking()
            .Join(context.Invoices, p => p.InvoiceId, i => i.Id, (p, i) => new { Payment = p, Invoice = i })
            .OrderByDescending(x => x.Payment.PaymentDate)
            .ThenByDescending(x => x.Payment.Id)
            .Select(x => new PaymentListItem(
                x.Payment.PaymentDate,
                x.Invoice.InvoiceNumber,
                x.Invoice.TechnicianJob != null ? x.Invoice.TechnicianJob.JobNumber : null,
                x.Invoice.Customer.Name,
                x.Invoice.Customer.MobileNumber,
                x.Payment.PaymentMethod,
                x.Payment.Amount,
                x.Payment.ReferenceNumber))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public Task<Invoice?> GetByJobIdForUpdateAsync(int jobId, CancellationToken cancellationToken) =>
        context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.TechnicianJobId == jobId, cancellationToken);

    public Task<Invoice?> GetReadOnlyAsync(int id, CancellationToken cancellationToken) =>
        context.Invoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .Include(i => i.TechnicianJob)
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task<Invoice?> GetWithPaymentsForUpdateAsync(int id, CancellationToken cancellationToken) =>
        context.Invoices
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task<int> CountByStatusAsync(InvoiceStatus status, CancellationToken cancellationToken) =>
        context.Invoices.CountAsync(i => i.Status == status, cancellationToken);

    public async Task<IReadOnlyList<(DateTime InvoiceDate, decimal GrandTotal)>> GetIssuedTotalsSinceAsync(DateTime since, CancellationToken cancellationToken)
    {
        // SQLite cannot SUM decimal columns exactly, so totals are summed in .NET by the caller.
        var rows = await context.Invoices
            .AsNoTracking()
            .Where(i => i.Status == InvoiceStatus.Issued && i.InvoiceDate >= since)
            .Select(i => new { i.InvoiceDate, i.GrandTotal })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows.Select(r => (r.InvoiceDate, r.GrandTotal)).ToList();
    }

    public async Task<IReadOnlyList<(decimal GrandTotal, decimal AmountPaid)>> GetOutstandingAsync(CancellationToken cancellationToken)
    {
        var rows = await context.Invoices
            .AsNoTracking()
            .Where(i => i.Status == InvoiceStatus.Issued && i.PaymentStatus != PaymentStatus.Paid)
            .Select(i => new { i.GrandTotal, i.AmountPaid })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows.Select(r => (r.GrandTotal, r.AmountPaid)).ToList();
    }

    public void Add(Invoice invoice) => context.Invoices.Add(invoice);

    public void RemovePayment(Payment payment) => context.Payments.Remove(payment);

    private IQueryable<Invoice> Filter(InvoiceListQuery query)
    {
        var invoices = context.Invoices.AsNoTracking();

        if (query.Status is { } status)
        {
            invoices = invoices.Where(i => i.Status == status);
        }

        if (query.PaymentStatus is { } paymentStatus)
        {
            invoices = invoices.Where(i => i.Status == InvoiceStatus.Issued && i.PaymentStatus == paymentStatus);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchText))
        {
            var term = query.SearchText.Trim();
            var pattern = SearchPatterns.Contains(term);
            var mobilePattern = SearchPatterns.MobileContains(term) ?? pattern;
            const string escape = SearchPatterns.EscapeCharacter;

            invoices = invoices.Where(i =>
                (i.InvoiceNumber != null && EF.Functions.Like(i.InvoiceNumber, pattern, escape))
                || (i.TechnicianJob != null && EF.Functions.Like(i.TechnicianJob.JobNumber, pattern, escape))
                || EF.Functions.Like(i.Customer.Name, pattern, escape)
                || EF.Functions.Like(i.Customer.MobileNumber, mobilePattern, escape));
        }

        return invoices;
    }

    private static IOrderedQueryable<Invoice> Order(IQueryable<Invoice> invoices) =>
        invoices.OrderByDescending(i => i.InvoiceDate).ThenByDescending(i => i.Id);

    private static IQueryable<InvoiceListItem> Project(IQueryable<Invoice> invoices) =>
        invoices.Select(i => new InvoiceListItem(
            i.Id,
            i.InvoiceNumber,
            i.Status,
            i.PaymentStatus,
            i.TechnicianJobId,
            i.TechnicianJob != null ? i.TechnicianJob.JobNumber : null,
            i.Customer.Name,
            i.Customer.MobileNumber,
            i.InvoiceDate,
            i.GrandTotal,
            i.AmountPaid));
}
