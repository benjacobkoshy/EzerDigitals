using CommunityToolkit.Mvvm.ComponentModel;
using EzerDigitals.Core.Enums;

namespace EzerDigitals.Presentation.ViewModels.Jobs;

/// <summary>A toggleable status chip in the job listing's filter bar.</summary>
public sealed partial class StatusFilterOption(JobStatus status) : ObservableObject
{
    public JobStatus Status { get; } = status;

    public string DisplayName { get; } = status.ToDisplayName();

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
