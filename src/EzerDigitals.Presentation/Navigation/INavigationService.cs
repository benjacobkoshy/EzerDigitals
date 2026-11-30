using EzerDigitals.Presentation.ViewModels;

namespace EzerDigitals.Presentation.Navigation;

/// <summary>View-model-first navigation for the main content area of the shell.</summary>
public interface INavigationService
{
    /// <summary>The page currently shown, or <see langword="null"/> before the first navigation.</summary>
    ViewModelBase? CurrentViewModel { get; }

    event EventHandler? CurrentViewModelChanged;

    void NavigateTo<TViewModel>()
        where TViewModel : ViewModelBase;

    void NavigateTo(Type viewModelType);
}
