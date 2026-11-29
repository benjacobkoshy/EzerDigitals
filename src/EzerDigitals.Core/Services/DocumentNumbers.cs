using System.Globalization;

namespace EzerDigitals.Core.Services;

/// <summary>Formats of generated document numbers and the sequence each one draws from.</summary>
public static class DocumentNumbers
{
    public const string JobSequence = "Job";
    public const string CustomerSequence = "Customer";

    public static string FormatJobNumber(long value) => string.Create(CultureInfo.InvariantCulture, $"JOB-{value:D5}");

    public static string FormatCustomerCode(long value) => string.Create(CultureInfo.InvariantCulture, $"CUS-{value:D5}");

    /// <summary>The Indian financial year (April–March) containing the date, e.g. "2026-27".</summary>
    public static string FinancialYear(DateTime date)
    {
        var startYear = date.Month >= 4 ? date.Year : date.Year - 1;
        return string.Create(CultureInfo.InvariantCulture, $"{startYear}-{(startYear + 1) % 100:D2}");
    }

    /// <summary>Invoice numbers restart every financial year, as is usual for GST invoices.</summary>
    public static string InvoiceSequence(DateTime invoiceDate) => "Invoice/" + FinancialYear(invoiceDate);

    public static string FormatInvoiceNumber(DateTime invoiceDate, long value) =>
        string.Create(CultureInfo.InvariantCulture, $"INV/{FinancialYear(invoiceDate)}/{value:D4}");
}
