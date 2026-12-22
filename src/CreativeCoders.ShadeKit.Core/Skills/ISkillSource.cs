namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Provides the skills that SHADE Kit ships with.
/// </summary>
public interface ISkillSource
{
    /// <summary>
    /// Gets all shipped skills, including those that are still skeletons.
    /// </summary>
    /// <returns>
    /// The shipped skills in ordinal order of their names, each with its files in ordinal order of their relative
    /// paths.
    /// </returns>
    IReadOnlyList<ShippedSkill> GetSkills();
}
