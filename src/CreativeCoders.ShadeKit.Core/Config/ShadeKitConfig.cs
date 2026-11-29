namespace CreativeCoders.ShadeKit.Core.Config;

/// <summary>
/// Represents the content of <c>.shadekit/config.json</c>.
/// </summary>
/// <remarks>
/// The order of the parameters is the order of the fields in the file.
/// </remarks>
/// <param name="SchemaVersion">The version of the configuration schema.</param>
/// <param name="DefaultProfile">The name of the profile that new features use by default.</param>
/// <param name="Trackers">The issue tracker CLI to use per host name, for example <c>gh</c> for <c>github.com</c>.</param>
/// <param name="Report">The report setting, for example <c>ask</c>.</param>
/// <param name="CoverageThreshold">The required test coverage, or <see langword="null" /> if none is required.</param>
/// <param name="InitializedWith">The SemVer version, without build metadata, of the CLI that created the file.</param>
public sealed record ShadeKitConfig(
    int SchemaVersion,
    string DefaultProfile,
    IReadOnlyDictionary<string, string> Trackers,
    string Report,
    decimal? CoverageThreshold,
    string InitializedWith)
{
    private const char BuildMetadataSeparator = '+';

    /// <summary>
    /// Creates the configuration that <c>init</c> writes into a newly created <c>config.json</c>.
    /// </summary>
    /// <param name="cliInformationalVersion">
    /// The informational version of the CLI assembly, for example <c>1.2.0+abc123</c>.
    /// </param>
    /// <returns>
    /// The default configuration, with <see cref="InitializedWith" /> set to
    /// <paramref name="cliInformationalVersion" /> without the build metadata (everything from the first <c>+</c>).
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="cliInformationalVersion" /> is <see langword="null" />.
    /// </exception>
    public static ShadeKitConfig CreateDefault(string cliInformationalVersion)
    {
        ArgumentNullException.ThrowIfNull(cliInformationalVersion);

        return new ShadeKitConfig(
            SchemaVersion: 1,
            DefaultProfile: "feature",
            Trackers: new Dictionary<string, string> { ["github.com"] = "gh" },
            Report: "ask",
            CoverageThreshold: null,
            InitializedWith: StripBuildMetadata(cliInformationalVersion));
    }

    private static string StripBuildMetadata(string version)
    {
        var separatorIndex = version.IndexOf(BuildMetadataSeparator);

        return separatorIndex < 0 ? version : version[..separatorIndex];
    }
}
