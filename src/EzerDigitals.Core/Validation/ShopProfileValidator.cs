using System.Text.RegularExpressions;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;

namespace EzerDigitals.Core.Validation;

public static partial class ShopProfileValidator
{
    public static IReadOnlyList<ValidationError> Validate(ShopProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var errors = new ValidationErrorList();

        errors.Required(nameof(profile.ShopName), profile.ShopName, "Shop name");
        errors.MaxLength(nameof(profile.ShopName), profile.ShopName, FieldLengths.Name, "Shop name");
        errors.MaxLength(nameof(profile.Address), profile.Address, FieldLengths.Address, "Address");
        errors.MaxLength(nameof(profile.Phone), profile.Phone, FieldLengths.Phone, "Phone");
        errors.MaxLength(nameof(profile.Email), profile.Email, FieldLengths.Email, "Email");
        errors.MaxLength(nameof(profile.InvoiceFooter), profile.InvoiceFooter, FieldLengths.InvoiceFooter, "Invoice footer");

        if (!string.IsNullOrWhiteSpace(profile.Gstin) && !GstinPattern().IsMatch(profile.Gstin.Trim().ToUpperInvariant()))
        {
            errors.Add(nameof(profile.Gstin), "GSTIN must be 15 characters, e.g. 32ABCDE1234F1Z5.");
        }

        if (profile.DefaultTaxRate is < 0 or > 100)
        {
            errors.Add(nameof(profile.DefaultTaxRate), "Default GST rate must be between 0% and 100%.");
        }

        return errors;
    }

    [GeneratedRegex("^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$", RegexOptions.CultureInvariant)]
    private static partial Regex GstinPattern();
}
