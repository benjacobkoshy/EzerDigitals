namespace EzerDigitals.Core.Entities;

/// <summary>A spare part used on a technician job.</summary>
public sealed class JobPart
{
    public int Id { get; set; }

    public int TechnicianJobId { get; set; }

    public string? PartCode { get; set; }

    public string PartName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public string? Description { get; set; }

    public decimal UnitPrice { get; set; }

    public DateTime CreatedAt { get; set; }

    public decimal LineTotal => Quantity * UnitPrice;
}
