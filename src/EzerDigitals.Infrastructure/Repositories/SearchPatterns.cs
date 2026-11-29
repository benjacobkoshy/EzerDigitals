using System.Text;

namespace EzerDigitals.Infrastructure.Repositories;

/// <summary>Builds SQL LIKE patterns from user-typed search text.</summary>
internal static class SearchPatterns
{
    public const string EscapeCharacter = "\\";

    /// <summary>A "contains" pattern with LIKE wildcards in the input escaped.</summary>
    public static string Contains(string term)
    {
        var escaped = new StringBuilder(term.Length + 2).Append('%');
        foreach (var c in term)
        {
            if (c is '%' or '_' or '\\')
            {
                escaped.Append('\\');
            }

            escaped.Append(c);
        }

        return escaped.Append('%').ToString();
    }

    /// <summary>
    /// When the input looks like a phone number ("98765 43210", "+91 98765"), returns a pattern over
    /// its digits so it matches stored 10-digit numbers. Otherwise returns null.
    /// </summary>
    public static string? MobileContains(string term)
    {
        var digits = new StringBuilder();
        foreach (var c in term)
        {
            if (char.IsAsciiDigit(c))
            {
                digits.Append(c);
            }
            else if (c is not (' ' or '-' or '+'))
            {
                return null;
            }
        }

        if (digits.Length == 0)
        {
            return null;
        }

        var value = digits.ToString();
        if (value.Length > 10 && value.StartsWith("91", StringComparison.Ordinal))
        {
            value = value[2..];
        }

        return "%" + value + "%";
    }
}
