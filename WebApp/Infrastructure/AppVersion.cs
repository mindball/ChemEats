using System.Reflection;

namespace WebApp.Infrastructure;

/// <summary>
/// Version of the client running in the browser, set from the git tag at build time (see WebApp.csproj).
/// </summary>
public static class AppVersion
{
    public const string Unknown = "dev";

    public static string Current { get; } = Resolve(
        typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    public static string Resolve(string? informationalVersion) =>
        string.IsNullOrWhiteSpace(informationalVersion) ? Unknown : informationalVersion.Trim();
}
