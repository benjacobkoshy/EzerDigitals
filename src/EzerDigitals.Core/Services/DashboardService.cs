using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Interfaces;

namespace EzerDigitals.Core.Services;

/// <summary>Figures for the dashboard.</summary>
public sealed class DashboardService(IUnitOfWorkFactory unitOfWorkFactory, TimeProvider timeProvider)
{
    public const int RecentJobCount = 8;

    public async Task<DashboardSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = unitOfWorkFactory.Create();

        var statusCounts = await unitOfWork.Jobs.CountByStatusAsync(cancellationToken).ConfigureAwait(false);
        var recent = await unitOfWork.Jobs
            .SearchAsync(new JobListQuery(null, [], 1, RecentJobCount), cancellationToken)
            .ConfigureAwait(false);
        var awaitingBilling = await unitOfWork.Jobs.CountAwaitingBillingAsync(cancellationToken).ConfigureAwait(false);
        var drafts = await unitOfWork.Invoices.CountByStatusAsync(InvoiceStatus.Draft, cancellationToken).ConfigureAwait(false);

        var now = timeProvider.GetLocalNow().DateTime;
        var today = now.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var issued = await unitOfWork.Invoices.GetIssuedTotalsSinceAsync(monthStart, cancellationToken).ConfigureAwait(false);
        var outstanding = await unitOfWork.Invoices.GetOutstandingAsync(cancellationToken).ConfigureAwait(false);

        int Count(params JobStatus[] statuses) => statusCounts.Where(c => statuses.Contains(c.Status)).Sum(c => c.Count);

        var allCounts = JobStatusExtensions.All
            .Select(s => new JobStatusCount(s, Count(s)))
            .ToList();

        return new DashboardSummary(
            TotalJobs: statusCounts.Sum(c => c.Count),
            NewJobs: Count(JobStatus.New),
            InProgressJobs: Count(JobStatus.Diagnosing, JobStatus.InProgress),
            PendingJobs: Count([.. JobStatusExtensions.Pending]),
            ReadyJobs: Count(JobStatus.Ready),
            CompletedJobs: Count([.. JobStatusExtensions.Finished]),
            JobsAwaitingBilling: awaitingBilling,
            DraftInvoices: drafts,
            InvoicesToday: issued.Count(i => i.InvoiceDate >= today),
            RevenueToday: issued.Where(i => i.InvoiceDate >= today).Sum(i => i.GrandTotal),
            RevenueThisMonth: issued.Sum(i => i.GrandTotal),
            UnpaidInvoices: outstanding.Count,
            OutstandingAmount: outstanding.Sum(i => i.GrandTotal - i.AmountPaid),
            StatusCounts: allCounts,
            RecentJobs: recent.Items);
    }
}
