namespace CreativeCoders.ShadeKit.Core.Skills.Transformation;

/// <summary>
/// Represents what a transformation step knows about the skill it transforms, apart from the files.
/// </summary>
/// <param name="SkillName">The name of the skill, for example <c>shade-kit-new</c>.</param>
/// <param name="Target">The target the files are written for.</param>
/// <param name="CliVersion">
/// The SemVer version of the CLI without build metadata, for example <c>1.2.0-beta.1</c>.
/// </param>
public sealed record SkillTransformationContext(string SkillName, SkillTarget Target, string CliVersion);
