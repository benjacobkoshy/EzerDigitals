using System.Text;

namespace EzerDigitals.Core.Services;

/// <summary>Writes rupee amounts in words using the Indian numbering system (lakh, crore).</summary>
public static class AmountInWords
{
    private static readonly string[] Ones =
    [
        "Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten",
        "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen",
    ];

    private static readonly string[] Tens =
        ["", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety"];

    /// <summary>For example 1234.50 → "Rupees One Thousand Two Hundred Thirty Four and Fifty Paise Only".</summary>
    public static string ToIndianRupees(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        amount = InvoiceCalculator.RoundMoney(amount);
        var rupees = (long)decimal.Truncate(amount);
        var paise = (int)((amount - rupees) * 100);

        var text = new StringBuilder("Rupees ");
        text.Append(ToWords(rupees));
        if (paise > 0)
        {
            text.Append(" and ").Append(ToWords(paise)).Append(" Paise");
        }

        return text.Append(" Only").ToString();
    }

    internal static string ToWords(long number)
    {
        if (number == 0)
        {
            return Ones[0];
        }

        var parts = new List<string>();
        AppendGroup(parts, number / 10_000_000, "Crore");
        number %= 10_000_000;
        AppendGroup(parts, number / 100_000, "Lakh");
        number %= 100_000;
        AppendGroup(parts, number / 1_000, "Thousand");
        number %= 1_000;
        AppendGroup(parts, number / 100, "Hundred");
        number %= 100;

        if (number > 0)
        {
            parts.Add(BelowHundred((int)number));
        }

        return string.Join(' ', parts);
    }

    private static void AppendGroup(List<string> parts, long value, string unit)
    {
        if (value <= 0)
        {
            return;
        }

        // Only the crore group can exceed 99 (e.g. "One Hundred Twenty Crore"), so recurse for it.
        parts.Add(value >= 100 ? ToWords(value) : BelowHundred((int)value));
        parts.Add(unit);
    }

    private static string BelowHundred(int value) =>
        value < 20 ? Ones[value] : Tens[value / 10] + (value % 10 > 0 ? " " + Ones[value % 10] : string.Empty);
}
