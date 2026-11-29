namespace EzerDigitals.Core.Exceptions;

/// <summary>A save would have created a duplicate of a value that must be unique (e.g. a job number).</summary>
public sealed class DuplicateRecordException : BusinessRuleException
{
    public DuplicateRecordException(Exception innerException)
        : base("This record clashes with an existing one, for example a duplicate number. Please try again.", innerException)
    {
    }
}
