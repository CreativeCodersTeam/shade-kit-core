namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Represents a skill that SHADE Kit ships with.
/// </summary>
/// <param name="Name">
/// The name of the skill, which is also the name of its folder, for example <c>shade-kit-new</c>.
/// </param>
/// <param name="Files">The files of the skill, as they are in the repository.</param>
public sealed record ShippedSkill(string Name, IReadOnlyList<SkillFile> Files);
