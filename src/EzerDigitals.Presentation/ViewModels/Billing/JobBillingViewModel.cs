using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Enums;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Services;
using EzerDigitals.Core.Validation;
using EzerDigitals.Presentation.Printing;
using EzerDigitals.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.ViewModels.Billing;

/// <summary>
/// Job Billing Screen. Parts come from the job automatically. Staff add a labour fee, other fees, an
/// optional discount and the GST rate, and the invoice summary updates as they type.
/// <list type="bullet">
/// <item><b>Save Draft</b>: stores the bill so it can be finished later.</item>
/// <item><b>Generate Bill</b>: issues the invoice with its number. It can then no longer be edited, only previewed and printed.</item>
/// <item><b>Preview Invoice</b>: shows the printable invoice.</item>
/// </list>
/// </summary>
public sealed partial class JobBillingViewModel : ViewModelBase, IDialogViewModel
{
    private static readonly HashSet<string> TrackedProperties =
        [nameof(LabourCharge), nameof(Discount), nameof(TaxRate)];

    private readonly BillingService _billingService;
    private readonly PaymentService _paymentService;
    private readonly IDialogService _dialogService;
    private readonly IWindowService _windowService;
    private readonly IPrintService _printService;
    private readonly ILogger<JobBillingViewModel> _logger;
    private bool _suppressTracking;

    public JobBillingViewModel(
        BillingService billingService,
        PaymentService paymentService,
        IDialogService dialogService,
        IWindowService windowService,
        IPrintService printService,
        ILogger<JobBillingViewModel> logger)
    {
        _billingService = billingService;
        _paymentService = paymentService;
        _dialogService = dialogService;
        _windowService = windowService;
        _printService = printService;
        _logger = logger;

        OtherFees.CollectionChanged += OnFeesChanged;
        Totals = InvoiceCalculator.Calculate(0, 0, 0, 0, 0);
        NewPaymentMethod = PaymentMethod.Cash;
    }

    public event EventHandler<DialogCloseRequestedEventArgs>? CloseRequested;

    public IReadOnlyList<PaymentMethod> PaymentMethods { get; } = Enum.GetValues<PaymentMethod>();

    /// <summary>Payments received against the generated invoice. Null until the bill is generated.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFullyPaid), nameof(CanTakePayment))]
    [NotifyCanExecuteChangedFor(nameof(RecordPaymentCommand), nameof(FillBalanceCommand))]
    public partial InvoicePayments? PaymentInfo { get; private set; }

    [ObservableProperty]
    public partial decimal NewPaymentAmount { get; set; }

    [ObservableProperty]
    public partial PaymentMethod NewPaymentMethod { get; set; }

    [ObservableProperty]
    public partial string? NewPaymentReference { get; set; }

    public bool IsFullyPaid => PaymentInfo is { BalanceDue: <= 0 };

    /// <summary>The bill is generated and still has a balance due.</summary>
    public bool CanTakePayment => PaymentInfo is { BalanceDue: > 0 } && !IsBusy;

    public ObservableCollection<FeeRowViewModel> OtherFees { get; } = [];

    /// <summary>True when a draft was saved or a bill generated, so the caller should refresh.</summary>
    public bool HasSavedChanges { get; private set; }

    public int JobId { get; private set; }

    [ObservableProperty]
    public partial BillingSheet? Sheet { get; private set; }

    [ObservableProperty]
    public partial decimal LabourCharge { get; set; }

    [ObservableProperty]
    public partial decimal Discount { get; set; }

    [ObservableProperty]
    public partial decimal TaxRate { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddFeeCommand))]
    public partial string? NewFeeName { get; set; }

    [ObservableProperty]
    public partial decimal NewFeeAmount { get; set; }

    [ObservableProperty]
    public partial InvoiceTotals Totals { get; private set; }

    [ObservableProperty]
    public partial string? ValidationMessage { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditable), nameof(CanPreview))]
    [NotifyCanExecuteChangedFor(nameof(SaveDraftCommand), nameof(GenerateBillCommand), nameof(PreviewInvoiceCommand), nameof(PrintInvoiceCommand), nameof(AddFeeCommand), nameof(RemoveFeeCommand))]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditable), nameof(CanPreview))]
    [NotifyCanExecuteChangedFor(nameof(SaveDraftCommand), nameof(GenerateBillCommand), nameof(PreviewInvoiceCommand), nameof(PrintInvoiceCommand), nameof(AddFeeCommand), nameof(RemoveFeeCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditable), nameof(CanPreview))]
    [NotifyCanExecuteChangedFor(nameof(SaveDraftCommand), nameof(GenerateBillCommand), nameof(PreviewInvoiceCommand), nameof(PrintInvoiceCommand), nameof(AddFeeCommand), nameof(RemoveFeeCommand))]
    public partial string? LoadError { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    [ObservableProperty]
    public partial string? StatusMessage { get; private set; }

    public bool IsIssued => Sheet?.IsIssued == true;

    /// <summary>Fields can be changed: loaded, not busy and not yet generated.</summary>
    public bool IsEditable => Sheet is not null && !IsIssued && !IsBusy && !IsLoading && LoadError is null;

    public bool CanPreview => Sheet is not null && !IsBusy && !IsLoading;

    public string InvoiceHeading => Sheet switch
    {
        { IsIssued: true } s => $"Invoice {s.InvoiceNumber}",
        { InvoiceStatus: InvoiceStatus.Draft } => "Draft bill",
        _ => "New bill",
    };

    public async Task LoadAsync(int jobId, CancellationToken cancellationToken = default)
    {
        JobId = jobId;
        IsLoading = true;
        LoadError = null;
        try
        {
            Apply(await _billingService.GetBillingSheetAsync(jobId, cancellationToken));
            await LoadPaymentsAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (BusinessRuleException ex)
        {
            LoadError = ex.Message;
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex, jobId);
            LoadError = "The bill for this job could not be loaded. Close the window and try again.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public bool CanClose()
    {
        if (IsBusy)
        {
            return false;
        }

        return !IsDirty || _dialogService.Confirm("The bill has unsaved changes. Close and discard them?", "Discard changes");
    }

    [RelayCommand(CanExecute = nameof(CanAddFee))]
    private void AddFee()
    {
        if (NewFeeAmount < 0)
        {
            _dialogService.ShowWarning("The fee amount cannot be negative.");
            return;
        }

        OtherFees.Add(new FeeRowViewModel(NewFeeName!.Trim(), NewFeeAmount));
        NewFeeName = null;
        NewFeeAmount = 0;
    }

    [RelayCommand(CanExecute = nameof(CanEditFee))]
    private void RemoveFee(FeeRowViewModel? fee)
    {
        if (fee is not null)
        {
            OtherFees.Remove(fee);
        }
    }

    [RelayCommand(CanExecute = nameof(CanEditCommand))]
    private async Task SaveDraftAsync(CancellationToken cancellationToken)
    {
        if (!TryBuildRequest(out var request))
        {
            return;
        }

        await RunBusyAsync(async () =>
        {
            await _billingService.SaveDraftAsync(request, cancellationToken);
            HasSavedChanges = true;
            Apply(await _billingService.GetBillingSheetAsync(JobId, cancellationToken));
            ShowStatus("Draft saved.");
        });
    }

    [RelayCommand(CanExecute = nameof(CanEditCommand))]
    private async Task GenerateBillAsync(CancellationToken cancellationToken)
    {
        if (!TryBuildRequest(out var request))
        {
            return;
        }

        var confirmed = _dialogService.Confirm(
            $"Generate the bill for job {Sheet!.JobNumber} for {Formatting.Money(Totals.GrandTotal)}?\n\n" +
            "An invoice number will be assigned and the bill can no longer be changed.",
            "Generate bill");
        if (!confirmed)
        {
            return;
        }

        InvoiceSaveResult? result = null;
        await RunBusyAsync(async () =>
        {
            result = await _billingService.GenerateAsync(request, cancellationToken);
            HasSavedChanges = true;
            Apply(await _billingService.GetBillingSheetAsync(JobId, cancellationToken));
            await LoadPaymentsAsync(cancellationToken);
            ShowStatus($"Invoice {result.InvoiceNumber} generated.");
        });

        if (result is not null && _dialogService.Confirm($"Invoice {result.InvoiceNumber} has been generated. Print it now?", "Print invoice"))
        {
            await PrintAsync(cancellationToken);
        }
    }

    /// <summary>Puts the whole balance due into the payment amount, the usual case at the counter.</summary>
    [RelayCommand(CanExecute = nameof(CanTakePayment))]
    private void FillBalance() => NewPaymentAmount = PaymentInfo?.BalanceDue ?? 0;

    [RelayCommand(CanExecute = nameof(CanTakePayment))]
    private async Task RecordPaymentAsync(CancellationToken cancellationToken)
    {
        if (PaymentInfo is null)
        {
            return;
        }

        var request = new RecordPaymentRequest(PaymentInfo.InvoiceId, NewPaymentAmount, NewPaymentMethod, NewPaymentReference);
        var errors = PaymentValidator.Validate(request, PaymentInfo.BalanceDue);
        if (errors.Count > 0)
        {
            _dialogService.ShowWarning(new ValidationException(errors).Message, "Check the payment");
            return;
        }

        await RunBusyAsync(async () =>
        {
            PaymentInfo = await _paymentService.RecordPaymentAsync(request, cancellationToken);
            HasSavedChanges = true;
            NewPaymentAmount = PaymentInfo.BalanceDue;
            NewPaymentReference = null;
            ShowStatus(PaymentInfo.BalanceDue <= 0
                ? $"Payment of {Formatting.Money(request.Amount)} recorded. The bill is fully paid."
                : $"Payment of {Formatting.Money(request.Amount)} recorded. Balance due: {Formatting.Money(PaymentInfo.BalanceDue)}.");
        });
    }

    [RelayCommand]
    private async Task RemovePaymentAsync(PaymentDetails? payment)
    {
        if (payment is null || PaymentInfo is null)
        {
            return;
        }

        var confirmed = _dialogService.Confirm(
            $"Remove the {Formatting.Money(payment.Amount)} payment recorded on {Formatting.DateTime(payment.PaymentDate)}?\n\n" +
            "Use this only to correct a payment entered by mistake.",
            "Remove payment");
        if (!confirmed)
        {
            return;
        }

        await RunBusyAsync(async () =>
        {
            PaymentInfo = await _paymentService.RemovePaymentAsync(PaymentInfo.InvoiceId, payment.Id);
            HasSavedChanges = true;
            NewPaymentAmount = PaymentInfo.BalanceDue;
            ShowStatus("Payment removed.");
        });
    }

    private async Task LoadPaymentsAsync(CancellationToken cancellationToken)
    {
        if (Sheet is { IsIssued: true, InvoiceId: { } invoiceId })
        {
            PaymentInfo = await _paymentService.GetPaymentsAsync(invoiceId, cancellationToken);
            NewPaymentAmount = PaymentInfo.BalanceDue;
        }
        else
        {
            PaymentInfo = null;
        }
    }

    [RelayCommand(CanExecute = nameof(CanPreviewCommand))]
    private async Task PreviewInvoiceAsync(CancellationToken cancellationToken)
    {
        var document = await LoadDocumentAsync(cancellationToken);
        if (document is not null)
        {
            _windowService.ShowInvoicePreview(document);
        }
    }

    [RelayCommand(CanExecute = nameof(CanPrintCommand))]
    private Task PrintInvoiceAsync(CancellationToken cancellationToken) => PrintAsync(cancellationToken);

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, new DialogCloseRequestedEventArgs(force: false));

    private bool CanAddFee() => IsEditable && !string.IsNullOrWhiteSpace(NewFeeName);

    private bool CanEditFee(FeeRowViewModel? fee) => IsEditable;

    private bool CanEditCommand() => IsEditable;

    private bool CanPreviewCommand() => CanPreview;

    private bool CanPrintCommand() => CanPreview && IsIssued;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPropertyChanged(e);

        if (e.PropertyName == nameof(Sheet))
        {
            OnPropertyChanged(nameof(IsIssued));
            OnPropertyChanged(nameof(IsEditable));
            OnPropertyChanged(nameof(CanPreview));
            OnPropertyChanged(nameof(InvoiceHeading));
            NotifyCommands();
        }

        if (e.PropertyName == nameof(NewFeeName) || e.PropertyName == nameof(IsBusy) || e.PropertyName == nameof(Sheet))
        {
            AddFeeCommand.NotifyCanExecuteChanged();
        }

        if (e.PropertyName == nameof(IsBusy))
        {
            OnPropertyChanged(nameof(CanTakePayment));
            RecordPaymentCommand.NotifyCanExecuteChanged();
            FillBalanceCommand.NotifyCanExecuteChanged();
        }

        if (!_suppressTracking && e.PropertyName is not null && TrackedProperties.Contains(e.PropertyName))
        {
            IsDirty = true;
            Recalculate();
        }
    }

    private async Task PrintAsync(CancellationToken cancellationToken)
    {
        var document = await LoadDocumentAsync(cancellationToken);
        if (document is null)
        {
            return;
        }

        try
        {
            if (_printService.PrintInvoice(document))
            {
                ShowStatus("Invoice sent to the printer.");
            }
        }
        catch (Exception ex)
        {
            LogPrintFailed(ex);
            _dialogService.ShowError("The invoice could not be printed. Check that the printer is connected and try again.");
        }
    }

    private async Task<InvoiceDocument?> LoadDocumentAsync(CancellationToken cancellationToken)
    {
        InvoiceDocument? document = null;
        await RunBusyAsync(async () =>
        {
            if (IsIssued && Sheet?.InvoiceId is { } invoiceId)
            {
                document = await _billingService.GetInvoiceDocumentAsync(invoiceId, cancellationToken);
            }
            else if (TryBuildRequest(out var request))
            {
                document = await _billingService.CreatePreviewAsync(request, cancellationToken);
            }
        });

        return document;
    }

    private bool TryBuildRequest(out SaveInvoiceRequest request)
    {
        request = new SaveInvoiceRequest(JobId, LabourCharge, Discount, TaxRate, OtherFees.Select(f => f.ToFeeLine()).ToList());

        var errors = InvoiceValidator.Validate(request, Sheet?.PartsSubtotal ?? 0);
        if (errors.Count == 0)
        {
            return true;
        }

        _dialogService.ShowWarning(new ValidationException(errors).Message, "Check the bill");
        return false;
    }

    private async Task RunBusyAsync(Func<Task> action)
    {
        IsBusy = true;
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
        }
        catch (BusinessRuleException ex)
        {
            _dialogService.ShowWarning(ex.Message);
        }
        catch (Exception ex)
        {
            LogOperationFailed(ex, Sheet?.JobNumber ?? JobId.ToString(Formatting.India));
            _dialogService.ShowError("That billing action could not be completed. Please try again. The details have been recorded in the application log.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Apply(BillingSheet sheet)
    {
        _suppressTracking = true;
        try
        {
            Sheet = sheet;
            LabourCharge = sheet.LabourCharge;
            Discount = sheet.Discount;
            TaxRate = sheet.TaxRate;

            OtherFees.Clear();
            foreach (var fee in sheet.OtherFees)
            {
                OtherFees.Add(new FeeRowViewModel(fee.Name, fee.Amount));
            }
        }
        finally
        {
            _suppressTracking = false;
        }

        IsDirty = false;
        Recalculate();
    }

    private void OnFeesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
        {
            foreach (FeeRowViewModel fee in e.NewItems)
            {
                fee.PropertyChanged += OnFeeChanged;
            }
        }

        if (e.OldItems is not null)
        {
            foreach (FeeRowViewModel fee in e.OldItems)
            {
                fee.PropertyChanged -= OnFeeChanged;
            }
        }

        if (!_suppressTracking)
        {
            IsDirty = true;
            Recalculate();
        }
    }

    private void OnFeeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_suppressTracking)
        {
            IsDirty = true;
            Recalculate();
        }
    }

    private void Recalculate()
    {
        var request = new SaveInvoiceRequest(JobId, LabourCharge, Discount, TaxRate, OtherFees.Select(f => f.ToFeeLine()).ToList());
        var errors = InvoiceValidator.Validate(request, Sheet?.PartsSubtotal ?? 0);
        ValidationMessage = errors.Count > 0 ? errors[0].Message : null;

        // Show the best possible totals even while one field is invalid.
        Totals = InvoiceCalculator.Calculate(
            Sheet?.PartsSubtotal ?? 0,
            Math.Max(0, LabourCharge),
            OtherFees.Sum(f => Math.Max(0, f.Amount)),
            Math.Max(0, Discount),
            Math.Clamp(TaxRate, 0, 100));
    }

    private void NotifyCommands()
    {
        OnPropertyChanged(nameof(CanTakePayment));
        RecordPaymentCommand.NotifyCanExecuteChanged();
        FillBalanceCommand.NotifyCanExecuteChanged();
        SaveDraftCommand.NotifyCanExecuteChanged();
        GenerateBillCommand.NotifyCanExecuteChanged();
        PreviewInvoiceCommand.NotifyCanExecuteChanged();
        PrintInvoiceCommand.NotifyCanExecuteChanged();
        RemoveFeeCommand.NotifyCanExecuteChanged();
    }

    private async void ShowStatus(string message)
    {
        StatusMessage = message;
        await Task.Delay(TimeSpan.FromSeconds(5));
        if (StatusMessage == message)
        {
            StatusMessage = null;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Loading the bill for job {JobId} failed")]
    private partial void LogLoadFailed(Exception exception, int jobId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Billing action for job {Job} failed")]
    private partial void LogOperationFailed(Exception exception, string job);

    [LoggerMessage(Level = LogLevel.Error, Message = "Printing an invoice failed")]
    private partial void LogPrintFailed(Exception exception);
}
