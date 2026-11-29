using System.Globalization;

namespace EzerDigitals.Presentation;

/// <summary>Indian formatting conventions: rupee symbol, lakh/crore digit grouping and day-first dates.</summary>
public static class Formatting
{
    public static CultureInfo India { get; } = CultureInfo.GetCultureInfo("en-IN");

    public const string DateFormat = "dd-MMM-yyyy";

    public const string DateTimeFormat = "dd-MMM-yyyy hh:mm tt";

    /// <summary>For example 123456.5 → "₹1,23,456.50".</summary>
    public static string Money(decimal amount) => amount.ToString("C2", India);

    public static string Date(DateTime value) => value.ToString(DateFormat, India);

    public static string DateTime(DateTime value) => value.ToString(DateTimeFormat, India);

    public static string Percent(decimal rate) => rate.ToString("0.##", India) + "%";
}
