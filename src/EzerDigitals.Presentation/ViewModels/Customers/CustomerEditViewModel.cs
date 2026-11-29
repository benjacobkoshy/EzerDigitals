using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Services;
using EzerDigitals.Core.Validation;
using EzerDigitals.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.ViewModels.Customers;

/// <summary>Add / edit customer dialog. Save validates, stores and closes.</summary>
public sealed partial class CustomerEditViewModel(
    CustomerService customerService,
    IDialogService dialogService,
    ILogger<CustomerEditViewModel> logger) : ViewModelBase, IDialogViewModel
{
    private static readonly HashSet<string> TrackedProperties =
        [nameof(Name), nameof(MobileNumber), nameof(AlternateMobileNumber), nameof(Address)];

    private readonly HashSet<string> _touched = new(StringComparer.Ordinal);
    private bool _suppressTracking;
    private bool _showAllErrors;

    public event EventHandler<DialogCloseRequestedEventArgs>? CloseRequested;

    public bool HasSavedChanges { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle), nameof(IsNew))]
    public partial int? CustomerId { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    public partial string? CustomerCode { get; private set; }

    [ObservableProperty]
    public partial string? Name { get; set; }

    [ObservableProperty]
    public partial string? MobileNumber { get; set; }

    [ObservableProperty]
    public partial string? AlternateMobileNumber { get; set; }

    [ObservableProperty]
    public partial string? Address { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string? LoadError { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    public bool IsNew => CustomerId is null;

    public string WindowTitle => IsNew ? "Customer · New" : $"Customer · {CustomerCode}";

    public async Task LoadAsync(int? customerId, CancellationToken cancellationToken = default)
    {
        if (customerId is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var customer = await customerService.GetAsync(customerId.Value, cancellationToken);
            _suppressTracking = true;
            CustomerId = customer.Id;
            CustomerCode = customer.CustomerCode;
            Name = customer.Name;
            MobileNumber = Core.Validation.MobileNumber.Format(customer.MobileNumber);
            AlternateMobileNumber = Core.Validation.MobileNumber.Format(customer.AlternateMobileNumber);
            Address = customer.Address;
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
            LogLoadFailed(ex, customerId.Value);
            LoadError = "This customer could not be loaded. Close the window and try again.";
        }
        finally
        {
            _suppressTracking = false;
            IsDirty = false;
            IsBusy = false;
        }
    }

    public bool CanClose() =>
        !IsBusy && (!IsDirty || dialogService.Confirm("You have unsaved changes. Close and discard them?", "Discard changes"));

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPropertyChanged(e);

        if (!_suppressTracking && e.PropertyName is not null && TrackedProperties.Contains(e.PropertyName))
        {
            _touched.Add(e.PropertyName);
            IsDirty = true;
            Validate();
        }
    }

    private bool CanSave() => !IsBusy && LoadError is null;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        _showAllErrors = true;
        var request = BuildRequest();
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            dialogService.ShowWarning(new ValidationException(errors).Message, "Check the customer details");
            return;
        }

        IsBusy = true;
        try
        {
            await customerService.SaveAsync(request, cancellationToken);
            HasSavedChanges = true;
            IsDirty = false;
            CloseRequested?.Invoke(this, new DialogCloseRequestedEventArgs(force: true));
        }
        catch (ValidationException ex)
        {
            ReplaceErrors(ex.Errors.Select(e => (e.PropertyName, e.Message)));
            dialogService.ShowWarning(ex.Message, "Check the customer details");
        }
        catch (BusinessRuleException ex)
        {
            dialogService.ShowWarning(ex.Message);
        }
        catch (Exception ex)
        {
            LogSaveFailed(ex);
            dialogService.ShowError("The customer could not be saved. Please try again. The details have been recorded in the application log.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, new DialogCloseRequestedEventArgs(force: false));

    private SaveCustomerRequest BuildRequest() => new()
    {
        Id = CustomerId,
        Name = Name ?? string.Empty,
        MobileNumber = MobileNumber ?? string.Empty,
        AlternateMobileNumber = AlternateMobileNumber,
        Address = Address,
    };

    private IReadOnlyList<ValidationError> Validate(SaveCustomerRequest? request = null)
    {
        var errors = CustomerValidator.Validate(request ?? BuildRequest());
        ReplaceErrors(errors
            .Where(e => _showAllErrors || _touched.Contains(e.PropertyName))
            .Select(e => (e.PropertyName, e.Message)));
        return errors;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Loading customer {CustomerId} failed")]
    private partial void LogLoadFailed(Exception exception, int customerId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Saving a customer failed")]
    private partial void LogSaveFailed(Exception exception);
}
