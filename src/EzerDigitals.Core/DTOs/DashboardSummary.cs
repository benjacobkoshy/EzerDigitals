using EzerDigitals.Core.Enums;

namespace EzerDigitals.Core.DTOs;

public sealed record DashboardSummary(
    int TotalJobs,
    int NewJobs,
    int InProgressJobs,
    int PendingJobs,
    int ReadyJobs,
    int CompletedJobs,
    int JobsAwaitingBilling,
    int DraftInvoices,
    int InvoicesToday,
    decimal RevenueToday,
    decimal RevenueThisMonth,
    int UnpaidInvoices,
    decimal OutstandingAmount,
    IReadOnlyList<JobStatusCount> StatusCounts,
    IReadOnlyList<JobListItem> RecentJobs);

public sealed record JobStatusCount(JobStatus Status, int Count);
