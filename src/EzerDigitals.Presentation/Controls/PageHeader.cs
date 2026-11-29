using System.Windows;
using System.Windows.Controls;

namespace EzerDigitals.Presentation.Controls;

/// <summary>
/// Standard page heading: a title, an optional subtitle and, as content, an optional set of
/// right-aligned page actions (buttons, search box, ...). Styled in <c>Resources/Styles/Controls.xaml</c>.
/// </summary>
public class PageHeader : ContentControl
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(PageHeader), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
        nameof(Subtitle), typeof(string), typeof(PageHeader), new PropertyMetadata(null));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Subtitle
    {
        get => (string?)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }
}
