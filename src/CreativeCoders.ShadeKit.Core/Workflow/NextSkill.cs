namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Represents a skill that the human can call next for a feature.
/// </summary>
/// <param name="Skill">The name of the skill.</param>
/// <param name="Kind">
/// The reason to call the skill: <see cref="NextSkillKinds.Step" />, <see cref="NextSkillKinds.Gate" />, or
/// <see cref="NextSkillKinds.PlanApproval" />.
/// </param>
/// <param name="Step">
/// The ID of the step that the skill performs if <paramref name="Kind" /> is <see cref="NextSkillKinds.Step" />;
/// otherwise, <see langword="null" />.
/// </param>
/// <param name="Recommended">
/// <see langword="true" /> if the skill is the recommended next call; <see langword="false" /> if it is an alternative.
/// </param>
public sealed record NextSkill(string Skill, string Kind, string? Step, bool Recommended);

/// <summary>
/// Provides the values of <see cref="NextSkill.Kind" />.
/// </summary>
public static class NextSkillKinds
{
    /// <summary>
    /// The skill performs a step of the workflow.
    /// </summary>
    public const string Step = "step";

    /// <summary>
    /// The skill holds the gate to the next phase.
    /// </summary>
    public const string Gate = "gate";

    /// <summary>
    /// The skill asks the human to approve the development plan.
    /// </summary>
    public const string PlanApproval = "plan-approval";
}
