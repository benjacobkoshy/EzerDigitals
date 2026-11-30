namespace EzerDigitals.Core.Configuration;

/// <summary>
/// The file-system locations used by the application. All user data lives under a single
/// per-user root directory (by default <c>%LocalAppData%\EzerDigitals</c>), never inside the
/// installation directory.
/// </summary>
public sealed class ApplicationPaths
{
    public const string ApplicationFolderName = "EzerDigitals";
    public const string DatabaseFileName = "ezer-digitals.db";

    public ApplicationPaths(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        RootDirectory = Path.GetFullPath(rootDirectory);
        DatabasePath = Path.Combine(RootDirectory, DatabaseFileName);
        LogDirectory = Path.Combine(RootDirectory, "Logs");
        BackupDirectory = Path.Combine(RootDirectory, "Backups");
    }

    /// <summary>Root directory that holds all application data.</summary>
    public string RootDirectory { get; }

    /// <summary>Full path of the SQLite database file.</summary>
    public string DatabasePath { get; }

    /// <summary>Directory for rolling log files.</summary>
    public string LogDirectory { get; }

    /// <summary>Directory for automatic database backups taken before schema migrations.</summary>
    public string BackupDirectory { get; }

    /// <summary>Creates the standard per-user locations under <c>%LocalAppData%\EzerDigitals</c>.</summary>
    public static ApplicationPaths CreateDefault()
    {
        var localAppData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.Create);

        return new ApplicationPaths(Path.Combine(localAppData, ApplicationFolderName));
    }

    /// <summary>Creates every application directory that does not exist yet.</summary>
    public void EnsureDirectoriesExist()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(BackupDirectory);
    }
}
