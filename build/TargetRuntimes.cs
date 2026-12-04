using System.Runtime.InteropServices;

namespace Build;

/// <summary>
/// Provides the runtime identifiers SHADE Kit Core ships self-contained single-file binaries for, grouped by the
/// operating system of the runner that builds them.
/// </summary>
public static class TargetRuntimes
{
    /// <summary>
    /// Returns the runtime identifiers to publish on the operating system the build runs on.
    /// </summary>
    /// <remarks>
    /// A binary is published only on the operating system it targets, so a release needs one build per operating
    /// system: Windows publishes <c>win-x64</c> and <c>win-arm64</c>, macOS publishes <c>osx-arm64</c>, and every
    /// other operating system publishes <c>linux-x64</c> and <c>linux-arm64</c>.
    /// </remarks>
    /// <returns>The runtime identifiers for the host operating system.</returns>
    public static IReadOnlyList<string> ForHostOperatingSystem()
    {
        if (OperatingSystem.IsWindows())
        {
            return ["win-x64", "win-arm64"];
        }

        if (OperatingSystem.IsMacOS())
        {
            return ["osx-arm64"];
        }

        return ["linux-x64", "linux-arm64"];
    }

    /// <summary>
    /// Gets the portable runtime identifier of the host, built from the operating system and the processor
    /// architecture.
    /// </summary>
    /// <remarks>
    /// <see cref="RuntimeInformation.RuntimeIdentifier" /> is not used because a distro-built SDK reports a
    /// distro-specific identifier such as <c>ubuntu.24.04-x64</c>.
    /// </remarks>
    /// <value>The portable runtime identifier of the host, for example <c>linux-x64</c> or <c>osx-arm64</c>.</value>
    public static string Host => $"{HostOperatingSystem}-{RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant()}";

    private static string HostOperatingSystem
    {
        get
        {
            if (OperatingSystem.IsWindows())
            {
                return "win";
            }

            return OperatingSystem.IsMacOS() ? "osx" : "linux";
        }
    }

    /// <summary>
    /// Determines whether the specified runtime identifier targets Windows.
    /// </summary>
    /// <param name="runtime">The runtime identifier to check, for example <c>win-x64</c>.</param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="runtime" /> starts with <c>win-</c>; otherwise,
    /// <see langword="false" />.
    /// </returns>
    public static bool IsWindows(string runtime)
    {
        return runtime.StartsWith("win-", StringComparison.Ordinal);
    }
}
