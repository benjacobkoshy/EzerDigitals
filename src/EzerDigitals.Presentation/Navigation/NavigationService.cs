using EzerDigitals.Presentation.Services;
using EzerDigitals.Presentation.ViewModels;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.Navigation;

/// <summary>
/// Swaps the shell's current page. The new page appears immediately and loads in the background.
/// Navigating away cancels a load that is still in progress.
/// </summary>
public sealed partial class NavigationService(
    IViewModelFactory viewModelFactory,
    IDialogService dialogService,
    ILogger<NavigationService> logger) : INavigationService, IDisposable
{
    private CancellationTokenSource? _activationCancellation;

    public ViewModelBase? CurrentViewModel { get; private set; }

    public event EventHandler? CurrentViewModelChanged;

    public void NavigateTo<TViewModel>()
        where TViewModel : ViewModelBase => NavigateTo(typeof(TViewModel));

    public void NavigateTo(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);

        if (!typeof(ViewModelBase).IsAssignableFrom(viewModelType))
        {
            throw new ArgumentException($"{viewModelType.Name} is not a page view model.", nameof(viewModelType));
        }

        if (CurrentViewModel?.GetType() == viewModelType)
        {
            return;
        }

        CancelPendingActivation();
        CurrentViewModel?.OnNavigatedFrom();

        var viewModel = viewModelFactory.Create(viewModelType);
        CurrentViewModel = viewModel;
        CurrentViewModelChanged?.Invoke(this, EventArgs.Empty);
        LogNavigated(viewModelType.Name);

        _activationCancellation = new CancellationTokenSource();
        _ = ActivateAsync(viewModel, _activationCancellation.Token);
    }

    private async Task ActivateAsync(ViewModelBase viewModel, CancellationToken cancellationToken)
    {
        try
        {
            await viewModel.OnNavigatedToAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The user navigated away before loading finished.
        }
        catch (Exception ex)
        {
            // Page view models are expected to show their own error state. This is the last line of defence.
            LogActivationFailed(ex, viewModel.GetType().Name);
            dialogService.ShowError("This page could not be loaded. Please try again.");
        }
    }

    public void Dispose() => CancelPendingActivation();

    private void CancelPendingActivation()
    {
        if (_activationCancellation is null)
        {
            return;
        }

        _activationCancellation.Cancel();
        _activationCancellation.Dispose();
        _activationCancellation = null;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Navigated to {ViewModel}")]
    private partial void LogNavigated(string viewModel);

    [LoggerMessage(Level = LogLevel.Error, Message = "Activating {ViewModel} failed")]
    private partial void LogActivationFailed(Exception exception, string viewModel);
}
