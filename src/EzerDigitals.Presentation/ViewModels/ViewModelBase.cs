namespace EzerDigitals.Presentation.ViewModels;

/// <summary>
/// Base class for page and dialog view models.
/// </summary>
/// <remarks>
/// Page view models are created fresh on each navigation and are registered as transients. They must
/// not implement <see cref="IDisposable"/>, because the DI container would then keep them alive until
/// shutdown. Release subscriptions and cancel work in <see cref="OnNavigatedFrom"/> instead.
/// </remarks>
public abstract class ViewModelBase : ValidatableObservableObject
{
    /// <summary>
    /// Called after the page becomes current. Load data here. The token is cancelled when the user
    /// navigates away before loading finishes.
    /// </summary>
    public virtual Task OnNavigatedToAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Called when the user leaves the page.</summary>
    public virtual void OnNavigatedFrom()
    {
    }
}
