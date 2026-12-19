using System.Windows.Documents;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzerDigitals.Core.DTOs;
using EzerDigitals.Presentation.Printing;
using EzerDigitals.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.ViewModels.Jobs;

/// <summary>Shows a printable job card and prints it.</summary>
public sealed partial class JobCardPreviewViewModel(
    IPrintService printService,
    IDialogService dialogService,
    ILogger<JobCardPreviewViewModel> logger) : ViewModelBase, IDialogViewModel
{
    private JobDetails? _job;
    private ShopProfile? _shop;

    public event EventHandler<DialogCloseRequestedEventArgs>? CloseRequested;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    public partial FlowDocument? Document { get; private set; }

    public string Title => _job is null ? "Job Card Preview" : $"Job Card Preview · {_job.JobNumber}";

    public void Load(JobDetails job, ShopProfile shop)
    {
        _job = job;
        _shop = shop;
        Document = JobCardFlowDocumentBuilder.Build(job, shop);
    }

    public bool CanClose() => true;

    [RelayCommand]
    private void Print()
    {
        if (_job is null || _shop is null)
        {
            return;
        }

        try
        {
            printService.PrintJobCard(_job, _shop);
        }
        catch (Exception ex)
        {
            LogPrintFailed(ex, _job.JobNumber);
            dialogService.ShowError("The job card could not be printed. Check that the printer is connected and try again.");
        }
    }

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, new DialogCloseRequestedEventArgs(force: true));

    [LoggerMessage(Level = LogLevel.Error, Message = "Printing job card {JobNumber} failed")]
    private partial void LogPrintFailed(Exception exception, string jobNumber);
}
