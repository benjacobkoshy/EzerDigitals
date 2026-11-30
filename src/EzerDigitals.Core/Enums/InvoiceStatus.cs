namespace EzerDigitals.Core.Enums;

/// <summary>A draft can still be edited. An issued invoice is final and has an invoice number.</summary>
public enum InvoiceStatus
{
    Draft = 0,
    Issued = 1,
}
