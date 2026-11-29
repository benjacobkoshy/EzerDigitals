using EzerDigitals.Core.Configuration;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Infrastructure.Export;
using EzerDigitals.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace EzerDigitals.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers persistence services. A desktop app has no request scope, so a single long-lived
    /// DbContext would grow stale and accumulate tracked entities. Instead, a context factory is
    /// registered, and every unit of work creates and disposes its own short-lived context.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, ApplicationPaths paths)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(paths);

        services.AddDbContextFactory<ApplicationDbContext>(options => SqliteDatabase.Configure(options, paths.DatabasePath));
        services.AddSingleton<DatabaseInitializer>();
        services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
        services.AddSingleton<IExportService, CsvExportService>();

        return services;
    }
}
