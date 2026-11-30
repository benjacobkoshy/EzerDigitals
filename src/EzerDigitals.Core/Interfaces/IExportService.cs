using EzerDigitals.Core.DTOs;

namespace EzerDigitals.Core.Interfaces;

/// <summary>
/// Writes data out to CSV files that open in Excel. The database stays the source of truth; exports are
/// copies. Each method returns the number of data rows written.
/// </summary>
public interface IExportService
{
    Task<int> ExportJobsAsync(JobListQuery query, string filePath, CancellationToken cancellationToken = default);

    Task<int> ExportInvoicesAsync(InvoiceListQuery query, string filePath, CancellationToken cancellationToken = default);

    Task<int> ExportPaymentsAsync(string filePath, CancellationToken cancellationToken = default);

    Task<int> ExportCustomersAsync(CustomerListQuery query, string filePath, CancellationToken cancellationToken = default);
}
