using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;

namespace EzerDigitals.Core.Validation;

/// <summary>Business validation for creating and updating technician jobs.</summary>
public static class JobValidator
{
    public const int MaxQuantity = 10_000;
    public const decimal MaxUnitPrice = 10_000_000m;

    public static IReadOnlyList<ValidationError> Validate(SaveJobRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new ValidationErrorList();

        errors.Required(nameof(request.CustomerName), request.CustomerName, "Customer name");
        errors.MaxLength(nameof(request.CustomerName), request.CustomerName, FieldLengths.Name, "Customer name");

        if (string.IsNullOrWhiteSpace(request.MobileNumber))
        {
            errors.Add(nameof(request.MobileNumber), "Mobile number is required.");
        }
        else if (!MobileNumber.TryNormalize(request.MobileNumber, out _))
        {
            errors.Add(nameof(request.MobileNumber), "Enter a valid 10-digit mobile number (starting with 6, 7, 8 or 9).");
        }

        errors.MaxLength(nameof(request.Address), request.Address, FieldLengths.Address, "Address");

        if (!Enum.IsDefined(request.Status))
        {
            errors.Add(nameof(request.Status), "Select a valid job status.");
        }

        errors.MaxLength(nameof(request.DeviceCategory), request.DeviceCategory, FieldLengths.DeviceField, "Device category");
        errors.MaxLength(nameof(request.Brand), request.Brand, FieldLengths.DeviceField, "Brand");
        errors.MaxLength(nameof(request.Model), request.Model, FieldLengths.DeviceField, "Model");
        errors.MaxLength(nameof(request.SerialNumber), request.SerialNumber, FieldLengths.SerialNumber, "Serial number / IMEI");

        errors.Required(nameof(request.ProblemReported), request.ProblemReported, "Problem reported");
        errors.MaxLength(nameof(request.ProblemReported), request.ProblemReported, FieldLengths.ProblemReported, "Problem reported");
        errors.MaxLength(nameof(request.ServiceNotes), request.ServiceNotes, FieldLengths.ServiceNotes, "Service notes");

        for (var i = 0; i < request.Parts.Count; i++)
        {
            ValidatePart(errors, i, request.Parts[i]);
        }

        return errors;
    }

    /// <summary>The property name used for an error on a part row, e.g. <c>Parts[2].Quantity</c>.</summary>
    public static string PartPropertyName(int index, string property) =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{nameof(SaveJobRequest.Parts)}[{index}].{property}");

    private static void ValidatePart(ValidationErrorList errors, int index, SaveJobPartRequest part)
    {
        var row = $"Part {index + 1}";

        errors.Required(PartPropertyName(index, nameof(part.PartName)), part.PartName, $"{row}: part name");
        errors.MaxLength(PartPropertyName(index, nameof(part.PartName)), part.PartName, FieldLengths.Name, $"{row}: part name");
        errors.MaxLength(PartPropertyName(index, nameof(part.PartCode)), part.PartCode, FieldLengths.Code, $"{row}: part ID");
        errors.MaxLength(PartPropertyName(index, nameof(part.Description)), part.Description, FieldLengths.PartDescription, $"{row}: description");

        if (part.Quantity <= 0)
        {
            errors.Add(PartPropertyName(index, nameof(part.Quantity)), $"{row}: quantity must be greater than zero.");
        }
        else if (part.Quantity > MaxQuantity)
        {
            errors.Add(PartPropertyName(index, nameof(part.Quantity)), $"{row}: quantity cannot exceed {MaxQuantity:N0}.");
        }

        if (part.UnitPrice < 0)
        {
            errors.Add(PartPropertyName(index, nameof(part.UnitPrice)), $"{row}: unit price cannot be negative.");
        }
        else if (part.UnitPrice > MaxUnitPrice)
        {
            errors.Add(PartPropertyName(index, nameof(part.UnitPrice)), $"{row}: unit price is too large.");
        }
    }
}
