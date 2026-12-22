namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Represents the input of <c>install</c>.
/// </summary>
/// <param name="Agents">
/// The value of <c>--agent</c> exactly as given on the command line, or <see langword="null" /> if the option is not
/// given.
/// </param>
/// <param name="Force">
/// <see langword="true" /> to overwrite skills that were changed by hand or not installed by the CLI
/// (<c>--force</c>); <see langword="false" /> to stop at them.
/// </param>
/// <param name="CliVersion">
/// The SemVer version of the CLI without build metadata, for example <c>1.2.0-beta.1</c>.
/// </param>
public sealed record SkillInstallRequest(string? Agents, bool Force, string CliVersion);
