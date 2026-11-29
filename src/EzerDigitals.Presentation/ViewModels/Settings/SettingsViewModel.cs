using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzerDigitals.Core.Configuration;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Services;
using EzerDigitals.Core.Validation;
using EzerDigitals.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.ViewModels.Settings;

/// <summary>Shop details printed on invoices, plus application and storage information.</summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly ShopSettingsService _shopSettingsService;
    private readonly IDialogService _dialogService;
    private readonly ILogger<SettingsViewModel> _logger;

    public SettingsViewModel(
        ApplicationPaths paths,
        ShopSettingsService shopSettingsService,
        IDialogService dialogService,
        ILogger<SettingsViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(paths);

        _shopSettingsService = shopSettingsService;
        _dialogService = dialogService;
        _logger = logger;

        DataDirectory = paths.RootDirectory;
        DatabasePath = paths.DatabasePath;
        LogDirectory = paths.LogDirectory;
        BackupDirectory = paths.BackupDirectory;
    }

    public string ApplicationVersion { get; } = ViewModels.ApplicationVersion.Current;

    public string DataDirectory { get; }

    public string DatabasePath { get; }

    public string LogDirectory { get; }

    public string BackupDirectory { get; }

    [ObservableProperty]
    public partial string? ShopName { get; set; }

    [ObservableProperty]
    public partial string? Address { get; set; }

    [ObservableProperty]
    public partial string? Phone { get; set; }

    [ObservableProperty]
    public partial string? Email { get; set; }

    [ObservableProperty]
    public partial string? Gstin { get; set; }

    [ObservableProperty]
    public partial decimal DefaultTaxRate { get; set; }

    [ObservableProperty]
    public partial string? InvoiceFooter { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial bool IsLoaded { get; private set; }

    [ObservableProperty]
    public partial string? StatusMessage { get; private set; }

    public override async Task OnNavigatedToAsync(CancellationToken cancellationToken)
    {
        try
        {
            var profile = await _shopSettingsService.GetAsync(cancellationToken);
            ShopName = profile.ShopName;
            Address = profile.Address;
            Phone = profile.Phone;
            Email = profile.Email;
            Gstin = profile.Gstin;
            DefaultTaxRate = profile.DefaultTaxRate;
            InvoiceFooter = profile.InvoiceFooter;
            IsLoaded = true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            LogLoadFailed(ex);
            StatusMessage = "Shop details could not be loaded.";
        }
    }

    [RelayCommand(CanExecute = nameof(IsLoaded))]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        var profile = new ShopProfile(ShopName ?? string.Empty, Address, Phone, Email, Gstin, DefaultTaxRate, InvoiceFooter);
        var errors = ShopProfileValidator.Validate(profile);
        ReplaceErrors(errors.Select(e => (e.PropertyName, e.Message)));
        if (errors.Count > 0)
        {
            _dialogService.ShowWarning(new ValidationException(errors).Message, "Check the shop details");
            return;
        }

        try
        {
            await _shopSettingsService.SaveAsync(profile, cancellationToken);
            Gstin = Gstin?.Trim().ToUpperInvariant();
            StatusMessage = "Shop details saved. They will appear on new invoice printouts.";
        }
        catch (BusinessRuleException ex)
        {
            _dialogService.ShowWarning(ex.Message);
        }
        catch (Exception ex)
        {
            LogSaveFailed(ex);
            _dialogService.ShowError("Shop details could not be saved. Please try again.");
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Loading shop settings failed")]
    private partial void LogLoadFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Saving shop settings failed")]
    private partial void LogSaveFailed(Exception exception);
}
