using CommunityToolkit.Mvvm.ComponentModel;
using EzerDigitals.Core.DTOs;

namespace EzerDigitals.Presentation.ViewModels.Jobs;

/// <summary>An editable row in the job form's parts grid.</summary>
public sealed partial class JobPartRowViewModel : ValidatableObservableObject
{
    public JobPartRowViewModel()
    {
        Quantity = 1;
    }

    public JobPartRowViewModel(JobPartDetails part)
    {
        ArgumentNullException.ThrowIfNull(part);

        Id = part.Id;
        PartCode = part.PartCode;
        PartName = part.PartName;
        Quantity = part.Quantity;
        Description = part.Description;
        UnitPrice = part.UnitPrice;
    }

    /// <summary>Database id, or null for a row that has not been saved yet.</summary>
    public int? Id { get; }

    /// <summary>True for a row added in this session (not yet saved); the view focuses its Part Name box.</summary>
    public bool IsNewRow => Id is null;

    /// <summary>True once the user has edited this row, so its validation errors may be shown.</summary>
    public bool IsTouched { get; private set; }

    [ObservableProperty]
    public partial string? PartCode { get; set; }

    [ObservableProperty]
    public partial string? PartName { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LineTotal))]
    public partial int Quantity { get; set; }

    [ObservableProperty]
    public partial string? Description { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LineTotal))]
    public partial decimal UnitPrice { get; set; }

    public decimal LineTotal => Quantity * UnitPrice;

    public SaveJobPartRequest ToRequest() => new(Id, PartCode, PartName ?? string.Empty, Quantity, Description, UnitPrice);

    internal void SetErrors(IEnumerable<(string PropertyName, string Message)> errors) => ReplaceErrors(errors);

    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (e.PropertyName is nameof(PartCode) or nameof(PartName) or nameof(Quantity) or nameof(Description) or nameof(UnitPrice))
        {
            IsTouched = true;
        }

        base.OnPropertyChanged(e);
    }
}
