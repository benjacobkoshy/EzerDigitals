namespace EzerDigitals.Core.Validation;

/// <summary>Small helper for building validation results.</summary>
internal sealed class ValidationErrorList : List<ValidationError>
{
    public void Add(string propertyName, string message) => Add(new ValidationError(propertyName, message));

    public void Required(string propertyName, string? value, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Add(propertyName, $"{label} is required.");
        }
    }

    public void MaxLength(string propertyName, string? value, int maxLength, string label)
    {
        if (value is not null && value.Trim().Length > maxLength)
        {
            Add(propertyName, $"{label} cannot be longer than {maxLength} characters.");
        }
    }

    public void NotNegative(string propertyName, decimal value, string label)
    {
        if (value < 0)
        {
            Add(propertyName, $"{label} cannot be negative.");
        }
    }
}
