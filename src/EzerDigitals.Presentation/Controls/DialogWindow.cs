using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using EzerDigitals.Presentation.ViewModels;

namespace EzerDigitals.Presentation.Controls;

/// <summary>
/// Base class for secondary windows (job editor, billing, invoice preview). It provides the themed blue
/// title bar, Esc to close, and connects to an <see cref="IDialogViewModel"/> so that the view model
/// decides when the window closes. Contains only window plumbing, no business logic.
/// </summary>
public class DialogWindow : Window
{
    private IDialogViewModel? _viewModel;
    private bool _closeForced;

    public DialogWindow()
    {
        // Derived XAML windows have their own type, so point them at the shared DialogWindow style explicitly.
        SetResourceReference(StyleProperty, typeof(DialogWindow));

        // Set explicitly (not just as a default) so it is inherited by every element, including inline Runs:
        // money shows as ₹1,23,456.00 and dates as dd-MMM-yyyy.
        Language = XmlLanguage.GetLanguage(Formatting.India.IetfLanguageTag);

        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        CommandBindings.Add(new CommandBinding(SystemCommands.CloseWindowCommand, (_, _) => Close()));
        CommandBindings.Add(new CommandBinding(SystemCommands.MaximizeWindowCommand, (_, _) => SystemCommands.MaximizeWindow(this)));
        CommandBindings.Add(new CommandBinding(SystemCommands.RestoreWindowCommand, (_, _) => SystemCommands.RestoreWindow(this)));
        CommandBindings.Add(new CommandBinding(SystemCommands.MinimizeWindowCommand, (_, _) => SystemCommands.MinimizeWindow(this)));
        InputBindings.Add(new KeyBinding(SystemCommands.CloseWindowCommand, Key.Escape, ModifierKeys.None));

        DataContextChanged += OnDataContextChanged;
    }

    /// <summary>Keeps the window within the screen's working area, so small or scaled displays never hide the title bar or buttons.</summary>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var workArea = SystemParameters.WorkArea;
        if (Height > workArea.Height)
        {
            Height = workArea.Height;
        }

        if (Width > workArea.Width)
        {
            Width = workArea.Width;
        }

        MinHeight = Math.Min(MinHeight, workArea.Height);
        MinWidth = Math.Min(MinWidth, workArea.Width);
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);

        // Centring on the owner can push a tall dialog above or below the screen; pull it back inside.
        var workArea = SystemParameters.WorkArea;
        Top = Math.Clamp(Top, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - ActualHeight));
        Left = Math.Clamp(Left, workArea.Left, Math.Max(workArea.Left, workArea.Right - ActualWidth));
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (!_closeForced && _viewModel is not null && !_viewModel.CanClose())
        {
            e.Cancel = true;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        Attach(null);
        base.OnClosed(e);
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e) =>
        Attach(e.NewValue as IDialogViewModel);

    private void Attach(IDialogViewModel? viewModel)
    {
        if (_viewModel is not null)
        {
            _viewModel.CloseRequested -= OnCloseRequested;
        }

        _viewModel = viewModel;

        if (_viewModel is not null)
        {
            _viewModel.CloseRequested += OnCloseRequested;
        }
    }

    private void OnCloseRequested(object? sender, DialogCloseRequestedEventArgs e)
    {
        _closeForced = e.Force;
        Close();
        _closeForced = false;
    }
}
