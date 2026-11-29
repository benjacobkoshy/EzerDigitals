using EzerDigitals.Core.Configuration;
using EzerDigitals.Core.Services;
using EzerDigitals.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace EzerDigitals.Infrastructure.Tests.TestSupport;

/// <summary>
/// An isolated application-data folder under the system temp directory, wired up with the production
/// registrations (<see cref="InfrastructureServiceCollectionExtensions.AddInfrastructure"/> plus the Core
/// services) and a controllable clock. Each test gets its own folder, which is deleted on dispose, so
/// the real %LocalAppData% database is never touched.
/// </summary>
internal sealed class TemporaryAppData : IDisposable
{
    private readonly ServiceProvider _services;

    public TemporaryAppData()
    {
        var root = Path.Combine(Path.GetTempPath(), "EzerDigitals.Tests", Guid.NewGuid().ToString("N"));
        Paths = new ApplicationPaths(root);

        _services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(Paths)
            .AddSingleton<TimeProvider>(Clock)
            .AddInfrastructure(Paths)
            .AddSingleton<TechnicianJobService>()
            .AddSingleton<CustomerService>()
            .AddSingleton<BillingService>()
            .AddSingleton<PaymentService>()
            .AddSingleton<DashboardService>()
            .AddSingleton<ShopSettingsService>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public ApplicationPaths Paths { get; }

    public TestClock Clock { get; } = new(new DateTimeOffset(2026, 11, 28, 10, 30, 0, TimeSpan.Zero));

    public T GetRequiredService<T>()
        where T : notnull => _services.GetRequiredService<T>();

    /// <summary>Creates the database and applies migrations, as the app does at startup.</summary>
    public async Task InitializeDatabaseAsync() =>
        await GetRequiredService<DatabaseInitializer>().InitializeAsync(TestContext.Current.CancellationToken);

    public SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(SqliteDatabase.CreateConnectionString(Paths.DatabasePath));
        connection.Open();
        return connection;
    }

    public void Dispose()
    {
        _services.Dispose();

        // Pooled connections keep the file open on Windows, so release them before deleting.
        SqliteConnection.ClearAllPools();

        if (Directory.Exists(Paths.RootDirectory))
        {
            Directory.Delete(Paths.RootDirectory, recursive: true);
        }
    }
}

/// <summary>A fixed clock in UTC, so dates and financial years in tests are deterministic.</summary>
internal sealed class TestClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => Now;
}
