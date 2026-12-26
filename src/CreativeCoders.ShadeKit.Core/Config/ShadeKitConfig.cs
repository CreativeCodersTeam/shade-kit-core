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
/// <param name="ReviewSkill">
/// The name of the review skill that the helper skill <c>shade-kit-review</c> gives its subagent, or
/// <see langword="null" /> if none is set. If none is set, the helper uses the agent's own review skill where a
/// subagent can use it, or else the severity rubric of the review template. A skill named for a single call of the
/// helper takes precedence over this value. The CLI writes <see langword="null" /> when it creates the file, checks
/// only the type of the value when it reads the file, and does not interpret the value.
/// </param>
/// <param name="SimplifySkill">
/// The name of the simplify skill that the helper skill <c>shade-kit-simplify</c> uses, or <see langword="null" /> if
/// none is set. If none is set, the helper uses the agent's own simplify skill where one exists, or else its own
/// simplification rules. A skill named for a single call of the helper takes precedence over this value. The CLI
/// writes <see langword="null" /> when it creates the file, checks only the type of the value when it reads the file,
/// and does not interpret the value.
/// </param>
public sealed record ShadeKitConfig(
    int SchemaVersion,
    string DefaultProfile,
    IReadOnlyDictionary<string, string> Trackers,
    string Report,
    decimal? CoverageThreshold,
    string InitializedWith,
    string? ReviewSkill,
    string? SimplifySkill)
{
    /// <summary>
    /// Creates the configuration that <c>init</c> writes into a newly created <c>config.json</c>.
    /// </summary>
    /// <param name="cliVersion">
    /// The SemVer version of the CLI without build metadata, for example <c>1.2.0</c>.
    /// </param>
    /// <returns>
    /// The default configuration, with <see cref="InitializedWith" /> set to <paramref name="cliVersion" /> and
    /// <see cref="ReviewSkill" /> and <see cref="SimplifySkill" /> set to <see langword="null" />.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="cliVersion" /> is <see langword="null" />.
    /// </exception>
    public static ShadeKitConfig CreateDefault(string cliVersion)
    {
        ArgumentNullException.ThrowIfNull(cliVersion);

        return new ShadeKitConfig(
            SchemaVersion: 1,
            DefaultProfile: "feature",
            Trackers: new Dictionary<string, string> { ["github.com"] = "gh" },
            Report: "ask",
            CoverageThreshold: null,
            InitializedWith: cliVersion,
            ReviewSkill: null,
            SimplifySkill: null);
    }
}
