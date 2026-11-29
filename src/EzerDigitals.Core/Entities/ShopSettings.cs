namespace EzerDigitals.Core.Entities;

/// <summary>The shop's own details, printed on every invoice. There is exactly one row.</summary>
public sealed class ShopSettings
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    public string ShopName { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    /// <summary>15-character GST identification number. Optional for unregistered shops.</summary>
    public string? Gstin { get; set; }

    /// <summary>GST rate in percent suggested for new bills.</summary>
    public decimal DefaultTaxRate { get; set; }

    public string? InvoiceFooter { get; set; }

    public DateTime UpdatedAt { get; set; }
}
