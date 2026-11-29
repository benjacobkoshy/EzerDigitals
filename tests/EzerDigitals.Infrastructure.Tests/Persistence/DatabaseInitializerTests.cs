using EzerDigitals.Infrastructure.Persistence;
using EzerDigitals.Infrastructure.Tests.TestSupport;
using Microsoft.Data.Sqlite;

namespace EzerDigitals.Infrastructure.Tests.Persistence;

public sealed class DatabaseInitializerTests : IDisposable
{
    private readonly TemporaryAppData _appData = new();

    [Fact]
    public async Task InitializeAsync_CreatesDatabaseAndFolders_WhenNothingExists()
    {
        Assert.False(Directory.Exists(_appData.Paths.RootDirectory));

        await _appData.InitializeDatabaseAsync();

        Assert.True(File.Exists(_appData.Paths.DatabasePath));
        Assert.True(Directory.Exists(_appData.Paths.LogDirectory));
        Assert.True(Directory.Exists(_appData.Paths.BackupDirectory));
    }

    [Fact]
    public async Task InitializeAsync_PreservesExistingData_WhenRunAgain()
    {
        await _appData.InitializeDatabaseAsync();

        await using (var connection = _appData.OpenConnection())
        {
            await ExecuteAsync(connection, "CREATE TABLE ProbeData (Value TEXT NOT NULL);");
            await ExecuteAsync(connection, "INSERT INTO ProbeData (Value) VALUES ('keep-me');");
        }

        // A second startup must not drop or recreate the database.
        await _appData.InitializeDatabaseAsync();

        await using var verify = _appData.OpenConnection();
        await using var command = verify.CreateCommand();
        command.CommandText = "SELECT Value FROM ProbeData;";
        var value = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);

        Assert.Equal("keep-me", value);
    }

    [Fact]
    public async Task InitializeAsync_EnablesWriteAheadLoggingAndForeignKeys()
    {
        await _appData.InitializeDatabaseAsync();

        await using var connection = _appData.OpenConnection();

        Assert.Equal("wal", await ScalarAsync(connection, "PRAGMA journal_mode;"));
        Assert.Equal(1L, await ScalarAsync(connection, "PRAGMA foreign_keys;"));
    }

    public void Dispose() => _appData.Dispose();

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<object?> ScalarAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }
}
