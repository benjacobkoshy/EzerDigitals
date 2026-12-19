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
using EzerDigitals.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.ViewModels.Jobs;

/// <summary>
/// The Create / Update Technician Job form. The same view model serves both modes.
/// <list type="bullet">
/// <item><b>Save</b>: validates and saves, and keeps the window open.</item>
/// <item><b>Submit</b>: validates, saves and closes the window.</item>
/// <item><b>Print</b>: saves any changes, then opens the job card preview, which prints it.</item>
/// <item><b>Cancel</b>: closes, asking first if there are unsaved changes.</item>
/// </list>
/// </summary>
public sealed partial class TechnicianJobEditViewModel : ViewModelBase, IDialogViewModel
{
    private static readonly HashSet<string> TrackedProperties =
    [
        nameof(CustomerName), nameof(MobileNumber), nameof(Address), nameof(Status), nameof(DeviceCategory),
        nameof(Brand), nameof(Model), nameof(SerialNumber), nameof(ProblemReported), nameof(ServiceNotes),
    ];

    private readonly TechnicianJobService _jobService;
    private readonly CustomerService _customerService;
    private readonly ShopSettingsService _shopSettingsService;
    private readonly IWindowService _windowService;
    private readonly IDialogService _dialogService;
    private readonly ILogger<TechnicianJobEditViewModel> _logger;
    private readonly Debouncer _customerLookup = new(TimeSpan.FromMilliseconds(400));
    private readonly HashSet<string> _touchedProperties = new(StringComparer.Ordinal);
    private bool _suppressTracking;
    private bool _showAllErrors;

    public TechnicianJobEditViewModel(
        TechnicianJobService jobService,
        CustomerService customerService,
        ShopSettingsService shopSettingsService,
        IWindowService windowService,
        IDialogService dialogService,
        ILogger<TechnicianJobEditViewModel> logger)
    {
        _jobService = jobService;
        _customerService = customerService;
        _shopSettingsService = shopSettingsService;
        _windowService = windowService;
        _dialogService = dialogService;
        _logger = logger;

        Parts.CollectionChanged += OnPartsCollectionChanged;

        _suppressTracking = true;
        JobDate = DateTime.Now;
        Status = JobStatus.New;
        _suppressTracking = false;
    }

    public event EventHandler<DialogCloseRequestedEventArgs>? CloseRequested;

    public IReadOnlyList<JobStatus> Statuses { get; } = JobStatusExtensions.All;

    public IReadOnlyList<string> DeviceCategories { get; } =
    [
        "Mobile Phone", "Tablet", "Laptop", "Desktop / PC", "Television", "Printer", "Smart Watch",
        "Speaker / Audio", "Gaming Console", "Camera", "Other",
    ];

    public ObservableCollection<JobPartRowViewModel> Parts { get; } = [];

    /// <summary>True when at least one save succeeded, so the caller should refresh.</summary>
    public bool HasSavedChanges { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNewJob), nameof(WindowTitle), nameof(JobNumberDisplay))]
    public partial int? JobId { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle), nameof(JobNumberDisplay))]
    public partial string? JobNumber { get; private set; }

    [ObservableProperty]
    public partial DateTime JobDate { get; private set; }

    [ObservableProperty]
    public partial string? CustomerCode { get; private set; }

    [ObservableProperty]
    public partial string? CustomerName { get; set; }

    [ObservableProperty]
    public partial string? MobileNumber { get; set; }

    [ObservableProperty]
    public partial string? Address { get; set; }

    [ObservableProperty]
    public partial JobStatus Status { get; set; }

    [ObservableProperty]
    public partial string? DeviceCategory { get; set; }

    [ObservableProperty]
    public partial string? Brand { get; set; }

    [ObservableProperty]
    public partial string? Model { get; set; }

    [ObservableProperty]
    public partial string? SerialNumber { get; set; }

    [ObservableProperty]
    public partial string? ProblemReported { get; set; }

    [ObservableProperty]
    public partial string? ServiceNotes { get; set; }

    [ObservableProperty]
    public partial decimal PartsTotal { get; private set; }

    [ObservableProperty]
    public partial string? CustomerHint { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(SubmitCommand), nameof(PrintCommand), nameof(AddPartCommand), nameof(RemovePartCommand))]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(SubmitCommand), nameof(PrintCommand), nameof(AddPartCommand), nameof(RemovePartCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(SubmitCommand), nameof(PrintCommand))]
    public partial string? LoadError { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    [ObservableProperty]
    public partial string? StatusMessage { get; private set; }

    public bool IsNewJob => JobId is null;

    public string WindowTitle => IsNewJob ? "Technician · New Job" : $"Technician · Update Job {JobNumber}";

    public string JobNumberDisplay => JobNumber ?? "Assigned on save";

    /// <summary>Loads an existing job, or prepares an empty form when <paramref name="jobId"/> is null.</summary>
    public async Task LoadAsync(int? jobId, CancellationToken cancellationToken = default)
    {
        if (jobId is null)
        {
            ResetTracking();
            return;
        }

        IsLoading = true;
        LoadError = null;
        try
        {
            var job = await _jobService.GetJobAsync(jobId.Value, cancellationToken);
            Apply(job);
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
            LogLoadFailed(ex, jobId.Value);
            LoadError = "This job could not be loaded. Close the window and try again.";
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

        return !IsDirty || _dialogService.Confirm("You have unsaved changes. Close and discard them?", "Discard changes");
    }

    private bool CanEdit() => !IsBusy && !IsLoading && LoadError is null;

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task SaveAsync(CancellationToken cancellationToken) => await PersistAsync(closeWhenDone: false, cancellationToken);

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task SubmitAsync(CancellationToken cancellationToken) => await PersistAsync(closeWhenDone: true, cancellationToken);

    /// <summary>
    /// Opens the job card preview, ready to print. Unsaved changes are saved first, so a new job has its number and the paper
    /// always matches the stored job.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task PrintAsync(CancellationToken cancellationToken)
    {
        if ((IsNewJob || IsDirty) && !await PersistAsync(closeWhenDone: false, cancellationToken))
        {
            return;
        }

        if (JobId is not { } jobId)
        {
            return;
        }

        try
        {
            var job = await _jobService.GetJobAsync(jobId, cancellationToken);
            var shop = await _shopSettingsService.GetAsync(cancellationToken);
            _windowService.ShowJobCardPreview(job, shop);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (BusinessRuleException ex)
        {
            _dialogService.ShowWarning(ex.Message);
        }
        catch (Exception ex)
        {
            LogPreviewFailed(ex, JobNumber ?? "(new)");
            _dialogService.ShowError("The job card could not be opened. Please try again. The details have been recorded in the application log.");
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, new DialogCloseRequestedEventArgs(force: false));

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void AddPart() => Parts.Add(new JobPartRowViewModel());

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void RemovePart(JobPartRowViewModel? row)
    {
        if (row is not null)
        {
            Parts.Remove(row);
        }
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPropertyChanged(e);

        if (_suppressTracking || e.PropertyName is null || !TrackedProperties.Contains(e.PropertyName))
        {
            return;
        }

        _touchedProperties.Add(e.PropertyName);
        IsDirty = true;
        Validate();

        if (e.PropertyName == nameof(MobileNumber))
        {
            QueueCustomerLookup();
        }
    }

    /// <summary>Validates and saves. Returns true if the job was saved.</summary>
    private async Task<bool> PersistAsync(bool closeWhenDone, CancellationToken cancellationToken)
    {
        _showAllErrors = true;
        var request = BuildRequest();
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            _dialogService.ShowWarning(new ValidationException(errors).Message, "Check the job details");
            return false;
        }

        IsBusy = true;
        StatusMessage = null;
        try
        {
            var result = await _jobService.SaveJobAsync(request, cancellationToken);
            HasSavedChanges = true;
            IsDirty = false;

            if (closeWhenDone)
            {
                CloseRequested?.Invoke(this, new DialogCloseRequestedEventArgs(force: true));
                return true;
            }

            // Reload so that new parts get their ids and the form shows exactly what was stored.
            Apply(await _jobService.GetJobAsync(result.Id, cancellationToken));
            ShowStatus(result.WasCreated ? $"Job {result.JobNumber} created." : $"Job {result.JobNumber} saved.");
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (ValidationException ex)
        {
            ApplyErrors(ex.Errors);
            _dialogService.ShowWarning(ex.Message, "Check the job details");
        }
        catch (BusinessRuleException ex)
        {
            _dialogService.ShowWarning(ex.Message);
        }
        catch (Exception ex)
        {
            LogSaveFailed(ex, JobNumber ?? "(new)");
            _dialogService.ShowError("The job could not be saved. Please try again. The details have been recorded in the application log.");
        }
        finally
        {
            IsBusy = false;
        }

        return false;
    }

    private SaveJobRequest BuildRequest() => new()
    {
        Id = JobId,
        CustomerName = CustomerName ?? string.Empty,
        MobileNumber = MobileNumber ?? string.Empty,
        Address = Address,
        Status = Status,
        DeviceCategory = DeviceCategory,
        Brand = Brand,
        Model = Model,
        SerialNumber = SerialNumber,
        ProblemReported = ProblemReported ?? string.Empty,
        ServiceNotes = ServiceNotes,
        Parts = Parts.Select(p => p.ToRequest()).ToList(),
    };

    private IReadOnlyList<ValidationError> Validate(SaveJobRequest? request = null)
    {
        var errors = JobValidator.Validate(request ?? BuildRequest());
        ApplyErrors(errors);
        return errors;
    }

    /// <summary>Shows errors for fields the user has touched, or for everything after a save attempt.</summary>
    private void ApplyErrors(IReadOnlyList<ValidationError> errors)
    {
        ReplaceErrors(errors
            .Where(e => !e.PropertyName.StartsWith(nameof(SaveJobRequest.Parts), StringComparison.Ordinal))
            .Where(e => _showAllErrors || _touchedProperties.Contains(e.PropertyName))
            .Select(e => (e.PropertyName, e.Message)));

        for (var i = 0; i < Parts.Count; i++)
        {
            var row = Parts[i];
            var prefix = JobValidator.PartPropertyName(i, string.Empty);
            row.SetErrors(errors
                .Where(e => e.PropertyName.StartsWith(prefix, StringComparison.Ordinal) && (_showAllErrors || row.IsTouched))
                .Select(e => (e.PropertyName[prefix.Length..], e.Message)));
        }
    }

    private void Apply(JobDetails job)
    {
        _suppressTracking = true;
        try
        {
            JobId = job.Id;
            JobNumber = job.JobNumber;
            JobDate = job.JobDate;
            CustomerCode = job.CustomerCode;
            CustomerName = job.CustomerName;
            MobileNumber = job.MobileNumber;
            Address = job.Address;
            Status = job.Status;
            DeviceCategory = job.DeviceCategory;
            Brand = job.Brand;
            Model = job.Model;
            SerialNumber = job.SerialNumber;
            ProblemReported = job.ProblemReported;
            ServiceNotes = job.ServiceNotes;
            CustomerHint = $"Customer {job.CustomerCode}";

            Parts.Clear();
            foreach (var part in job.Parts)
            {
                Parts.Add(new JobPartRowViewModel(part));
            }
        }
        finally
        {
            _suppressTracking = false;
        }

        ResetTracking();
    }

    private void ResetTracking()
    {
        _touchedProperties.Clear();
        _showAllErrors = false;
        ClearErrors();
        foreach (var row in Parts)
        {
            row.SetErrors([]);
        }

        RecalculateTotal();
        IsDirty = false;
    }

    private void OnPartsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (JobPartRowViewModel row in e.OldItems)
            {
                row.PropertyChanged -= OnPartChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (JobPartRowViewModel row in e.NewItems)
            {
                row.PropertyChanged += OnPartChanged;
            }
        }

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            // Clear() does not report old items; rows are recreated on every load, so nothing leaks.
            RecalculateTotal();
            return;
        }

        RecalculateTotal();
        if (!_suppressTracking)
        {
            IsDirty = true;
            Validate();
        }
    }

    private void OnPartChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(JobPartRowViewModel.HasErrors) or nameof(JobPartRowViewModel.LineTotal))
        {
            if (e.PropertyName == nameof(JobPartRowViewModel.LineTotal))
            {
                RecalculateTotal();
            }

            return;
        }

        if (!_suppressTracking)
        {
            IsDirty = true;
            Validate();
        }
    }

    private void RecalculateTotal() => PartsTotal = Parts.Sum(p => p.LineTotal);

    private void QueueCustomerLookup()
    {
        if (!Core.Validation.MobileNumber.TryNormalize(MobileNumber, out _))
        {
            _customerLookup.Cancel();
            CustomerHint = null;
            return;
        }

        _customerLookup.Run(async token =>
        {
            try
            {
                var customer = await _customerService.FindByMobileAsync(MobileNumber, token);
                if (customer is null)
                {
                    CustomerHint = "New customer – will be added when the job is saved.";
                    return;
                }

                CustomerHint = $"Existing customer {customer.CustomerCode} · {customer.Name}";
                if (string.IsNullOrWhiteSpace(CustomerName))
                {
                    CustomerName = customer.Name;
                }

                if (string.IsNullOrWhiteSpace(Address))
                {
                    Address = customer.Address;
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                // The lookup is only a convenience; saving still matches the customer reliably.
                LogLookupFailed(ex);
                CustomerHint = null;
            }
        });
    }

    private async void ShowStatus(string message)
    {
        StatusMessage = message;
        await Task.Delay(TimeSpan.FromSeconds(4));
        if (StatusMessage == message)
        {
            StatusMessage = null;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Loading job {JobId} failed")]
    private partial void LogLoadFailed(Exception exception, int jobId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Saving job {JobNumber} failed")]
    private partial void LogSaveFailed(Exception exception, string jobNumber);

    [LoggerMessage(Level = LogLevel.Error, Message = "Preparing job card {JobNumber} failed")]
    private partial void LogPreviewFailed(Exception exception, string jobNumber);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Customer lookup by mobile number failed")]
    private partial void LogLookupFailed(Exception exception);
}
