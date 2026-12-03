using System.Collections.Frozen;
using System.Collections.ObjectModel;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Defines the SHADE Kit workflow: the step IDs, phases, and profiles, the steps of each profile, the next phase, and
/// the artifact and skill of each step.
/// </summary>
/// <remarks>
/// This type is the only place in the code that holds the step IDs and skill names as string literals. All values are
/// compared ordinal and case-sensitive.
/// </remarks>
internal static class WorkflowDefinition
{
    /// <summary>
    /// The phase of a feature that was created and has not started yet.
    /// </summary>
    public const string PhaseNew = "new";

    /// <summary>
    /// The phase in which a feature is researched, refined or diagnosed, and specified.
    /// </summary>
    public const string PhaseSpec = "spec";

    /// <summary>
    /// The phase in which a feature is planned and implemented.
    /// </summary>
    public const string PhaseImplement = "implement";

    /// <summary>
    /// The phase of a finished feature.
    /// </summary>
    public const string PhaseDone = "done";

    /// <summary>
    /// The profile of a feature that adds or changes behavior.
    /// </summary>
    public const string ProfileFeature = "feature";

    /// <summary>
    /// The profile of a feature that fixes a bug.
    /// </summary>
    public const string ProfileBugfix = "bugfix";

    /// <summary>
    /// The ID of the step that researches the request.
    /// </summary>
    public const string StepResearch = "research";

    /// <summary>
    /// The ID of the step that refines the request.
    /// </summary>
    public const string StepRefine = "refine";

    /// <summary>
    /// The ID of the step that diagnoses a bug.
    /// </summary>
    public const string StepDiagnoseBug = "diagnose-bug";

    /// <summary>
    /// The ID of the step that writes the specification.
    /// </summary>
    public const string StepCreateSpec = "create-spec";

    /// <summary>
    /// The ID of the step that writes the development plan.
    /// </summary>
    public const string StepCreateDevPlan = "create-dev-plan";

    /// <summary>
    /// The ID of the step that implements the development plan.
    /// </summary>
    public const string StepImplementDevPlan = "implement-dev-plan";

    /// <summary>
    /// The skill that writes the development plan and holds the gate from phase <see cref="PhaseSpec" /> to phase
    /// <see cref="PhaseImplement" />.
    /// </summary>
    public const string PlanSkill = "shade-kit-plan";

    /// <summary>
    /// The skill that holds the gate from phase <see cref="PhaseImplement" /> to phase <see cref="PhaseDone" />.
    /// </summary>
    public const string DoneSkill = "shade-kit-done";

    private static readonly string[] PhaseOrder = [PhaseNew, PhaseSpec, PhaseImplement, PhaseDone];

    private static readonly StepDefinition[] StepTable =
    [
        new StepDefinition(StepResearch, PhaseSpec, "shade-kit-research", "research.md"),
        new StepDefinition(StepRefine, PhaseSpec, "shade-kit-refine", null),
        new StepDefinition(StepDiagnoseBug, PhaseSpec, "shade-kit-diagnose-bug", "diagnosis.md"),
        new StepDefinition(StepCreateSpec, PhaseSpec, "shade-kit-spec", "spec.md"),
        new StepDefinition(StepCreateDevPlan, PhaseImplement, PlanSkill, "plan.md"),
        new StepDefinition(StepImplementDevPlan, PhaseImplement, "shade-kit-implement", "verification.md")
    ];

    private static readonly FrozenDictionary<string, StepDefinition> StepsById =
        StepTable.ToFrozenDictionary(definition => definition.Step, StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, IReadOnlyList<WorkflowStep>> StepsByProfile =
        new Dictionary<string, IReadOnlyList<WorkflowStep>>(StringComparer.Ordinal)
        {
            [ProfileFeature] = ToWorkflowSteps(
                StepResearch, StepRefine, StepCreateSpec, StepCreateDevPlan, StepImplementDevPlan),
            [ProfileBugfix] = ToWorkflowSteps(StepDiagnoseBug, StepCreateSpec, StepCreateDevPlan, StepImplementDevPlan)
        }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// Gets the step IDs in the order of the specification terms.
    /// </summary>
    /// <value>
    /// <see cref="StepResearch" />, <see cref="StepRefine" />, <see cref="StepDiagnoseBug" />,
    /// <see cref="StepCreateSpec" />, <see cref="StepCreateDevPlan" />, and <see cref="StepImplementDevPlan" />.
    /// </value>
    public static IReadOnlyList<string> StepIds { get; } =
        Array.AsReadOnly(StepTable.Select(definition => definition.Step).ToArray());

    /// <summary>
    /// Gets the phases in workflow order.
    /// </summary>
    /// <value>
    /// <see cref="PhaseNew" />, <see cref="PhaseSpec" />, <see cref="PhaseImplement" />, and <see cref="PhaseDone" />.
    /// </value>
    public static IReadOnlyList<string> Phases { get; } = Array.AsReadOnly(PhaseOrder);

    /// <summary>
    /// Gets the profiles.
    /// </summary>
    /// <value><see cref="ProfileFeature" /> and <see cref="ProfileBugfix" />.</value>
    public static IReadOnlyList<string> Profiles { get; } = [ProfileFeature, ProfileBugfix];

    /// <summary>
    /// Determines whether the specified value is a step ID.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns><see langword="true" /> if <paramref name="value" /> is in <see cref="StepIds" />; otherwise,
    /// <see langword="false" />.</returns>
    public static bool IsStepId(string? value)
    {
        return value is not null && StepsById.ContainsKey(value);
    }

    /// <summary>
    /// Determines whether the specified value is a phase.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns><see langword="true" /> if <paramref name="value" /> is in <see cref="Phases" />; otherwise,
    /// <see langword="false" />.</returns>
    public static bool IsPhase(string? value)
    {
        return value is not null && PhaseOrder.Contains(value, StringComparer.Ordinal);
    }

    /// <summary>
    /// Determines whether the specified value is a profile.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns><see langword="true" /> if <paramref name="value" /> is in <see cref="Profiles" />; otherwise,
    /// <see langword="false" />.</returns>
    public static bool IsProfile(string? value)
    {
        return value is not null && StepsByProfile.ContainsKey(value);
    }

    /// <summary>
    /// Determines whether the specified value is a phase that a feature can enter.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="value" /> is <see cref="PhaseSpec" />, <see cref="PhaseImplement" />,
    /// or <see cref="PhaseDone" />; otherwise, <see langword="false" />.
    /// </returns>
    /// <remarks><see cref="PhaseNew" /> is the start phase of every feature and cannot be entered.</remarks>
    public static bool IsEnterablePhase(string? value)
    {
        return IsPhase(value) && !string.Equals(value, PhaseNew, StringComparison.Ordinal);
    }

    /// <summary>
    /// Gets the steps of the specified profile.
    /// </summary>
    /// <param name="profile">The profile whose steps are returned.</param>
    /// <returns>The steps of <paramref name="profile" />, each with its phase and skill, in the order of the
    /// profile.</returns>
    /// <remarks>Phases <see cref="PhaseNew" /> and <see cref="PhaseDone" /> have no steps.</remarks>
    /// <exception cref="ArgumentException"><paramref name="profile" /> is not a profile.</exception>
    public static IReadOnlyList<WorkflowStep> StepsOf(string profile)
    {
        return profile is not null && StepsByProfile.TryGetValue(profile, out var steps)
            ? steps
            : throw new ArgumentException($"'{profile}' is not a profile.", nameof(profile));
    }

    /// <summary>
    /// Gets the phase that follows the specified phase.
    /// </summary>
    /// <param name="phase">The phase whose successor is returned.</param>
    /// <returns>The phase after <paramref name="phase" />, or <see langword="null" /> if <paramref name="phase" /> is
    /// <see cref="PhaseDone" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="phase" /> is not a phase.</exception>
    public static string? NextPhase(string phase)
    {
        if (!IsPhase(phase))
        {
            throw new ArgumentException($"'{phase}' is not a phase.", nameof(phase));
        }

        var nextIndex = Array.IndexOf(PhaseOrder, phase) + 1;

        return nextIndex < PhaseOrder.Length ? PhaseOrder[nextIndex] : null;
    }

    /// <summary>
    /// Gets the file name of the artifact of the specified step.
    /// </summary>
    /// <param name="step">The step ID whose artifact is returned.</param>
    /// <returns>The file name of the artifact in the feature folder, or <see langword="null" /> if
    /// <paramref name="step" /> has no artifact of its own (<see cref="StepRefine" />).</returns>
    /// <exception cref="ArgumentException"><paramref name="step" /> is not a step ID.</exception>
    public static string? ArtifactOf(string step)
    {
        return DefinitionOf(step).Artifact;
    }

    /// <summary>
    /// Gets the skill that performs the specified step.
    /// </summary>
    /// <param name="step">The step ID whose skill is returned.</param>
    /// <returns>The name of the skill that performs <paramref name="step" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="step" /> is not a step ID.</exception>
    public static string SkillOf(string step)
    {
        return DefinitionOf(step).Skill;
    }

    private static StepDefinition DefinitionOf(string step)
    {
        return step is not null && StepsById.TryGetValue(step, out var definition)
            ? definition
            : throw new ArgumentException($"'{step}' is not a step ID.", nameof(step));
    }

    private static ReadOnlyCollection<WorkflowStep> ToWorkflowSteps(params string[] steps)
    {
        return Array.AsReadOnly(steps
            .Select(step => StepsById[step])
            .Select(definition => new WorkflowStep(definition.Step, definition.Phase, definition.Skill))
            .ToArray());
    }

    private sealed record StepDefinition(string Step, string Phase, string Skill, string? Artifact);
}

/// <summary>
/// Represents a step of a profile with the phase it belongs to and the skill that performs it.
/// </summary>
/// <param name="Step">The step ID.</param>
/// <param name="Phase">The phase in which the step is done.</param>
/// <param name="Skill">The name of the skill that performs the step.</param>
internal sealed record WorkflowStep(string Step, string Phase, string Skill);
