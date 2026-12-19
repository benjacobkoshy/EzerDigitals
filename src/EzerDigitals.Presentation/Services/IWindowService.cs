using EzerDigitals.Core.DTOs;

namespace EzerDigitals.Presentation.Services;

/// <summary>Opens the application's secondary windows. View models use this instead of creating windows.</summary>
public interface IWindowService
{
    /// <summary>Opens the job form for a new job (<paramref name="jobId"/> null) or an existing one. Returns true if anything was saved.</summary>
    bool ShowJobEditor(int? jobId);

    /// <summary>Opens the billing screen for a job. Returns true if a draft was saved or a bill generated.</summary>
    bool ShowJobBilling(int jobId);

    /// <summary>Opens the customer form for a new customer (<paramref name="customerId"/> null) or an existing one. Returns true if saved.</summary>
    bool ShowCustomerEditor(int? customerId);

    void ShowInvoicePreview(InvoiceDocument invoice);

    void ShowJobCardPreview(JobDetails job, ShopProfile shop);
}
