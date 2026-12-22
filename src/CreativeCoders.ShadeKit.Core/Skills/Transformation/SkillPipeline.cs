namespace CreativeCoders.ShadeKit.Core.Skills.Transformation;

/// <summary>
/// Turns a shipped skill into the files that are written for a target.
/// </summary>
/// <remarks>
/// The pipeline runs its steps in their order and accesses no disk. Users cannot configure the steps, so the same CLI
/// version always produces the same files.
/// </remarks>
/// <param name="steps">The steps, in the order in which they run.</param>
public sealed class SkillPipeline(IReadOnlyList<ISkillTransformation> steps)
{
    /// <summary>
    /// Gets the pipeline that <c>shade-kit</c> ships with.
    /// </summary>
    /// <value>A pipeline without steps, which returns the files of every skill unchanged.</value>
    public static SkillPipeline Shipped { get; } = new SkillPipeline([]);

    /// <summary>
    /// Runs all steps for one skill and one target.
    /// </summary>
    /// <param name="skill">The shipped skill.</param>
    /// <param name="target">One of the enumeration values that specifies the target the files are written for.</param>
    /// <param name="cliVersion">
    /// The SemVer version of the CLI without build metadata, for example <c>1.2.0-beta.1</c>.
    /// </param>
    /// <returns>The files to write to the skill folder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="skill" /> or <paramref name="cliVersion" /> is <see langword="null" />.
    /// </exception>
    public IReadOnlyList<SkillFile> Run(ShippedSkill skill, SkillTarget target, string cliVersion)
    {
        ArgumentNullException.ThrowIfNull(skill);
        ArgumentNullException.ThrowIfNull(cliVersion);

        var context = new SkillTransformationContext(skill.Name, target, cliVersion);

        return steps.Aggregate(skill.Files, (files, step) => step.Apply(context, files));
    }
}
