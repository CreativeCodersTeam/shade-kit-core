namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Represents one file of a skill, in memory.
/// </summary>
/// <param name="RelativePath">
/// The path of the file relative to the skill folder, with <c>/</c> as separator, for example <c>SKILL.md</c>.
/// </param>
/// <param name="Content">The exact bytes of the file.</param>
public sealed record SkillFile(string RelativePath, ReadOnlyMemory<byte> Content);
