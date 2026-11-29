namespace EzerDigitals.Core.Services;

internal static class TextInput
{
    /// <summary>Trims the value. Returns null when it is empty or whitespace.</summary>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Trims a required value. Validation guarantees it is not empty.</summary>
    public static string Required(string? value) => value?.Trim() ?? string.Empty;
}
