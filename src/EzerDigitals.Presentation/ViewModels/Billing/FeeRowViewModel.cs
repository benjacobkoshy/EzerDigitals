using CommunityToolkit.Mvvm.ComponentModel;
using EzerDigitals.Core.DTOs;

namespace EzerDigitals.Presentation.ViewModels.Billing;

/// <summary>An "other fee / surcharge" line on the billing screen.</summary>
public sealed partial class FeeRowViewModel : ObservableObject
{
    public FeeRowViewModel(string name, decimal amount)
    {
        Name = name;
        Amount = amount;
    }

    [ObservableProperty]
    public partial string Name { get; set; }

    [ObservableProperty]
    public partial decimal Amount { get; set; }

    public FeeLine ToFeeLine() => new(Name, Amount);
}
