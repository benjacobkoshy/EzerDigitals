using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Services;
using EzerDigitals.Presentation.Printing;
using EzerDigitals.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.ViewModels.Billing;

public sealed record InvoiceStatusFilter(string Label, InvoiceStatus? Status, PaymentStatus? PaymentStatus = null);

/// <summary>
/// Billing page with two lists: jobs that are finished but not yet billed, and invoices (drafts and
/// generated bills). Either one opens the Job Billing Screen.
/// </summary>
public sealed partial class BillingViewModel : ViewModelBase
{
    public const int PageSize = 50;

    private readonly BillingService _billingService;
    private readonly IWindowService _windowService;
    private readonly IPrintService _printService;
    private readonly IDialogService _dialogService;
    private readonly ExportRunner _exportRunner;
    private readonly ILogger<BillingViewModel> _logger;
    private readonly OperationCanceller _loadCanceller = new();
    private readonly Debouncer _searchDebouncer = new(TimeSpan.FromMilliseconds(350));

    public BillingViewModel(
        BillingService billingService,
        IWindowService windowService,
        IPrintService printService,
        IDialogService dialogService,
        ExportRunner exportRunner,
        ILogger<BillingViewModel> logger)
    {
        _exportRunner = exportRunner;
        _billingService = billingService;
        _windowService = windowService;
        _printService = printService;
        _dialogService = dialogService;
        _logger = logger;
    }

    public IReadOnlyList<InvoiceStatusFilter> StatusFilters { get; } =
    [
        new("All invoices", null),
        new("Drafts", InvoiceStatus.Draft),
        new("Generated", InvoiceStatus.Issued),
        new("Unpaid", InvoiceStatus.Issued, PaymentStatus.Unpaid),
        new("Partially paid", InvoiceStatus.Issued, PaymentStatus.PartiallyPaid),
        new("Paid", InvoiceStatus.Issued, PaymentStatus.Paid),
    ];

    /// <summary>False (the default) shows jobs awaiting billing; true shows invoices.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAwaitingMode))]
    public partial bool IsInvoicesMode { get; set; }

    public bool IsAwaitingMode
    {
        get => !IsInvoicesMode;
        set => IsInvoicesMode = !value;
    }

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial InvoiceStatusFilter? SelectedStatusFilter { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<JobListItem>? AwaitingJobs { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<InvoiceListItem>? Invoices { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageSummary))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand), nameof(PreviousPageCommand))]
    public partial PagedResult<InvoiceListItem>? InvoicePage { get; private set; }

    [ObservableProperty]
    public partial JobListItem? SelectedJob { get; set; }

    [ObservableProperty]
    public partial InvoiceListItem? SelectedInvoice { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    public string PageSummary => InvoicePage is null or { TotalCount: 0 }
        ? "No invoices"
        : $"Showing {InvoicePage.FirstItemNumber}–{InvoicePage.LastItemNumber} of {InvoicePage.TotalCount}";

    public override Task OnNavigatedToAsync(CancellationToken cancellationToken)
    {
        // Selecting the default filter triggers the first load.
        SelectedStatusFilter = StatusFilters[0];
        return Task.CompletedTask;
    }

    public override void OnNavigatedFrom()
    {
        _searchDebouncer.Cancel();
        _loadCanceller.Cancel();
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync(InvoicePage?.Page ?? 1);

    [RelayCommand]
    private async Task OpenJobBillingAsync(JobListItem? job)
    {
        job ??= SelectedJob;
        if (job is not null && _windowService.ShowJobBilling(job.Id))
        {
            await RefreshAsync();
        }
    }

    [RelayCommand]
    private async Task OpenInvoiceAsync(InvoiceListItem? invoice)
    {
        invoice ??= SelectedInvoice;
        if (invoice?.JobId is { } jobId && _windowService.ShowJobBilling(jobId))
        {
            await RefreshAsync();
        }
    }

    [RelayCommand]
    private async Task PreviewInvoiceAsync(InvoiceListItem? invoice)
    {
        var document = await LoadDocumentAsync(invoice ?? SelectedInvoice);
        if (document is not null)
        {
            _windowService.ShowInvoicePreview(document);
        }
    }

    [RelayCommand]
    private async Task PrintInvoiceAsync(InvoiceListItem? invoice)
    {
        invoice ??= SelectedInvoice;
        if (invoice is null)
        {
            return;
        }

        if (invoice.Status != InvoiceStatus.Issued)
        {
            _dialogService.ShowInformation("Drafts cannot be printed. Open the bill and choose Generate Bill first.");
            return;
        }

        var document = await LoadDocumentAsync(invoice);
        if (document is null)
        {
            return;
        }

        try
        {
            _printService.PrintInvoice(document);
        }
        catch (Exception ex)
        {
            LogPrintFailed(ex);
            _dialogService.ShowError("The invoice could not be printed. Check that the printer is connected and try again.");
        }
    }

    /// <summary>Exports every invoice matching the current search and filter (all pages).</summary>
    [RelayCommand]
    private Task ExportInvoicesAsync() =>
        _exportRunner.RunAsync("invoices", "invoices", path => _exportRunner.Exports.ExportInvoicesAsync(BuildInvoiceQuery(1), path));

    /// <summary>Exports the payments register (every payment received).</summary>
    [RelayCommand]
    private Task ExportPaymentsAsync() =>
        _exportRunner.RunAsync("payments", "payments", path => _exportRunner.Exports.ExportPaymentsAsync(path));

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextPageAsync() => LoadAsync((InvoicePage?.Page ?? 1) + 1);

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private Task PreviousPageAsync() => LoadAsync((InvoicePage?.Page ?? 2) - 1);

    private bool CanGoNext() => InvoicePage?.HasNextPage == true;

    private bool CanGoPrevious() => InvoicePage?.HasPreviousPage == true;

    partial void OnIsInvoicesModeChanged(bool value) => _ = LoadAsync(1);

    partial void OnSelectedStatusFilterChanged(InvoiceStatusFilter? value) => _ = LoadAsync(1);

    partial void OnSearchTextChanged(string? value) => _searchDebouncer.Run(_ => LoadAsync(1));

    private async Task<InvoiceDocument?> LoadDocumentAsync(InvoiceListItem? invoice)
    {
        if (invoice is null)
        {
            return null;
        }

        try
        {
            return await _billingService.GetInvoiceDocumentAsync(invoice.Id);
        }
        catch (BusinessRuleException ex)
        {
            _dialogService.ShowWarning(ex.Message);
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex);
            _dialogService.ShowError("The invoice could not be opened. Please try again.");
        }

        return null;
    }

    private async Task LoadAsync(int page)
    {
        var cancellationToken = _loadCanceller.Restart();
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            if (IsAwaitingMode)
            {
                var jobs = await _billingService.GetJobsAwaitingBillingAsync(SearchText, cancellationToken);
                if (_loadCanceller.IsCurrent(cancellationToken))
                {
                    AwaitingJobs = jobs;
                }
            }
            else
            {
                var result = await _billingService.SearchInvoicesAsync(
                    BuildInvoiceQuery(page),
                    cancellationToken);
                if (_loadCanceller.IsCurrent(cancellationToken))
                {
                    InvoicePage = result;
                    Invoices = result.Items;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex);
            ErrorMessage = "Billing information could not be loaded. Please try again.";
        }
        finally
        {
            if (_loadCanceller.IsCurrent(cancellationToken))
            {
                IsLoading = false;
            }
        }
    }

    private InvoiceListQuery BuildInvoiceQuery(int page) =>
        new(SearchText, SelectedStatusFilter?.Status, page, PageSize, SelectedStatusFilter?.PaymentStatus);

    [LoggerMessage(Level = LogLevel.Error, Message = "Loading billing data failed")]
    private partial void LogLoadFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Printing an invoice from the billing list failed")]
    private partial void LogPrintFailed(Exception exception);
}
