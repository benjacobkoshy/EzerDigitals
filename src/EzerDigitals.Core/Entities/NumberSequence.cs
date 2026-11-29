namespace EzerDigitals.Core.Entities;

/// <summary>A named counter used to generate gap-free document numbers (jobs, customers, invoices).</summary>
public sealed class NumberSequence
{
    public string Name { get; set; } = string.Empty;

    public long NextValue { get; set; } = 1;
}
