using EzerDigitals.Core.Configuration;

namespace EzerDigitals.Core.Tests.Configuration;

public sealed class ApplicationPathsTests
{
    [Fact]
    public void CreateDefault_StoresDataUnderLocalAppData()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        var paths = ApplicationPaths.CreateDefault();

        Assert.Equal(Path.Combine(localAppData, "EzerDigitals"), paths.RootDirectory);
        Assert.Equal(Path.Combine(localAppData, "EzerDigitals", "ezer-digitals.db"), paths.DatabasePath);
        Assert.Equal(Path.Combine(localAppData, "EzerDigitals", "Logs"), paths.LogDirectory);
    }

    [Fact]
    public void CreateDefault_DoesNotUseTheInstallationDirectory()
    {
        var paths = ApplicationPaths.CreateDefault();

        Assert.False(
            paths.DatabasePath.StartsWith(AppContext.BaseDirectory, StringComparison.OrdinalIgnoreCase),
            "The database must not be stored next to the executable.");
    }

    [Fact]
    public void Constructor_NormalisesRelativeRoot()
    {
        var paths = new ApplicationPaths("relative-root");

        Assert.True(Path.IsPathFullyQualified(paths.RootDirectory));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankRoot(string root)
    {
        Assert.ThrowsAny<ArgumentException>(() => new ApplicationPaths(root));
    }
}
