using EzerDigitals.Core.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EzerDigitals.Infrastructure.Persistence;

/// <summary>
/// Prepares the database at startup. It creates the database when it does not exist and applies
/// pending EF Core migrations. It never deletes or recreates an existing database. Before migrating
/// an existing database, it takes an online backup so a failed upgrade cannot lose business data.
/// </summary>
public sealed partial class DatabaseInitializer(
    IDbContextFactory<ApplicationDbContext> contextFactory,
    ApplicationPaths paths,
    ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        paths.EnsureDirectoriesExist();

        var databaseExisted = File.Exists(paths.DatabasePath);

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);

        var pendingMigrations = (await context.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToList();
        LogInitializing(databaseExisted, pendingMigrations.Count);

        if (databaseExisted && pendingMigrations.Count > 0)
        {
            var backupFileName = BackupDatabase();
            LogBackupCreated(backupFileName);
        }

        await context.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);

        // Write-ahead logging gives better durability and lets readers proceed while a write is in progress.
        // The mode is persistent, so this is a no-op after the first run.
        await context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken).ConfigureAwait(false);

        LogInitialized(pendingMigrations.Count);
    }

    /// <summary>Backs up the current database and returns the backup's file name.</summary>
    private string BackupDatabase()
    {
        var backupFileName = string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"ezer-digitals-{DateTime.Now:yyyyMMdd-HHmmss}-pre-migration.db");
        var backupPath = Path.Combine(paths.BackupDirectory, backupFileName);

        // Uses SQLite's online backup API, which copies a consistent snapshot even in WAL mode.
        using var source = new SqliteConnection(SqliteDatabase.CreateConnectionString(paths.DatabasePath));
        using var destination = new SqliteConnection(SqliteDatabase.CreateConnectionString(backupPath));
        source.Open();
        destination.Open();
        source.BackupDatabase(destination);

        return backupFileName;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Initializing database (existing: {DatabaseExisted}, pending migrations: {PendingMigrationCount})")]
    private partial void LogInitializing(bool databaseExisted, int pendingMigrationCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database backup created before migration: {BackupFileName}")]
    private partial void LogBackupCreated(string backupFileName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database ready ({AppliedMigrationCount} migration(s) applied)")]
    private partial void LogInitialized(int appliedMigrationCount);
}
