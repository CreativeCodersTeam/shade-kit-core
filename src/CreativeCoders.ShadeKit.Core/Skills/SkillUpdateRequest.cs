namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Represents the input of <c>update</c>.
/// </summary>
/// <param name="Force">
/// <see langword="true" /> to overwrite skills that were changed by hand or not installed by the CLI
/// (<c>--force</c>); <see langword="false" /> to stop at them.
/// </param>
/// <param name="CliVersion">
/// The SemVer version of the CLI without build metadata, for example <c>1.2.0-beta.1</c>.
/// </param>
public sealed record SkillUpdateRequest(bool Force, string CliVersion);
