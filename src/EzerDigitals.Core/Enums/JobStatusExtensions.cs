namespace EzerDigitals.Core.Enums;

public static class JobStatusExtensions
{
    /// <summary>All statuses in workflow order.</summary>
    public static IReadOnlyList<JobStatus> All { get; } = Enum.GetValues<JobStatus>();

    /// <summary>Statuses in which a job's work is finished and it can be billed.</summary>
    public static IReadOnlyList<JobStatus> Billable { get; } = [JobStatus.Ready, JobStatus.Completed, JobStatus.Closed];

    /// <summary>Statuses that count as finished work on the dashboard.</summary>
    public static IReadOnlyList<JobStatus> Finished { get; } = [JobStatus.Completed, JobStatus.Closed];

    /// <summary>Statuses in which the job is still with the workshop and needs attention.</summary>
    public static IReadOnlyList<JobStatus> Pending { get; } =
    [
        JobStatus.New, JobStatus.Diagnosing, JobStatus.InProgress, JobStatus.WaitingForParts,
        JobStatus.WaitingForApproval, JobStatus.Halted,
    ];

    public static string ToDisplayName(this JobStatus status) => status switch
    {
        JobStatus.New => "New",
        JobStatus.Diagnosing => "Diagnosing",
        JobStatus.InProgress => "In Progress",
        JobStatus.WaitingForParts => "Waiting for Parts",
        JobStatus.WaitingForApproval => "Waiting for Approval",
        JobStatus.Ready => "Ready",
        JobStatus.Completed => "Completed",
        JobStatus.Halted => "Halted",
        JobStatus.Cancelled => "Cancelled",
        JobStatus.Closed => "Closed",
        _ => status.ToString(),
    };
}
