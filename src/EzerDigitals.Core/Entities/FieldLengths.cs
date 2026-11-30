namespace EzerDigitals.Core.Entities;

/// <summary>Maximum text lengths, shared by validation and the database schema.</summary>
public static class FieldLengths
{
    public const int Code = 30;
    public const int Name = 100;
    public const int MobileNumber = 15;
    public const int Address = 300;
    public const int DeviceField = 100;
    public const int SerialNumber = 50;
    public const int ProblemReported = 2000;
    public const int ServiceNotes = 4000;
    public const int PartDescription = 500;
    public const int Phone = 30;
    public const int Email = 100;
    public const int Gstin = 15;
    public const int InvoiceFooter = 300;
    public const int ReferenceNumber = 100;
}
