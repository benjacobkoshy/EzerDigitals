using System.Windows;

namespace EzerDigitals.Presentation.Services;

/// <summary><see cref="IDialogService"/> implemented with standard Windows message boxes.</summary>
public sealed class MessageBoxDialogService : IDialogService
{
    private const string DefaultTitle = "Ezer Digitals";

    public void ShowInformation(string message, string? title = null) =>
        Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowWarning(string message, string? title = null) =>
        Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public void ShowError(string message, string? title = null) =>
        Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool Confirm(string message, string? title = null) =>
        Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    private static MessageBoxResult Show(
        string message,
        string? title,
        MessageBoxButton buttons,
        MessageBoxImage image,
        MessageBoxResult defaultResult = MessageBoxResult.OK)
    {
        var application = Application.Current;
        if (application is null)
        {
            return MessageBox.Show(message, title ?? DefaultTitle, buttons, image, defaultResult);
        }

        // Dialogs must be shown on the UI thread and, when possible, owned by the active window.
        return application.Dispatcher.Invoke(() =>
        {
            var owner = application.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                ?? application.MainWindow;

            return owner is { IsVisible: true }
                ? MessageBox.Show(owner, message, title ?? DefaultTitle, buttons, image, defaultResult)
                : MessageBox.Show(message, title ?? DefaultTitle, buttons, image, defaultResult);
        });
    }
}
