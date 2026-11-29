using EzerDigitals.Core.Enums;

namespace EzerDigitals.Core.Entities;

/// <summary>
/// A bill. It is usually raised for a technician job, but <see cref="TechnicianJobId"/> is optional so
/// that counter sales can be billed in future. A draft has no number. An issued invoice is final.
/// </summary>
public sealed class Invoice
{
    public int Id { get; set; }

    /// <summary>Assigned when the invoice is issued, e.g. <c>INV/2026-27/0001</c>. Null while a draft.</summary>
    public string? InvoiceNumber { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public int? TechnicianJobId { get; set; }

    public TechnicianJob? TechnicianJob { get; set; }

    /// <summary>Local date and time of the invoice (the issue date once issued).</summary>
    public DateTime InvoiceDate { get; set; }

    public decimal LabourCharge { get; set; }

    /// <summary>Parts + labour + other fees, before discount and tax.</summary>
    public decimal SubTotal { get; set; }

    public decimal Discount { get; set; }

    /// <summary>GST rate in percent, e.g. 18.</summary>
    public decimal TaxRate { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal GrandTotal { get; set; }

    /// <summary>Total of all payments recorded against this invoice. Kept in step with <see cref="Payments"/> by the payment service.</summary>
    public decimal AmountPaid { get; set; }

    public decimal BalanceDue => GrandTotal - AmountPaid;

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<InvoiceLine> Lines { get; } = [];

    public List<Payment> Payments { get; } = [];
}
