namespace EzerDigitals.Core.Validation;

/// <summary>A single validation failure.</summary>
/// <param name="PropertyName">
/// The request property that failed, e.g. <c>CustomerName</c>. Part rows use <c>Parts[index].Property</c>.
/// </param>
/// <param name="Message">A message written for shop staff.</param>
public sealed record ValidationError(string PropertyName, string Message);
