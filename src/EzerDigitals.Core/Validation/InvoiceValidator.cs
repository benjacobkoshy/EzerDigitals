using System.Globalization;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;

namespace EzerDigitals.Core.Validation;

/// <summary>Business validation for bills.</summary>
public static class InvoiceValidator
{
    public const decimal MaxAmount = 100_000_000m;

    public static IReadOnlyList<ValidationError> Validate(SaveInvoiceRequest request, decimal partsSubtotal)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new ValidationErrorList();

        errors.NotNegative(nameof(request.LabourCharge), request.LabourCharge, "Labour & service fee");
        errors.NotNegative(nameof(request.Discount), request.Discount, "Discount");

        if (request.LabourCharge > MaxAmount)
        {
            errors.Add(nameof(request.LabourCharge), "Labour & service fee is too large.");
        }

        if (request.TaxRate is < 0 or > 100)
        {
            errors.Add(nameof(request.TaxRate), "Tax rate must be between 0% and 100%.");
        }

        for (var i = 0; i < request.OtherFees.Count; i++)
        {
            var fee = request.OtherFees[i];
            var property = string.Create(CultureInfo.InvariantCulture, $"{nameof(request.OtherFees)}[{i}]");
            var label = string.Create(CultureInfo.InvariantCulture, $"Other fee {i + 1}");

            errors.Required(property, fee.Name, $"{label}: a name");
            errors.MaxLength(property, fee.Name, FieldLengths.Name, $"{label}: the name");

            if (fee.Amount < 0)
            {
                errors.Add(property, $"{label}: the amount cannot be negative.");
            }
            else if (fee.Amount > MaxAmount)
            {
                errors.Add(property, $"{label}: the amount is too large.");
            }
        }

        if (errors.Count == 0)
        {
            var subTotal = partsSubtotal + request.LabourCharge + request.OtherFees.Sum(f => f.Amount);
            if (request.Discount > subTotal)
            {
                errors.Add(nameof(request.Discount), "Discount cannot be more than the bill subtotal.");
            }
        }

        return errors;
    }
}
