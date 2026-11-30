using System.Windows;
using System.Windows.Controls;
using EzerDigitals.Core.Enums;

namespace EzerDigitals.Presentation.Controls;

/// <summary>Rounded, colour-coded pill showing a job status. Colours are defined in <c>Resources/Styles/Badges.xaml</c>.</summary>
public class JobStatusBadge : Control
{
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(JobStatus), typeof(JobStatusBadge), new PropertyMetadata(JobStatus.New));

    public JobStatus Status
    {
        get => (JobStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }
}
