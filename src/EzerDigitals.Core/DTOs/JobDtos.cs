using EzerDigitals.Core.Enums;

namespace EzerDigitals.Core.DTOs;

/// <summary>Search criteria for the technician job listing.</summary>
/// <param name="SearchText">Matches job number, customer name or mobile number.</param>
/// <param name="Statuses">Only jobs in these statuses. Empty means all statuses.</param>
public sealed record JobListQuery(string? SearchText, IReadOnlyCollection<JobStatus> Statuses, int Page = 1, int PageSize = 50);

/// <summary>A row in the job listing.</summary>
public sealed record JobListItem(
    int Id,
    string JobNumber,
    string CustomerName,
    string MobileNumber,
    JobStatus Status,
    string ProblemReported,
    string? Comments,
    DateTime JobDate,
    bool HasIssuedInvoice);

/// <summary>Everything needed to edit a job.</summary>
public sealed record JobDetails(
    int Id,
    string JobNumber,
    DateTime JobDate,
    JobStatus Status,
    string CustomerCode,
    string CustomerName,
    string MobileNumber,
    string? Address,
    string? DeviceCategory,
    string? Brand,
    string? Model,
    string? SerialNumber,
    string ProblemReported,
    string? ServiceNotes,
    IReadOnlyList<JobPartDetails> Parts)
{
    public decimal PartsTotal => Parts.Sum(p => p.LineTotal);
}

public sealed record JobPartDetails(int Id, string? PartCode, string PartName, int Quantity, string? Description, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}

/// <summary>Create (when <see cref="Id"/> is null) or update a job together with its customer and parts.</summary>
public sealed record SaveJobRequest
{
    public int? Id { get; init; }

    public string CustomerName { get; init; } = string.Empty;

    public string MobileNumber { get; init; } = string.Empty;

    public string? Address { get; init; }

    public JobStatus Status { get; init; } = JobStatus.New;

    public string? DeviceCategory { get; init; }

    public string? Brand { get; init; }

    public string? Model { get; init; }

    public string? SerialNumber { get; init; }

    public string ProblemReported { get; init; } = string.Empty;

    public string? ServiceNotes { get; init; }

    public IReadOnlyList<SaveJobPartRequest> Parts { get; init; } = [];
}

/// <summary>A part row. <see cref="Id"/> is null for a part that has not been saved yet.</summary>
public sealed record SaveJobPartRequest(int? Id, string? PartCode, string PartName, int Quantity, string? Description, decimal UnitPrice);

public sealed record SaveJobResult(int Id, string JobNumber, bool WasCreated);

public sealed record CustomerLookup(int Id, string CustomerCode, string Name, string MobileNumber, string? Address);
