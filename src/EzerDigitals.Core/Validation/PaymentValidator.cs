using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;

namespace EzerDigitals.Core.Validation;

/// <summary>Business validation for recording a payment.</summary>
public static class PaymentValidator
{
    public static IReadOnlyList<ValidationError> Validate(RecordPaymentRequest request, decimal balanceDue)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new ValidationErrorList();

        if (request.Amount <= 0)
        {
            errors.Add(nameof(request.Amount), "Payment amount must be greater than zero.");
        }
        else if (request.Amount > balanceDue)
        {
            errors.Add(nameof(request.Amount), $"Payment amount cannot be more than the balance due ({balanceDue.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}).");
        }

        if (!Enum.IsDefined(request.Method))
        {
            errors.Add(nameof(request.Method), "Select a valid payment method.");
        }

        errors.MaxLength(nameof(request.ReferenceNumber), request.ReferenceNumber, FieldLengths.ReferenceNumber, "Reference number");
        return errors;
    }
}
