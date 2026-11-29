using EzerDigitals.Core.Enums;

namespace EzerDigitals.Core.Entities;

/// <summary>
/// A part or fee on an invoice. Parts are copied from the job, so later changes to the job do not
/// alter an issued invoice.
/// </summary>
public sealed class InvoiceLine
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }

    public InvoiceLineType LineType { get; set; }

    public int SortOrder { get; set; }

    public string? ItemCode { get; set; }

    public string Description { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal => Quantity * UnitPrice;
}
