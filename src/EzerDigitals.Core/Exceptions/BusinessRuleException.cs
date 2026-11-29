namespace EzerDigitals.Core.Exceptions;

/// <summary>
/// Raised when an operation violates a business rule. Its <see cref="Exception.Message"/> is written
/// for shop staff and is safe to display in the user interface. Any other exception type is treated
/// as unexpected: it is logged in detail and the user sees a generic message instead.
/// </summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message)
        : base(message)
    {
    }

    public BusinessRuleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
