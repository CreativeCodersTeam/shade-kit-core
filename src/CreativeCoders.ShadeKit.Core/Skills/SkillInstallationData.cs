namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Represents the <c>data</c> payload of the <c>install</c>, <c>update</c>, and <c>uninstall</c> envelopes.
/// </summary>
/// <remarks>
/// The order of the parameters is the order of the fields in the JSON output: <c>version</c>, then <c>directories</c>.
/// </remarks>
/// <param name="Version">The SemVer version of the CLI, without build metadata, for example <c>1.2.0</c>.</param>
/// <param name="Directories">
/// The skills folders the run worked on, as they are after the run, in ordinal order of their paths; empty if nothing
/// is installed.
/// </param>
public sealed record SkillInstallationData(string Version, IReadOnlyList<SkillDirectoryReport> Directories);
