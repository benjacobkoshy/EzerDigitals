using CommunityToolkit.Mvvm.ComponentModel;
using EzerDigitals.Core.Configuration;
using EzerDigitals.Presentation.Navigation;
using EzerDigitals.Presentation.ViewModels.Billing;
using EzerDigitals.Presentation.ViewModels.Customers;
using EzerDigitals.Presentation.ViewModels.Dashboard;
using EzerDigitals.Presentation.ViewModels.Jobs;
using EzerDigitals.Presentation.ViewModels.Settings;

namespace EzerDigitals.Presentation.ViewModels;

/// <summary>The application shell: sidebar navigation, the current page and the status bar.</summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;

    public MainWindowViewModel(INavigationService navigationService, ApplicationPaths paths)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(paths);

        _navigationService = navigationService;
        _navigationService.CurrentViewModelChanged += OnCurrentViewModelChanged;

        DatabaseLocation = paths.DatabasePath;

        NavigationItems =
        [
            new NavigationItem("Dashboard", "", typeof(DashboardViewModel)),
            new NavigationItem("Technician Jobs", "", typeof(TechnicianJobListViewModel)),
            new NavigationItem("Billing", "", typeof(BillingViewModel)),
            new NavigationItem("Customers", "", typeof(CustomerViewModel)),
            new NavigationItem("Settings", "", typeof(SettingsViewModel)),
        ];
    }

    public IReadOnlyList<NavigationItem> NavigationItems { get; }

    public string ApplicationVersion { get; } = ViewModels.ApplicationVersion.Current;

    public string DatabaseLocation { get; }

    [ObservableProperty]
    public partial NavigationItem? SelectedNavigationItem { get; set; }

    [ObservableProperty]
    public partial ViewModelBase? CurrentViewModel { get; private set; }

    /// <summary>Shows the first page. Call this once the main window is visible.</summary>
    public void Initialize() => SelectedNavigationItem ??= NavigationItems[0];

    partial void OnSelectedNavigationItemChanged(NavigationItem? value)
    {
        if (value is not null)
        {
            _navigationService.NavigateTo(value.ViewModelType);
        }
    }

    private void OnCurrentViewModelChanged(object? sender, EventArgs e)
    {
        CurrentViewModel = _navigationService.CurrentViewModel;

        // Keep the sidebar in sync when a page navigates on its own, for example from a dashboard link.
        var matchingItem = NavigationItems.FirstOrDefault(i => i.ViewModelType == CurrentViewModel?.GetType());
        if (matchingItem is not null && !ReferenceEquals(matchingItem, SelectedNavigationItem))
        {
            SelectedNavigationItem = matchingItem;
        }
    }
}
