using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Services;
using EzerDigitals.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.ViewModels.Customers;

/// <summary>Customer list with debounced search, paging, add/edit and CSV export.</summary>
public sealed partial class CustomerViewModel : ViewModelBase
{
    public const int PageSize = 50;

    private readonly CustomerService _customerService;
    private readonly IWindowService _windowService;
    private readonly ExportRunner _exportRunner;
    private readonly ILogger<CustomerViewModel> _logger;
    private readonly OperationCanceller _loadCanceller = new();
    private readonly Debouncer _searchDebouncer = new(TimeSpan.FromMilliseconds(350));

    public CustomerViewModel(
        CustomerService customerService,
        IWindowService windowService,
        ExportRunner exportRunner,
        ILogger<CustomerViewModel> logger)
    {
        _customerService = customerService;
        _windowService = windowService;
        _exportRunner = exportRunner;
        _logger = logger;
    }

    [ObservableProperty]
    public partial IReadOnlyList<CustomerListItem>? Customers { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCustomerCommand))]
    public partial CustomerListItem? SelectedCustomer { get; set; }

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
    public partial PagedResult<CustomerListItem>? CurrentPage { get; private set; }

    public bool HasError => ErrorMessage is not null;

    public bool ShowEmptyState => !IsLoading && !HasError && CurrentPage is { TotalCount: 0 } && string.IsNullOrWhiteSpace(SearchText);

    public bool ShowNoResults => !IsLoading && !HasError && CurrentPage is { TotalCount: 0 } && !string.IsNullOrWhiteSpace(SearchText);

    public string PageSummary => CurrentPage is null or { TotalCount: 0 }
        ? "No customers"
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
    private async Task NewCustomerAsync()
    {
        if (_windowService.ShowCustomerEditor(null))
        {
            await RefreshAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task EditCustomerAsync(CustomerListItem? customer)
    {
        customer ??= SelectedCustomer;
        if (customer is not null && _windowService.ShowCustomerEditor(customer.Id))
        {
            await RefreshAsync();
        }
    }

    [RelayCommand]
    private Task ExportAsync() =>
        _exportRunner.RunAsync("customers", "customers", path => _exportRunner.Exports.ExportCustomersAsync(new CustomerListQuery(SearchText), path));

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextPageAsync() => LoadAsync((CurrentPage?.Page ?? 1) + 1);

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private Task PreviousPageAsync() => LoadAsync((CurrentPage?.Page ?? 2) - 1);

    private bool CanEdit(CustomerListItem? customer) => customer is not null || SelectedCustomer is not null;

    private bool CanGoNext() => CurrentPage?.HasNextPage == true;

    private bool CanGoPrevious() => CurrentPage?.HasPreviousPage == true;

    partial void OnSearchTextChanged(string? value) => _searchDebouncer.Run(_ => LoadAsync(1));

    private async Task LoadAsync(int page)
    {
        var cancellationToken = _loadCanceller.Restart();
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var result = await _customerService.SearchAsync(new CustomerListQuery(SearchText, page, PageSize), cancellationToken);
            if (!_loadCanceller.IsCurrent(cancellationToken))
            {
                return;
            }

            var selectedId = SelectedCustomer?.Id;
            CurrentPage = result;
            Customers = result.Items;
            SelectedCustomer = result.Items.FirstOrDefault(c => c.Id == selectedId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex);
            ErrorMessage = "Customers could not be loaded. Please try again.";
        }
        finally
        {
            if (_loadCanceller.IsCurrent(cancellationToken))
            {
                IsLoading = false;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Loading the customer list failed")]
    private partial void LogLoadFailed(Exception exception);
}
