namespace EzerDigitals.Presentation.Services;

/// <summary>
/// User-facing message and confirmation dialogs. View models depend on this interface instead of
/// calling <c>MessageBox</c> directly, which keeps them testable.
/// </summary>
public interface IDialogService
{
    void ShowInformation(string message, string? title = null);

    void ShowWarning(string message, string? title = null);

    void ShowError(string message, string? title = null);

    /// <summary>Asks a yes/no question. Returns <see langword="true"/> when the user chooses Yes.</summary>
    bool Confirm(string message, string? title = null);
}
