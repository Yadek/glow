using System.Reflection;

namespace Glow;

internal static class BuildInfo
{
    // AssemblyVersion loses the prerelease suffix. Ignore metadata after '+'
    // so a commit identifier cannot make a stable build look like a preview.
    private static readonly string Version = typeof(BuildInfo).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";

    public static bool IsPrerelease { get; } = Version.Split('+', 2)[0].Contains('-');
    public static bool AutoUpdateCheckEnabled => !IsPrerelease;
}
