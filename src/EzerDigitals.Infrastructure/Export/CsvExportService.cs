using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Infrastructure.Export;

/// <summary>Exports lists to CSV files that open directly in Excel.</summary>
internal sealed partial class CsvExportService(
    IUnitOfWorkFactory unitOfWorkFactory,
    ILogger<CsvExportService> logger) : IExportService
{
    public async Task<int> ExportJobsAsync(JobListQuery query, string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        await using var unitOfWork = unitOfWorkFactory.Create();
        var jobs = await unitOfWork.Jobs.ListForExportAsync(query, cancellationToken).ConfigureAwait(false);

        await WriteFileAsync(filePath, csv =>
        {
            csv.WriteRow("Job ID", "Date", "Customer ID", "Customer Name", "Mobile Number", "Status", "Device Category",
                "Brand", "Model", "Serial / IMEI", "Problem Reported", "Service Notes", "Parts Count", "Parts Total (INR)");

            foreach (var job in jobs)
            {
                csv.WriteText(job.JobNumber).WriteDate(job.JobDate).WriteText(job.Customer.CustomerCode)
                    .WriteText(job.Customer.Name).WriteText(job.Customer.MobileNumber).WriteText(job.Status.ToDisplayName())
                    .WriteText(job.DeviceCategory).WriteText(job.Brand).WriteText(job.Model).WriteText(job.SerialNumber)
                    .WriteText(job.ProblemReported).WriteText(job.ServiceNotes).WriteNumber(job.Parts.Count)
                    .WriteMoney(job.PartsTotal).EndRow();
            }
        }, cancellationToken).ConfigureAwait(false);

        LogExported("jobs", jobs.Count);
        return jobs.Count;
    }

    public async Task<int> ExportInvoicesAsync(InvoiceListQuery query, string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        await using var unitOfWork = unitOfWorkFactory.Create();
        var invoices = await unitOfWork.Invoices.ListForExportAsync(query, cancellationToken).ConfigureAwait(false);

        await WriteFileAsync(filePath, csv =>
        {
            csv.WriteRow("Invoice No", "Status", "Date", "Job ID", "Customer Name", "Mobile Number",
                "Grand Total (INR)", "Amount Paid (INR)", "Balance Due (INR)", "Payment Status");

            foreach (var invoice in invoices)
            {
                csv.WriteText(invoice.InvoiceNumber ?? "Draft")
                    .WriteText(invoice.Status == InvoiceStatus.Issued ? "Generated" : "Draft")
                    .WriteDate(invoice.InvoiceDate).WriteText(invoice.JobNumber).WriteText(invoice.CustomerName)
                    .WriteText(invoice.MobileNumber).WriteMoney(invoice.GrandTotal).WriteMoney(invoice.AmountPaid)
                    .WriteMoney(invoice.BalanceDue).WriteText(PaymentStatusText(invoice))
                    .EndRow();
            }
        }, cancellationToken).ConfigureAwait(false);

        LogExported("invoices", invoices.Count);
        return invoices.Count;
    }

    public async Task<int> ExportPaymentsAsync(string filePath, CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = unitOfWorkFactory.Create();
        var payments = await unitOfWork.Invoices.ListPaymentsForExportAsync(cancellationToken).ConfigureAwait(false);

        await WriteFileAsync(filePath, csv =>
        {
            csv.WriteRow("Payment Date", "Invoice No", "Job ID", "Customer Name", "Mobile Number", "Method", "Amount (INR)", "Reference");

            foreach (var payment in payments)
            {
                csv.WriteDate(payment.PaymentDate).WriteText(payment.InvoiceNumber).WriteText(payment.JobNumber)
                    .WriteText(payment.CustomerName).WriteText(payment.MobileNumber).WriteText(MethodText(payment.Method))
                    .WriteMoney(payment.Amount).WriteText(payment.ReferenceNumber).EndRow();
            }
        }, cancellationToken).ConfigureAwait(false);

        LogExported("payments", payments.Count);
        return payments.Count;
    }

    public async Task<int> ExportCustomersAsync(CustomerListQuery query, string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        await using var unitOfWork = unitOfWorkFactory.Create();
        var customers = await unitOfWork.Customers.ListForExportAsync(query, cancellationToken).ConfigureAwait(false);

        await WriteFileAsync(filePath, csv =>
        {
            csv.WriteRow("Customer ID", "Name", "Mobile Number", "Alternate Mobile", "Address", "Jobs", "Customer Since");

            foreach (var customer in customers)
            {
                csv.WriteText(customer.CustomerCode).WriteText(customer.Name).WriteText(customer.MobileNumber)
                    .WriteText(customer.AlternateMobileNumber).WriteText(customer.Address).WriteNumber(customer.JobCount)
                    .WriteDate(customer.CreatedAt.ToLocalTime()).EndRow();
            }
        }, cancellationToken).ConfigureAwait(false);

        LogExported("customers", customers.Count);
        return customers.Count;
    }

    internal static string MethodText(PaymentMethod method) => method switch
    {
        PaymentMethod.Upi => "UPI",
        PaymentMethod.BankTransfer => "Bank Transfer",
        _ => method.ToString(),
    };

    private static string PaymentStatusText(InvoiceListItem invoice) =>
        invoice.Status != InvoiceStatus.Issued
            ? string.Empty
            : invoice.PaymentStatus switch
            {
                PaymentStatus.PartiallyPaid => "Partially Paid",
                var other => other.ToString(),
            };

    /// <summary>Writes to a temporary file first and then replaces the target, so a failed export never leaves a half-written file.</summary>
    private static async Task WriteFileAsync(string filePath, Action<CsvWriter> write, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var directory = Path.GetDirectoryName(Path.GetFullPath(filePath))!;
        var tempPath = Path.Combine(directory, $".{Path.GetFileName(filePath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await using (var csv = new CsvWriter(stream))
            {
                write(csv);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempPath, filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Exported {Count} {Kind} to CSV")]
    private partial void LogExported(string kind, int count);
}
