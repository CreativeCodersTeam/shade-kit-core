namespace CreativeCoders.ShadeKit.Core.Skills.Transformation;

/// <summary>
/// Represents one step of the <see cref="SkillPipeline" />, which adapts the files of a skill to a target.
/// </summary>
/// <remarks>
/// A step can change, add, or leave out files. It returns only files, so it cannot change the name of the skill. It
/// must leave the frontmatter <c>name</c> and the start-check block of <c>SKILL.md</c> as they are, write text as UTF-8
/// without BOM and with LF, access no disk, and return the same files for the same input: the hash in the manifest is
/// taken from the result.
/// </remarks>
public interface ISkillTransformation
{
    /// <summary>
    /// Applies the step to the files of one skill.
    /// </summary>
    /// <param name="context">The skill, the target, and the CLI version the files are written for.</param>
    /// <param name="files">The files the previous step returned, or the shipped files for the first step.</param>
    /// <returns>The files after this step.</returns>
    IReadOnlyList<SkillFile> Apply(SkillTransformationContext context, IReadOnlyList<SkillFile> files);
}
