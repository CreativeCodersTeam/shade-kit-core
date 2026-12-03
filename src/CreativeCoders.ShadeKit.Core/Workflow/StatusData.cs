using CreativeCoders.ShadeKit.Core.Features;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Represents a step of the profile of a feature together with its completion, as <c>status</c> shows it.
/// </summary>
/// <param name="Step">The ID of the step.</param>
/// <param name="Phase">The phase that the step belongs to.</param>
/// <param name="Skill">The name of the skill that performs the step.</param>
/// <param name="Done">
/// <see langword="true" /> if the step is in <c>completedSteps</c> of the feature; otherwise, <see langword="false" />.
/// </param>
public sealed record StatusStep(string Step, string Phase, string Skill, bool Done);

/// <summary>
/// Represents the <c>data</c> payload of the <c>status</c> envelope.
/// </summary>
/// <param name="Feature">The identifying fields of the current feature.</param>
/// <param name="ResolvedBy">One of the enumeration values that specifies how the current feature was resolved.</param>
/// <param name="PlanApproved">
/// <see langword="true" /> if the development plan of the feature is approved; otherwise, <see langword="false" />.
/// </param>
/// <param name="Steps">Every step of the profile of the feature, in profile order.</param>
/// <param name="Next">
/// The skills that the human can call next: the recommended skill first, then the alternatives in profile order; empty
/// if the feature is in phase <c>done</c>.
/// </param>
/// <param name="Files">
/// Every file in the feature folder, recursive, as repository-relative paths with <c>/</c> separators, sorted ordinal.
/// </param>
public sealed record StatusData(
    FeatureSummary Feature,
    ResolvedBy ResolvedBy,
    bool PlanApproved,
    IReadOnlyList<StatusStep> Steps,
    IReadOnlyList<NextSkill> Next,
    IReadOnlyList<string> Files);
