using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Enums;

namespace EzerDigitals.Core.Interfaces;

public interface ICustomerRepository
{
    /// <summary>Finds a customer by normalised 10-digit mobile number (tracked for update).</summary>
    Task<Customer?> FindByMobileAsync(string mobileNumber, CancellationToken cancellationToken);

    /// <summary>Loads a customer for update (tracked).</summary>
    Task<Customer?> GetForUpdateAsync(int id, CancellationToken cancellationToken);

    Task<PagedResult<CustomerListItem>> SearchAsync(CustomerListQuery query, CancellationToken cancellationToken);

    /// <summary>Every customer matching the query (ignores paging), for export.</summary>
    Task<IReadOnlyList<CustomerListItem>> ListForExportAsync(CustomerListQuery query, CancellationToken cancellationToken);

    void Add(Customer customer);
}

public interface ITechnicianJobRepository
{
    Task<PagedResult<JobListItem>> SearchAsync(JobListQuery query, CancellationToken cancellationToken);

    /// <summary>Loads a job with its customer and parts, tracked for update.</summary>
    Task<TechnicianJob?> GetForUpdateAsync(int id, CancellationToken cancellationToken);

    /// <summary>Loads a job with its customer and parts, read-only.</summary>
    Task<TechnicianJob?> GetReadOnlyAsync(int id, CancellationToken cancellationToken);

    /// <summary>Jobs whose work is finished but which have no issued invoice yet.</summary>
    Task<IReadOnlyList<JobListItem>> GetAwaitingBillingAsync(string? searchText, int maxResults, CancellationToken cancellationToken);

    Task<int> CountAwaitingBillingAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<JobStatusCount>> CountByStatusAsync(CancellationToken cancellationToken);

    /// <summary>Every job matching the query (ignores paging) with customer and parts, read-only, for export.</summary>
    Task<IReadOnlyList<TechnicianJob>> ListForExportAsync(JobListQuery query, CancellationToken cancellationToken);

    void Add(TechnicianJob job);
}

public interface IInvoiceRepository
{
    Task<PagedResult<InvoiceListItem>> SearchAsync(InvoiceListQuery query, CancellationToken cancellationToken);

    /// <summary>The invoice raised for a job, if any, with its lines (tracked for update).</summary>
    Task<Invoice?> GetByJobIdForUpdateAsync(int jobId, CancellationToken cancellationToken);

    /// <summary>An invoice with its customer, job and lines, read-only.</summary>
    Task<Invoice?> GetReadOnlyAsync(int id, CancellationToken cancellationToken);

    Task<int> CountByStatusAsync(InvoiceStatus status, CancellationToken cancellationToken);

    /// <summary>Grand totals of invoices issued on or after the given local date-time.</summary>
    Task<IReadOnlyList<(DateTime InvoiceDate, decimal GrandTotal)>> GetIssuedTotalsSinceAsync(DateTime since, CancellationToken cancellationToken);

    /// <summary>Grand total and amount paid of every generated invoice that is not fully paid.</summary>
    Task<IReadOnlyList<(decimal GrandTotal, decimal AmountPaid)>> GetOutstandingAsync(CancellationToken cancellationToken);

    /// <summary>An invoice with its payments, tracked for update.</summary>
    Task<Invoice?> GetWithPaymentsForUpdateAsync(int id, CancellationToken cancellationToken);

    /// <summary>Every invoice matching the query (ignores paging), for export.</summary>
    Task<IReadOnlyList<InvoiceListItem>> ListForExportAsync(InvoiceListQuery query, CancellationToken cancellationToken);

    /// <summary>All payments, newest first, for the payments register export.</summary>
    Task<IReadOnlyList<PaymentListItem>> ListPaymentsForExportAsync(CancellationToken cancellationToken);

    void Add(Invoice invoice);

    void RemovePayment(Payment payment);
}

public interface IShopSettingsRepository
{
    /// <summary>The single shop settings row (tracked for update).</summary>
    Task<ShopSettings> GetAsync(CancellationToken cancellationToken);
}

public interface INumberSequenceRepository
{
    /// <summary>
    /// Reserves the next value of a named sequence. The reservation is saved together with the rest of
    /// the unit of work, so a failed save does not burn a number.
    /// </summary>
    Task<long> NextValueAsync(string sequenceName, CancellationToken cancellationToken);
}
