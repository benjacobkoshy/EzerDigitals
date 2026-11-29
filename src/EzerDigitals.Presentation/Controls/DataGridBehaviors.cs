using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace EzerDigitals.Presentation.Controls;

/// <summary>
/// Attached behaviours for <see cref="DataGrid"/>. <c>RowDoubleClickCommand</c> runs a command with the
/// double-clicked row's item, and does nothing for clicks on headers or empty space. Enter on the
/// selected row runs the same command.
/// </summary>
public static class DataGridBehaviors
{
    public static readonly DependencyProperty RowDoubleClickCommandProperty = DependencyProperty.RegisterAttached(
        "RowDoubleClickCommand",
        typeof(ICommand),
        typeof(DataGridBehaviors),
        new PropertyMetadata(null, OnRowDoubleClickCommandChanged));

    public static ICommand? GetRowDoubleClickCommand(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ICommand?)element.GetValue(RowDoubleClickCommandProperty);
    }

    public static void SetRowDoubleClickCommand(DependencyObject element, ICommand? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RowDoubleClickCommandProperty, value);
    }

    private static void OnRowDoubleClickCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grid)
        {
            return;
        }

        grid.MouseDoubleClick -= OnMouseDoubleClick;
        grid.PreviewKeyDown -= OnPreviewKeyDown;

        if (e.NewValue is ICommand)
        {
            grid.MouseDoubleClick += OnMouseDoubleClick;
            grid.PreviewKeyDown += OnPreviewKeyDown;
        }
    }

    private static void OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGrid grid || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        var row = FindAncestor<DataGridRow>(e.OriginalSource as DependencyObject);
        if (row is not null && Execute(grid, row.Item))
        {
            e.Handled = true;
        }
    }

    private static void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is DataGrid grid && e.Key == Key.Enter && grid.SelectedItem is not null && !IsEditing(e.OriginalSource) && Execute(grid, grid.SelectedItem))
        {
            e.Handled = true;
        }
    }

    private static bool Execute(DataGrid grid, object item)
    {
        var command = GetRowDoubleClickCommand(grid);
        if (command?.CanExecute(item) != true)
        {
            return false;
        }

        command.Execute(item);
        return true;
    }

    private static bool IsEditing(object source) => source is TextBox;

    private static T? FindAncestor<T>(DependencyObject? element)
        where T : DependencyObject
    {
        while (element is not null)
        {
            if (element is T match)
            {
                return match;
            }

            element = element is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(element)
                : LogicalTreeHelper.GetParent(element);
        }

        return null;
    }
}
