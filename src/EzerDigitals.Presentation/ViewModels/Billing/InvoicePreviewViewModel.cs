using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Presentation.Printing;
using EzerDigitals.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.ViewModels.Billing;

/// <summary>Shows a printable invoice and prints it.</summary>
public sealed partial class InvoicePreviewViewModel(
    IPrintService printService,
    IDialogService dialogService,
    ILogger<InvoicePreviewViewModel> logger) : ViewModelBase, IDialogViewModel
{
    public event EventHandler<DialogCloseRequestedEventArgs>? CloseRequested;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    public partial InvoiceDocument? Document { get; set; }

    public string Title => Document switch
    {
        null => "Invoice Preview",
        { IsDraft: true } => "Invoice Preview · Draft",
        { } d => $"Invoice Preview · {d.InvoiceNumber}",
    };

    public bool CanClose() => true;

    [RelayCommand]
    private void Print()
    {
        if (Document is null)
        {
            return;
        }

        if (Document.IsDraft && !dialogService.Confirm(
                "This is a draft and not a valid invoice. Generate the bill first to get an invoice number.\n\nPrint the draft anyway?",
                "Print draft"))
        {
            return;
        }

        try
        {
            printService.PrintInvoice(Document);
        }
        catch (Exception ex)
        {
            LogPrintFailed(ex);
            dialogService.ShowError("The invoice could not be printed. Check that the printer is connected and try again.");
        }
    }

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, new DialogCloseRequestedEventArgs(force: true));

    [LoggerMessage(Level = LogLevel.Error, Message = "Printing an invoice from the preview failed")]
    private partial void LogPrintFailed(Exception exception);
}
