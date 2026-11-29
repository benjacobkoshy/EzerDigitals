namespace EzerDigitals.Core.Enums;

/// <summary>Lifecycle of a technician job. Stored by name in the database.</summary>
public enum JobStatus
{
    New = 0,
    Diagnosing = 1,
    InProgress = 2,
    WaitingForParts = 3,
    WaitingForApproval = 4,
    Ready = 5,
    Completed = 6,
    Halted = 7,
    Cancelled = 8,
    Closed = 9,
}
