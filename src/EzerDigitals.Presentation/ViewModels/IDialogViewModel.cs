namespace EzerDigitals.Presentation.ViewModels;

/// <summary>A view model shown in its own window. It asks the window to close and can veto closing.</summary>
public interface IDialogViewModel
{
    event EventHandler<DialogCloseRequestedEventArgs>? CloseRequested;

    /// <summary>Called when the user tries to close the window. Return false to keep it open, e.g. after asking about unsaved changes.</summary>
    bool CanClose();
}

public sealed class DialogCloseRequestedEventArgs(bool force) : EventArgs
{
    /// <summary>When true the window closes without consulting <see cref="IDialogViewModel.CanClose"/>.</summary>
    public bool Force { get; } = force;
}
