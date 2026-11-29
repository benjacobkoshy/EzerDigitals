using EzerDigitals.Core.Validation;

namespace EzerDigitals.Core.Exceptions;

/// <summary>Input failed validation. Each error names the field it applies to.</summary>
public sealed class ValidationException : BusinessRuleException
{
    public ValidationException(IReadOnlyList<ValidationError> errors)
        : base(BuildMessage(errors))
    {
        Errors = errors;
    }

    public IReadOnlyList<ValidationError> Errors { get; }

    private static string BuildMessage(IReadOnlyList<ValidationError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return "Please correct the following:\n" + string.Join('\n', errors.Select(e => "• " + e.Message).Distinct());
    }
}
