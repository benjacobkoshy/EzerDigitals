using EzerDigitals.Presentation.ViewModels;

namespace EzerDigitals.Presentation.Navigation;

/// <summary>
/// Creates view models with their dependencies. The composition root (the App project) implements it,
/// so Presentation never depends on the DI container.
/// </summary>
public interface IViewModelFactory
{
    ViewModelBase Create(Type viewModelType);

    T Create<T>()
        where T : ViewModelBase;
}
