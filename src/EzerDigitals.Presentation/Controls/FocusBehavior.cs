using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace EzerDigitals.Presentation.Controls;

/// <summary>
/// <c>FocusOnLoad="True"</c> puts the keyboard focus in the element when it first appears, e.g. the
/// Part Name box of a newly added part row.
/// </summary>
public static class FocusBehavior
{
    public static readonly DependencyProperty FocusOnLoadProperty = DependencyProperty.RegisterAttached(
        "FocusOnLoad",
        typeof(bool),
        typeof(FocusBehavior),
        new PropertyMetadata(false, OnFocusOnLoadChanged));

    public static bool GetFocusOnLoad(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(FocusOnLoadProperty);
    }

    public static void SetFocusOnLoad(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FocusOnLoadProperty, value);
    }

    private static void OnFocusOnLoadChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element || e.NewValue is not true)
        {
            return;
        }

        element.Loaded += OnLoaded;
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        var element = (FrameworkElement)sender;
        element.Loaded -= OnLoaded;

        // Wait until layout has finished so the element can actually take focus.
        element.Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            element.Focus();
            if (element is TextBox textBox)
            {
                textBox.SelectAll();
            }
        });
    }
}
