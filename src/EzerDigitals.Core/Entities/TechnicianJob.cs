using EzerDigitals.Core.Enums;

namespace EzerDigitals.Core.Entities;

/// <summary>A device received from a customer for diagnosis or repair.</summary>
public sealed class TechnicianJob
{
    public int Id { get; set; }

    public string JobNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    /// <summary>Local date and time the device was received.</summary>
    public DateTime JobDate { get; set; }

    public JobStatus Status { get; set; } = JobStatus.New;

    public string? DeviceCategory { get; set; }

    public string? Brand { get; set; }

    public string? Model { get; set; }

    public string? SerialNumber { get; set; }

    public string ProblemReported { get; set; } = string.Empty;

    public string? ServiceNotes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<JobPart> Parts { get; } = [];

    public decimal PartsTotal => Parts.Sum(p => p.LineTotal);
}
