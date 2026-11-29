using System.Windows;
using System.Windows.Input;
using EzerDigitals.Presentation.ViewModels;

namespace EzerDigitals.App;

/// <summary>
/// The application shell window. The code-behind only handles window chrome (minimise, maximise,
/// restore, close), which is purely a view concern. Everything else is bound to <see cref="MainWindowViewModel"/>.
/// </summary>
public partial class MainWindow
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();
        DataContext = viewModel;
        StateChanged += (_, _) => UpdateCaptionButtons();
    }

    private void UpdateCaptionButtons()
    {
        var maximized = WindowState == WindowState.Maximized;
        MaximizeButton.Visibility = maximized ? Visibility.Collapsed : Visibility.Visible;
        RestoreButton.Visibility = maximized ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnCaptionCommandCanExecute(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = true;

    private void OnMinimizeWindow(object sender, ExecutedRoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void OnMaximizeWindow(object sender, ExecutedRoutedEventArgs e) => SystemCommands.MaximizeWindow(this);

    private void OnRestoreWindow(object sender, ExecutedRoutedEventArgs e) => SystemCommands.RestoreWindow(this);

    private void OnCloseWindow(object sender, ExecutedRoutedEventArgs e) => SystemCommands.CloseWindow(this);
}
