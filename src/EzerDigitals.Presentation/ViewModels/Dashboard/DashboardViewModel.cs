using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Services;
using EzerDigitals.Presentation.Navigation;
using EzerDigitals.Presentation.Services;
using EzerDigitals.Presentation.ViewModels.Billing;
using EzerDigitals.Presentation.ViewModels.Jobs;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.ViewModels.Dashboard;

/// <summary>One bar in the dashboard's "jobs by status" breakdown.</summary>
public sealed record StatusBreakdownItem(JobStatus Status, int Count, double Percent);

/// <summary>Overview of workshop activity and billing, with shortcuts to common tasks.</summary>
public sealed partial class DashboardViewModel(
    DashboardService dashboardService,
    INavigationService navigationService,
    IWindowService windowService,
    ILogger<DashboardViewModel> logger) : ViewModelBase
{
    private readonly OperationCanceller _loadCanceller = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoJobs), nameof(HasData))]
    public partial DashboardSummary? Summary { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<StatusBreakdownItem>? StatusBreakdown { get; private set; }

    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    public bool HasNoJobs => Summary is { TotalJobs: 0 };

    public bool HasData => Summary is { TotalJobs: > 0 };

    public string Greeting { get; } = DateTime.Now.Hour switch
    {
        < 12 => "Good morning",
        < 17 => "Good afternoon",
        _ => "Good evening",
    };

    public string TodayText { get; } = DateTime.Now.ToString("dddd, dd MMMM yyyy", Formatting.India);

    public override Task OnNavigatedToAsync(CancellationToken cancellationToken) => LoadAsync();

    public override void OnNavigatedFrom() => _loadCanceller.Cancel();

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    [RelayCommand]
    private async Task NewJobAsync()
    {
        if (windowService.ShowJobEditor(null))
        {
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task OpenJobAsync(JobListItem? job)
    {
        if (job is not null && windowService.ShowJobEditor(job.Id))
        {
            await LoadAsync();
        }
    }

    [RelayCommand]
    private void GoToJobs() => navigationService.NavigateTo<TechnicianJobListViewModel>();

    [RelayCommand]
    private void GoToBilling() => navigationService.NavigateTo<BillingViewModel>();

    private async Task LoadAsync()
    {
        var cancellationToken = _loadCanceller.Restart();
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var summary = await dashboardService.GetSummaryAsync(cancellationToken);
            if (!_loadCanceller.IsCurrent(cancellationToken))
            {
                return;
            }

            var max = Math.Max(1, summary.StatusCounts.Max(c => c.Count));
            StatusBreakdown = summary.StatusCounts
                .Where(c => c.Count > 0)
                .Select(c => new StatusBreakdownItem(c.Status, c.Count, c.Count * 100.0 / max))
                .ToList();
            Summary = summary;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex);
            ErrorMessage = "Dashboard figures could not be loaded. Please try again.";
        }
        finally
        {
            if (_loadCanceller.IsCurrent(cancellationToken))
            {
                IsLoading = false;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Loading the dashboard failed")]
    private partial void LogLoadFailed(Exception exception);
}
