using System.Text;

namespace EzerDigitals.Core.Validation;

/// <summary>Indian mobile number rules.</summary>
public static class MobileNumber
{
    /// <summary>
    /// Accepts common ways of writing an Indian mobile number ("98765 43210", "+91-98765-43210",
    /// "098765 43210") and returns the canonical 10-digit form. Valid numbers start with 6, 7, 8 or 9.
    /// </summary>
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var trimmed = input.Trim();
        var digits = new StringBuilder(trimmed.Length);
        for (var i = 0; i < trimmed.Length; i++)
        {
            var c = trimmed[i];
            if (char.IsAsciiDigit(c))
            {
                digits.Append(c);
            }
            else if (!IsSeparator(c) && !(c == '+' && i == 0))
            {
                return false;
            }
        }

        var value = digits.ToString();
        if (value.Length == 12 && value.StartsWith("91", StringComparison.Ordinal))
        {
            value = value[2..];
        }
        else if (value.Length == 11 && value[0] == '0')
        {
            value = value[1..];
        }

        if (value.Length != 10 || value[0] < '6')
        {
            return false;
        }

        normalized = value;
        return true;
    }

    /// <summary>Formats a 10-digit number for display, e.g. "98765 43210".</summary>
    public static string Format(string? mobileNumber) =>
        mobileNumber is { Length: 10 } ? $"{mobileNumber[..5]} {mobileNumber[5..]}" : mobileNumber ?? string.Empty;

    private static bool IsSeparator(char c) => c is ' ' or '-' or '(' or ')' or '.';
}
