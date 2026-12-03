using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Decides whether a workflow command is allowed for a feature state and what it changes.
/// </summary>
/// <remarks>
/// The rules are pure: they read only the <see cref="FeatureState" /> and the arguments they get, do no I/O of their
/// own, and never change the state they get. Facts from the file system, such as whether an artifact is present,
/// come from the caller. A refused call is a domain error in <see cref="WorkflowOutcome.Error" />, not an exception.
/// </remarks>
internal static class WorkflowRules
{
    /// <summary>
    /// Applies the rules of <c>phase enter</c> to the specified feature state.
    /// </summary>
    /// <remarks>
    /// The target phase must be the next phase of the current one; otherwise the call fails with
    /// <see cref="ShadeKitCodes.PhaseTransitionInvalid" />. Then <see cref="WorkflowDefinition.PhaseImplement" />
    /// needs the step <see cref="WorkflowDefinition.StepCreateSpec" /> and <see cref="WorkflowDefinition.PhaseDone" />
    /// needs the step <see cref="WorkflowDefinition.StepImplementDevPlan" />; otherwise the call fails with
    /// <see cref="ShadeKitCodes.StepRequired" />. On success only the phase changes, and the change has one
    /// <see cref="HistoryEntry.ActionEnter" /> entry for <see cref="WorkflowDefinition.PhaseSpec" /> or one
    /// <see cref="HistoryEntry.ActionApprove" /> entry for the other phases, and no warning.
    /// </remarks>
    /// <param name="state">The current state of the feature.</param>
    /// <param name="phase">The phase to enter.</param>
    /// <returns>The change to write, or the error that refuses the call.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="state" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="phase" /> is not a phase that a feature can enter (see
    /// <see cref="WorkflowDefinition.IsEnterablePhase" />).</exception>
    public static WorkflowOutcome EnterPhase(FeatureState state, string phase)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (!WorkflowDefinition.IsEnterablePhase(phase))
        {
            throw new ArgumentException($"'{phase}' is not a phase that a feature can enter.", nameof(phase));
        }

        var nextPhase = WorkflowDefinition.NextPhase(state.Phase);

        if (!string.Equals(phase, nextPhase, StringComparison.Ordinal))
        {
            return Failed(ShadeKitCodes.PhaseTransitionInvalid, nextPhase is null
                ? $"The feature '{state.Id}' is in phase '{state.Phase}'; no further phase can be entered."
                : $"The feature '{state.Id}' is in phase '{state.Phase}'; only phase '{nextPhase}' can be entered next.");
        }

        var requiredStep = RequiredStepToEnter(phase);

        if (requiredStep is not null && !state.IsDone(requiredStep))
        {
            return Failed(StepRequired($"Phase '{phase}'", requiredStep, state));
        }

        var action = phase == WorkflowDefinition.PhaseSpec ? HistoryEntry.ActionEnter : HistoryEntry.ActionApprove;

        return Succeeded(state with { Phase = phase },
            new HistoryEntry(action, From: state.Phase, To: phase));
    }

    /// <summary>
    /// Applies the rules of <c>step done</c> to the specified feature state.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The checks run in this order, and the first failing one refuses the call: the step must be a step of the
    /// current phase in the profile of the feature (<see cref="ShadeKitCodes.StepNotAllowed" />);
    /// <see cref="WorkflowDefinition.StepImplementDevPlan" /> needs an approved plan
    /// (<see cref="ShadeKitCodes.PlanNotApproved" />); and the artifact of the step, if it has one, must be present
    /// (<see cref="ShadeKitCodes.ArtifactMissing" />, naming the path from <see cref="FeaturePaths.ArtifactFile" />).
    /// </para>
    /// <para>
    /// On success the step is added to the completed steps if it is not in there yet, so a repeated step keeps the
    /// position of its first completion, and the change has one <see cref="HistoryEntry.ActionStep" /> entry.
    /// <see cref="WorkflowDefinition.StepCreateDevPlan" /> on a feature whose plan is approved or whose
    /// <see cref="WorkflowDefinition.StepImplementDevPlan" /> is completed also resets the approval, removes
    /// <see cref="WorkflowDefinition.StepImplementDevPlan" /> from the completed steps, adds a
    /// <see cref="HistoryEntry.ActionResetPlanApproval" /> entry after the step entry, and adds the warning
    /// <see cref="ShadeKitCodes.PlanApprovalReset" />.
    /// </para>
    /// </remarks>
    /// <param name="state">The current state of the feature.</param>
    /// <param name="step">The ID of the completed step.</param>
    /// <param name="isArtifactPresent">A function that gets the file name of an artifact in the feature folder, for
    /// example <c>research.md</c>, and returns whether the artifact is present. It is called only for a step that has
    /// an artifact and only when the earlier checks passed.</param>
    /// <returns>The change to write, or the error that refuses the call.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="state" /> or <paramref name="isArtifactPresent" /> is
    /// <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="step" /> is not a step ID (see
    /// <see cref="WorkflowDefinition.IsStepId" />).</exception>
    public static WorkflowOutcome StepDone(FeatureState state, string step, Func<string, bool> isArtifactPresent)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(isArtifactPresent);

        if (!WorkflowDefinition.IsStepId(step))
        {
            throw new ArgumentException($"'{step}' is not a step ID.", nameof(step));
        }

        var error = CheckStepDone(state, step, isArtifactPresent);

        if (error is not null)
        {
            return Failed(error);
        }

        var completedSteps = state.IsDone(step) ? state.CompletedSteps : [.. state.CompletedSteps, step];
        var recorded = state with { CompletedSteps = completedSteps };
        var stepEntry = new HistoryEntry(HistoryEntry.ActionStep, Step: step);

        return ResetsPlanApproval(state, step)
            ? ResetPlanApproval(state, recorded, stepEntry)
            : Succeeded(recorded, stepEntry);
    }

    private static ShadeKitError? CheckStepDone(FeatureState state, string step, Func<string, bool> isArtifactPresent)
    {
        if (!IsStepOfCurrentPhase(state, step))
        {
            return new ShadeKitError(ShadeKitCodes.StepNotAllowed,
                $"The feature '{state.Id}' is in phase '{state.Phase}' with profile '{state.Profile}'; the step " +
                $"'{step}' is not a step of this phase.");
        }

        if (IsImplementDevPlan(step) && !state.PlanApproved)
        {
            return new ShadeKitError(ShadeKitCodes.PlanNotApproved,
                $"The step '{step}' needs an approved development plan; the plan of the feature '{state.Id}' is not " +
                "approved.");
        }

        return CheckArtifactOf(step, $"The step '{step}'", state, isArtifactPresent);
    }

    /// <summary>
    /// Applies the rules of <c>plan approve</c> to the specified feature state.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The checks run in this order, and the first failing one refuses the call: the feature must be in phase
    /// <see cref="WorkflowDefinition.PhaseImplement" /> (<see cref="ShadeKitCodes.WrongPhase" />); the step
    /// <see cref="WorkflowDefinition.StepCreateDevPlan" /> must be completed (<see cref="ShadeKitCodes.StepRequired" />);
    /// and the artifact of <see cref="WorkflowDefinition.StepCreateDevPlan" />, <c>plan.md</c>, must be present
    /// (<see cref="ShadeKitCodes.ArtifactMissing" />, naming the path from <see cref="FeaturePaths.ArtifactFile" />).
    /// </para>
    /// <para>
    /// On success the plan is approved, and the change has one <see cref="HistoryEntry.ActionApprovePlan" /> entry and
    /// no warning; the phase and the completed steps stay as they are. A plan that is approved already can be approved
    /// again, which appends another entry.
    /// </para>
    /// </remarks>
    /// <param name="state">The current state of the feature.</param>
    /// <param name="isArtifactPresent">A function that gets the file name of an artifact in the feature folder,
    /// <c>plan.md</c>, and returns whether the artifact is present. It is called only when the earlier checks
    /// passed.</param>
    /// <returns>The change to write, or the error that refuses the call.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="state" /> or <paramref name="isArtifactPresent" /> is
    /// <see langword="null" />.</exception>
    public static WorkflowOutcome ApprovePlan(FeatureState state, Func<string, bool> isArtifactPresent)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(isArtifactPresent);

        var error = CheckApprovePlan(state, isArtifactPresent);

        return error is not null
            ? Failed(error)
            : Succeeded(state with { PlanApproved = true }, new HistoryEntry(HistoryEntry.ActionApprovePlan));
    }

    private static ShadeKitError? CheckApprovePlan(FeatureState state, Func<string, bool> isArtifactPresent)
    {
        const string subject = "Approving the development plan";

        if (!string.Equals(state.Phase, WorkflowDefinition.PhaseImplement, StringComparison.Ordinal))
        {
            return new ShadeKitError(ShadeKitCodes.WrongPhase,
                $"{subject} needs phase '{WorkflowDefinition.PhaseImplement}'; the feature '{state.Id}' is in phase " +
                $"'{state.Phase}'.");
        }

        if (!state.IsDone(WorkflowDefinition.StepCreateDevPlan))
        {
            return StepRequired(subject, WorkflowDefinition.StepCreateDevPlan, state);
        }

        return CheckArtifactOf(WorkflowDefinition.StepCreateDevPlan, subject, state, isArtifactPresent);
    }

    private static ShadeKitError StepRequired(string subject, string step, FeatureState state)
    {
        return new ShadeKitError(ShadeKitCodes.StepRequired,
            $"{subject} needs the step '{step}', which is not completed for the feature '{state.Id}'.");
    }

    private static ShadeKitError? CheckArtifactOf(string step, string subject, FeatureState state,
        Func<string, bool> isArtifactPresent)
    {
        var artifact = WorkflowDefinition.ArtifactOf(step);

        if (artifact is null || isArtifactPresent(artifact))
        {
            return null;
        }

        return new ShadeKitError(ShadeKitCodes.ArtifactMissing,
            $"{subject} needs the artifact '{FeaturePaths.ArtifactFile(state.Id, artifact)}', which is missing or " +
            "empty.");
    }

    private static bool IsStepOfCurrentPhase(FeatureState state, string step)
    {
        return WorkflowDefinition.StepsOf(state.Profile).Any(workflowStep =>
            string.Equals(workflowStep.Step, step, StringComparison.Ordinal) &&
            string.Equals(workflowStep.Phase, state.Phase, StringComparison.Ordinal));
    }

    private static bool IsImplementDevPlan(string step)
    {
        return string.Equals(step, WorkflowDefinition.StepImplementDevPlan, StringComparison.Ordinal);
    }

    private static bool ResetsPlanApproval(FeatureState state, string step)
    {
        return string.Equals(step, WorkflowDefinition.StepCreateDevPlan, StringComparison.Ordinal) &&
               (state.PlanApproved || state.IsDone(WorkflowDefinition.StepImplementDevPlan));
    }

    private static WorkflowOutcome ResetPlanApproval(FeatureState state, FeatureState recorded, HistoryEntry stepEntry)
    {
        string[] removedSteps = state.IsDone(WorkflowDefinition.StepImplementDevPlan)
            ? [WorkflowDefinition.StepImplementDevPlan]
            : [];

        var newState = recorded with
        {
            CompletedSteps = recorded.CompletedSteps.Where(completedStep => !IsImplementDevPlan(completedStep))
                .ToArray(),
            PlanApproved = false
        };

        var warning = new ShadeKitWarning(ShadeKitCodes.PlanApprovalReset,
            PlanApprovalResetMessage(state, removedSteps.Length > 0));

        return Succeeded(newState, [warning],
            stepEntry, new HistoryEntry(HistoryEntry.ActionResetPlanApproval, RemovedSteps: removedSteps));
    }

    private static string PlanApprovalResetMessage(FeatureState state, bool removedImplementDevPlan)
    {
        var prefix = $"Recording the step '{WorkflowDefinition.StepCreateDevPlan}'";
        var removed = $"the step '{WorkflowDefinition.StepImplementDevPlan}'";

        return (state.PlanApproved, removedImplementDevPlan) switch
        {
            (true, true) =>
                $"{prefix} reset the plan approval of the feature '{state.Id}' and removed {removed} from its " +
                "completed steps.",
            (true, false) => $"{prefix} reset the plan approval of the feature '{state.Id}'.",
            _ => $"{prefix} removed {removed} from the completed steps of the feature '{state.Id}'."
        };
    }

    private static string? RequiredStepToEnter(string phase)
    {
        return phase switch
        {
            WorkflowDefinition.PhaseImplement => WorkflowDefinition.StepCreateSpec,
            WorkflowDefinition.PhaseDone => WorkflowDefinition.StepImplementDevPlan,
            _ => null
        };
    }

    private static WorkflowOutcome Succeeded(FeatureState newState, params HistoryEntry[] entries)
    {
        return Succeeded(newState, [], entries);
    }

    private static WorkflowOutcome Succeeded(FeatureState newState, IReadOnlyList<ShadeKitWarning> warnings,
        params HistoryEntry[] entries)
    {
        return new WorkflowOutcome(new WorkflowChange(newState, entries, warnings), null);
    }

    private static WorkflowOutcome Failed(string code, string message)
    {
        return Failed(new ShadeKitError(code, message));
    }

    private static WorkflowOutcome Failed(ShadeKitError error)
    {
        return new WorkflowOutcome(null, error);
    }
}

/// <summary>
/// Represents the result of applying a workflow rule: either the change to write or the error that refuses the call.
/// </summary>
/// <remarks>Exactly one of <see cref="Change" /> and <see cref="Error" /> is set.</remarks>
/// <param name="Change">The change to write, or <see langword="null" /> if the call is refused.</param>
/// <param name="Error">The domain error that refuses the call, or <see langword="null" /> if the call is
/// allowed.</param>
internal sealed record WorkflowOutcome(WorkflowChange? Change, ShadeKitError? Error);

/// <summary>
/// Represents the change that an allowed workflow call makes to a feature.
/// </summary>
/// <param name="NewState">The state of the feature after the call.</param>
/// <param name="Entries">The entries to append to <c>history</c>, in order; they share one time and one git
/// user.</param>
/// <param name="Warnings">The warnings of the rule, for example <see cref="ShadeKitCodes.PlanApprovalReset" />.</param>
internal sealed record WorkflowChange(
    FeatureState NewState,
    IReadOnlyList<HistoryEntry> Entries,
    IReadOnlyList<ShadeKitWarning> Warnings);
