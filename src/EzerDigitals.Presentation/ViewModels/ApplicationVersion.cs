using System.Reflection;

namespace EzerDigitals.Presentation.ViewModels;

/// <summary>The product version shown to users, without the source-revision suffix.</summary>
internal static class ApplicationVersion
{
    public static string Current { get; } = Resolve();

    private static string Resolve()
    {
        var informational = typeof(ApplicationVersion).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (string.IsNullOrWhiteSpace(informational))
        {
            return typeof(ApplicationVersion).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        }

        var metadataStart = informational.IndexOf('+', StringComparison.Ordinal);
        return metadataStart >= 0 ? informational[..metadataStart] : informational;
    }
}
