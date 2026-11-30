using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;

namespace EzerDigitals.Core.Validation;

/// <summary>Business validation for customer details.</summary>
public static class CustomerValidator
{
    public static IReadOnlyList<ValidationError> Validate(SaveCustomerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new ValidationErrorList();

        errors.Required(nameof(request.Name), request.Name, "Customer name");
        errors.MaxLength(nameof(request.Name), request.Name, FieldLengths.Name, "Customer name");

        if (string.IsNullOrWhiteSpace(request.MobileNumber))
        {
            errors.Add(nameof(request.MobileNumber), "Mobile number is required.");
        }
        else if (!MobileNumber.TryNormalize(request.MobileNumber, out _))
        {
            errors.Add(nameof(request.MobileNumber), "Enter a valid 10-digit mobile number (starting with 6, 7, 8 or 9).");
        }

        if (!string.IsNullOrWhiteSpace(request.AlternateMobileNumber))
        {
            if (!MobileNumber.TryNormalize(request.AlternateMobileNumber, out var alternate))
            {
                errors.Add(nameof(request.AlternateMobileNumber), "Enter a valid 10-digit alternate mobile number, or leave it blank.");
            }
            else if (MobileNumber.TryNormalize(request.MobileNumber, out var primary) && primary == alternate)
            {
                errors.Add(nameof(request.AlternateMobileNumber), "The alternate number is the same as the main mobile number.");
            }
        }

        errors.MaxLength(nameof(request.Address), request.Address, FieldLengths.Address, "Address");
        return errors;
    }
}
