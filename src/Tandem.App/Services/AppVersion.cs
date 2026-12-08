using System.Reflection;

namespace Tandem.App.Services;

/// <summary>The application's own version, as the build stamps it (Directory.Build.props, &lt;Version&gt;).</summary>
public static class AppVersion
{
    /// <summary>"0.9.0": the informational version without the source revision the SDK appends ("+abc123").</summary>
    public static string Current { get; } = ReadVersion();

    private static string ReadVersion()
    {
        var assembly = typeof(AppVersion).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrEmpty(informational))
        {
            var plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus < 0 ? informational : informational[..plus];
        }
        return assembly.GetName().Version?.ToString(3) ?? "0.0.0";
    }
}
