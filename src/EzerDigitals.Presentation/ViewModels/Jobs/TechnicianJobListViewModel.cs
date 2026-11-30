using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Services;
using EzerDigitals.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.ViewModels.Jobs;

/// <summary>
/// Technician Job Screen: a paged job list with debounced search, combinable status filters and
/// loading/empty/error states.
/// </summary>
public sealed partial class TechnicianJobListViewModel : ViewModelBase
{
    public const int PageSize = 50;

    private readonly TechnicianJobService _jobService;
    private readonly IWindowService _windowService;
    private readonly ExportRunner _exportRunner;
    private readonly ILogger<TechnicianJobListViewModel> _logger;
    private readonly OperationCanceller _loadCanceller = new();
    private readonly Debouncer _searchDebouncer = new(TimeSpan.FromMilliseconds(350));

    public TechnicianJobListViewModel(
        TechnicianJobService jobService,
        IWindowService windowService,
        ExportRunner exportRunner,
        ILogger<TechnicianJobListViewModel> logger)
    {
        _jobService = jobService;
        _windowService = windowService;
        _exportRunner = exportRunner;
        _logger = logger;

        StatusFilters = JobStatusExtensions.All.Select(s => new StatusFilterOption(s)).ToList();
        foreach (var filter in StatusFilters)
        {
            filter.PropertyChanged += OnStatusFilterChanged;
        }
    }

    public IReadOnlyList<StatusFilterOption> StatusFilters { get; }

    [ObservableProperty]
    public partial IReadOnlyList<JobListItem>? Jobs { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenJobCommand), nameof(OpenBillingCommand))]
    public partial JobListItem? SelectedJob { get; set; }

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEmptyState), nameof(ShowNoResults))]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError), nameof(ShowEmptyState), nameof(ShowNoResults))]
    public partial string? ErrorMessage { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageSummary), nameof(ShowEmptyState), nameof(ShowNoResults))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand), nameof(PreviousPageCommand))]
    public partial PagedResult<JobListItem>? CurrentPage { get; private set; }

    public bool HasError => ErrorMessage is not null;

    public bool HasActiveFilters => !string.IsNullOrWhiteSpace(SearchText) || StatusFilters.Any(f => f.IsSelected);

    /// <summary>No jobs exist at all.</summary>
    public bool ShowEmptyState => !IsLoading && !HasError && CurrentPage is { TotalCount: 0 } && !HasActiveFilters;

    /// <summary>Jobs exist but none match the current search or filters.</summary>
    public bool ShowNoResults => !IsLoading && !HasError && CurrentPage is { TotalCount: 0 } && HasActiveFilters;

    public string PageSummary => CurrentPage is null or { TotalCount: 0 }
        ? "No jobs"
        : $"Showing {CurrentPage.FirstItemNumber}–{CurrentPage.LastItemNumber} of {CurrentPage.TotalCount} · Page {CurrentPage.Page} of {CurrentPage.TotalPages}";

    public override Task OnNavigatedToAsync(CancellationToken cancellationToken) => LoadAsync(1);

    public override void OnNavigatedFrom()
    {
        _searchDebouncer.Cancel();
        _loadCanceller.Cancel();
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync(CurrentPage?.Page ?? 1);

    [RelayCommand]
    private void ClearFilters()
    {
        foreach (var filter in StatusFilters)
        {
            filter.PropertyChanged -= OnStatusFilterChanged;
            filter.IsSelected = false;
            filter.PropertyChanged += OnStatusFilterChanged;
        }

        _searchDebouncer.Cancel();
        SearchText = null;
        _searchDebouncer.Cancel();
        _ = LoadAsync(1);
    }

    /// <summary>Exports every job matching the current search and status filters (all pages).</summary>
    [RelayCommand]
    private Task ExportAsync() =>
        _exportRunner.RunAsync("technician-jobs", "jobs", path => _exportRunner.Exports.ExportJobsAsync(BuildQuery(1), path));

    [RelayCommand]
    private async Task NewJobAsync()
    {
        if (_windowService.ShowJobEditor(null))
        {
            await LoadAsync(1);
        }
    }

    [RelayCommand(CanExecute = nameof(CanActOnJob))]
    private async Task OpenJobAsync(JobListItem? job)
    {
        job ??= SelectedJob;
        if (job is not null && _windowService.ShowJobEditor(job.Id))
        {
            await RefreshAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanActOnJob))]
    private async Task OpenBillingAsync(JobListItem? job)
    {
        job ??= SelectedJob;
        if (job is not null && _windowService.ShowJobBilling(job.Id))
        {
            await RefreshAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextPageAsync() => LoadAsync((CurrentPage?.Page ?? 1) + 1);

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private Task PreviousPageAsync() => LoadAsync((CurrentPage?.Page ?? 2) - 1);

    private bool CanActOnJob(JobListItem? job) => job is not null || SelectedJob is not null;

    private bool CanGoNext() => CurrentPage?.HasNextPage == true;

    private bool CanGoPrevious() => CurrentPage?.HasPreviousPage == true;

    partial void OnSearchTextChanged(string? value)
    {
        OnPropertyChanged(nameof(HasActiveFilters));
        _searchDebouncer.Run(_ => LoadAsync(1));
    }

    private void OnStatusFilterChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StatusFilterOption.IsSelected))
        {
            OnPropertyChanged(nameof(HasActiveFilters));
            _ = LoadAsync(1);
        }
    }

    private async Task LoadAsync(int page)
    {
        var cancellationToken = _loadCanceller.Restart();
        var query = BuildQuery(page);

        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var result = await _jobService.SearchAsync(query, cancellationToken);
            if (!_loadCanceller.IsCurrent(cancellationToken))
            {
                return;
            }

            var selectedId = SelectedJob?.Id;
            CurrentPage = result;
            Jobs = result.Items;
            SelectedJob = result.Items.FirstOrDefault(j => j.Id == selectedId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex);
            ErrorMessage = "Technician jobs could not be loaded. Please try again.";
        }
        finally
        {
            if (_loadCanceller.IsCurrent(cancellationToken))
            {
                IsLoading = false;
            }
        }
    }

    private JobListQuery BuildQuery(int page) =>
        new(SearchText, StatusFilters.Where(f => f.IsSelected).Select(f => f.Status).ToList(), page, PageSize);

    [LoggerMessage(Level = LogLevel.Error, Message = "Loading the technician job list failed")]
    private partial void LogLoadFailed(Exception exception);
}
