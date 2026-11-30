using EzerDigitals.Presentation.Navigation;
using EzerDigitals.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EzerDigitals.App.DependencyInjection;

/// <summary>
/// Resolves page view models from the container. This class belongs to the composition root, so it
/// is the only code outside startup that sees <see cref="IServiceProvider"/>.
/// </summary>
internal sealed class ServiceProviderViewModelFactory(IServiceProvider serviceProvider) : IViewModelFactory
{
    public ViewModelBase Create(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);

        return (ViewModelBase)serviceProvider.GetRequiredService(viewModelType);
    }

    public T Create<T>()
        where T : ViewModelBase => serviceProvider.GetRequiredService<T>();
}
