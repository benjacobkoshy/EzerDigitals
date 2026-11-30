using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EzerDigitals.Infrastructure.Repositories;

internal sealed class TechnicianJobRepository(ApplicationDbContext context) : ITechnicianJobRepository
{
    public const int MaxPageSize = 500;

    public async Task<PagedResult<JobListItem>> SearchAsync(JobListQuery query, CancellationToken cancellationToken)
    {
        var jobs = context.TechnicianJobs.AsNoTracking();

        if (query.Statuses.Count > 0)
        {
            var statuses = query.Statuses.Distinct().ToList();
            jobs = jobs.Where(j => statuses.Contains(j.Status));
        }

        jobs = ApplySearch(jobs, query.SearchText);

        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var totalCount = await jobs.CountAsync(cancellationToken).ConfigureAwait(false);
        var lastPage = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var page = Math.Clamp(query.Page, 1, lastPage);

        var items = await Project(jobs
                .OrderByDescending(j => j.JobDate)
                .ThenByDescending(j => j.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new PagedResult<JobListItem>(items, totalCount, page, pageSize);
    }

    public Task<TechnicianJob?> GetForUpdateAsync(int id, CancellationToken cancellationToken) =>
        context.TechnicianJobs
            .Include(j => j.Customer)
            .Include(j => j.Parts)
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

    public Task<TechnicianJob?> GetReadOnlyAsync(int id, CancellationToken cancellationToken) =>
        context.TechnicianJobs
            .AsNoTracking()
            .Include(j => j.Customer)
            .Include(j => j.Parts)
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

    public async Task<IReadOnlyList<JobListItem>> GetAwaitingBillingAsync(string? searchText, int maxResults, CancellationToken cancellationToken)
    {
        var jobs = ApplySearch(AwaitingBilling(), searchText);

        return await Project(jobs
                .OrderByDescending(j => j.JobDate)
                .ThenByDescending(j => j.Id)
                .Take(maxResults))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<int> CountAwaitingBillingAsync(CancellationToken cancellationToken) =>
        AwaitingBilling().CountAsync(cancellationToken);

    public async Task<IReadOnlyList<JobStatusCount>> CountByStatusAsync(CancellationToken cancellationToken)
    {
        var counts = await context.TechnicianJobs
            .AsNoTracking()
            .GroupBy(j => j.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return counts.Select(c => new JobStatusCount(c.Status, c.Count)).ToList();
    }

    public async Task<IReadOnlyList<TechnicianJob>> ListForExportAsync(JobListQuery query, CancellationToken cancellationToken)
    {
        var jobs = context.TechnicianJobs.AsNoTracking();
        if (query.Statuses.Count > 0)
        {
            var statuses = query.Statuses.Distinct().ToList();
            jobs = jobs.Where(j => statuses.Contains(j.Status));
        }

        return await ApplySearch(jobs, query.SearchText)
            .Include(j => j.Customer)
            .Include(j => j.Parts)
            .AsSplitQuery()
            .OrderByDescending(j => j.JobDate)
            .ThenByDescending(j => j.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public void Add(TechnicianJob job) => context.TechnicianJobs.Add(job);

    private IQueryable<TechnicianJob> AwaitingBilling()
    {
        var billable = JobStatusExtensions.Billable.ToList();
        return context.TechnicianJobs
            .AsNoTracking()
            .Where(j => billable.Contains(j.Status))
            .Where(j => !context.Invoices.Any(i => i.TechnicianJobId == j.Id && i.Status == InvoiceStatus.Issued));
    }

    private static IQueryable<TechnicianJob> ApplySearch(IQueryable<TechnicianJob> jobs, string? searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return jobs;
        }

        var term = searchText.Trim();
        var pattern = SearchPatterns.Contains(term);
        var mobilePattern = SearchPatterns.MobileContains(term) ?? pattern;

        return jobs.Where(j =>
            EF.Functions.Like(j.JobNumber, pattern, SearchPatterns.EscapeCharacter)
            || EF.Functions.Like(j.Customer.Name, pattern, SearchPatterns.EscapeCharacter)
            || EF.Functions.Like(j.Customer.MobileNumber, mobilePattern, SearchPatterns.EscapeCharacter));
    }

    private IQueryable<JobListItem> Project(IQueryable<TechnicianJob> jobs) =>
        jobs.Select(j => new JobListItem(
            j.Id,
            j.JobNumber,
            j.Customer.Name,
            j.Customer.MobileNumber,
            j.Status,
            j.ProblemReported,
            j.ServiceNotes,
            j.JobDate,
            context.Invoices.Any(i => i.TechnicianJobId == j.Id && i.Status == InvoiceStatus.Issued)));
}
