using System.Globalization;
using System.IO;
using EzerDigitals.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Presentation.Services;

/// <summary>
/// The shared "Export CSV" flow used by every list: ask for a file name, run the export, and tell the
/// user the result. Errors are logged and shown as a friendly message.
/// </summary>
public sealed partial class ExportRunner(
    IExportService exportService,
    IFileDialogService fileDialogService,
    IDialogService dialogService,
    ILogger<ExportRunner> logger)
{
    public IExportService Exports => exportService;

    /// <summary>Runs an export. <paramref name="baseName"/> becomes e.g. "technician-jobs-2026-11-28.csv".</summary>
    public async Task RunAsync(string baseName, string description, Func<string, Task<int>> export)
    {
        ArgumentNullException.ThrowIfNull(export);

        var suggested = string.Create(CultureInfo.InvariantCulture, $"{baseName}-{DateTime.Now:yyyy-MM-dd}.csv");
        var path = fileDialogService.ShowSaveCsvDialog(suggested);
        if (path is null)
        {
            return;
        }

        try
        {
            var count = await export(path);
            dialogService.ShowInformation(
                count == 0
                    ? $"There were no {description} to export. An empty file with column headings was saved."
                    : $"Exported {count} {description} to:\n{path}",
                "Export complete");
        }
        catch (IOException ex)
        {
            LogExportFailed(ex, description);
            dialogService.ShowError("The file could not be saved. If it is open in Excel, close it and try again.");
        }
        catch (UnauthorizedAccessException ex)
        {
            LogExportFailed(ex, description);
            dialogService.ShowError("You do not have permission to save in that folder. Choose another location, such as Documents.");
        }
        catch (Exception ex)
        {
            LogExportFailed(ex, description);
            dialogService.ShowError("The export could not be completed. The details have been recorded in the application log.");
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Exporting {Description} failed")]
    private partial void LogExportFailed(Exception exception, string description);
}
