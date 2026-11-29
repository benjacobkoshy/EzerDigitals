using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EzerDigitals.Infrastructure.Persistence;

/// <summary>Builds the SQLite connection settings shared by the application, tooling and tests.</summary>
internal static class SqliteDatabase
{
    public static string CreateConnectionString(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        return new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            Pooling = true,
            DefaultTimeout = 30,
        }.ToString();
    }

    public static void Configure(DbContextOptionsBuilder options, string databasePath)
    {
        options.UseSqlite(
            CreateConnectionString(databasePath),
            sqlite => sqlite.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName));
    }
}
