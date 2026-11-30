using EzerDigitals.Core.Enums;

namespace EzerDigitals.Core.Entities;

/// <summary>Money received against an invoice.</summary>
public sealed class Payment
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public DateTime PaymentDate { get; set; }

    public string? ReferenceNumber { get; set; }
}
