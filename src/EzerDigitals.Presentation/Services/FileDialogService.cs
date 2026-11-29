using Microsoft.Win32;

namespace EzerDigitals.Presentation.Services;

/// <summary>File open/save prompts, behind an interface so view models stay testable.</summary>
public interface IFileDialogService
{
    /// <summary>Asks where to save a CSV file. Returns the chosen path, or null if the user cancelled.</summary>
    string? ShowSaveCsvDialog(string suggestedFileName);
}

public sealed class FileDialogService : IFileDialogService
{
    public string? ShowSaveCsvDialog(string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export to CSV",
            FileName = suggestedFileName,
            DefaultExt = ".csv",
            Filter = "CSV file (opens in Excel) (*.csv)|*.csv",
            AddExtension = true,
            OverwritePrompt = true,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
