namespace EzerDigitals.Core.Entities;

/// <summary>A shop customer. Customers are identified by their (normalised) mobile number.</summary>
public sealed class Customer
{
    public int Id { get; set; }

    public string CustomerCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Ten-digit Indian mobile number without country code or spaces.</summary>
    public string MobileNumber { get; set; } = string.Empty;

    public string? AlternateMobileNumber { get; set; }

    public string? Address { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<TechnicianJob> Jobs { get; } = [];
}
