using EzerDigitals.Core.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EzerDigitals.Infrastructure.Persistence;

/// <summary>
/// Used only by the <c>dotnet ef</c> tooling, so migrations can be created without starting the WPF app.
/// It points at the same per-user database the application uses.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var paths = ApplicationPaths.CreateDefault();
        paths.EnsureDirectoriesExist();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>();
        SqliteDatabase.Configure(options, paths.DatabasePath);

        return new ApplicationDbContext(options.Options);
    }
}
