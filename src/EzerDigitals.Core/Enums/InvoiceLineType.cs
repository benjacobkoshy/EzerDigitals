namespace EzerDigitals.Core.Enums;

public enum InvoiceLineType
{
    /// <summary>A spare part copied from the technician job.</summary>
    Part = 0,

    /// <summary>An additional fee or surcharge, e.g. shop supplies or an urgent-service charge.</summary>
    Fee = 1,
}
