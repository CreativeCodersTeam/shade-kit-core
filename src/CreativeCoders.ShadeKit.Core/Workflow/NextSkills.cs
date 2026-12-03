namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Determines the skills that the human can call next for a feature state.
/// </summary>
/// <remarks>
/// The rule is pure: it reads only the <see cref="FeatureState" /> it gets and the steps from
/// <see cref="WorkflowDefinition" />. The rows of the rule are checked from top to bottom, and the first matching row
/// wins:
/// <list type="number">
/// <item><description>Phase <see cref="WorkflowDefinition.PhaseNew" />: the first step of phase
/// <see cref="WorkflowDefinition.PhaseSpec" />.</description></item>
/// <item><description>Phase <see cref="WorkflowDefinition.PhaseSpec" />, a step of the phase not done: the first such
/// step; the done steps of the phase as alternatives.</description></item>
/// <item><description>Phase <see cref="WorkflowDefinition.PhaseSpec" />, all steps of the phase done: the gate
/// <see cref="WorkflowDefinition.PlanSkill" />; the steps of the phase as alternatives.</description></item>
/// <item><description>Phase <see cref="WorkflowDefinition.PhaseImplement" />,
/// <see cref="WorkflowDefinition.StepCreateDevPlan" /> not done: that step.</description></item>
/// <item><description>Phase <see cref="WorkflowDefinition.PhaseImplement" />, plan not approved: the plan approval by
/// <see cref="WorkflowDefinition.PlanSkill" />.</description></item>
/// <item><description>Phase <see cref="WorkflowDefinition.PhaseImplement" />,
/// <see cref="WorkflowDefinition.StepImplementDevPlan" /> not done: that step;
/// <see cref="WorkflowDefinition.StepCreateDevPlan" /> as alternative.</description></item>
/// <item><description>Phase <see cref="WorkflowDefinition.PhaseImplement" />,
/// <see cref="WorkflowDefinition.StepImplementDevPlan" /> done: the gate <see cref="WorkflowDefinition.DoneSkill" />;
/// the steps of the phase as alternatives.</description></item>
/// <item><description>Phase <see cref="WorkflowDefinition.PhaseDone" />: no skill.</description></item>
/// </list>
/// The recommended entry comes first, then the alternatives in profile order. Every alternative has the kind
/// <see cref="NextSkillKinds.Step" />. A skill appears at most once.
/// </remarks>
internal static class NextSkills
{
    /// <summary>
    /// Gets the skills that the human can call next for the specified feature state.
    /// </summary>
    /// <param name="state">The current state of the feature.</param>
    /// <returns>
    /// The recommended skill followed by the alternatives in profile order, or an empty list if the feature is in phase
    /// <see cref="WorkflowDefinition.PhaseDone" />.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="state" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The phase or the profile of <paramref name="state" /> is not valid.</exception>
    public static IReadOnlyList<NextSkill> For(FeatureState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        return state.Phase switch
        {
            WorkflowDefinition.PhaseNew => [RecommendedStep(StepsOfPhase(state, WorkflowDefinition.PhaseSpec)[0])],
            WorkflowDefinition.PhaseSpec => ForSpec(state),
            WorkflowDefinition.PhaseImplement => ForImplement(state),
            WorkflowDefinition.PhaseDone => [],
            _ => throw new ArgumentException($"'{state.Phase}' is not a phase.", nameof(state))
        };
    }

    private static List<NextSkill> ForSpec(FeatureState state)
    {
        var specSteps = StepsOfPhase(state, WorkflowDefinition.PhaseSpec);
        var firstOpen = specSteps.FirstOrDefault(step => !state.IsDone(step));

        return firstOpen is not null
            ? [RecommendedStep(firstOpen), .. specSteps.Where(state.IsDone).Select(Alternative)]
            : [Gate(WorkflowDefinition.PlanSkill), .. specSteps.Select(Alternative)];
    }

    private static List<NextSkill> ForImplement(FeatureState state)
    {
        if (!state.IsDone(WorkflowDefinition.StepCreateDevPlan))
        {
            return [RecommendedStep(WorkflowDefinition.StepCreateDevPlan)];
        }

        if (!state.PlanApproved)
        {
            return [new NextSkill(WorkflowDefinition.PlanSkill, NextSkillKinds.PlanApproval, null, true)];
        }

        return state.IsDone(WorkflowDefinition.StepImplementDevPlan)
            ?
            [
                Gate(WorkflowDefinition.DoneSkill),
                .. StepsOfPhase(state, WorkflowDefinition.PhaseImplement).Select(Alternative)
            ]
            : [RecommendedStep(WorkflowDefinition.StepImplementDevPlan), Alternative(WorkflowDefinition.StepCreateDevPlan)];
    }

    private static List<string> StepsOfPhase(FeatureState state, string phase)
    {
        return WorkflowDefinition.StepsOf(state.Profile)
            .Where(step => string.Equals(step.Phase, phase, StringComparison.Ordinal))
            .Select(step => step.Step)
            .ToList();
    }

    private static NextSkill RecommendedStep(string step)
    {
        return new NextSkill(WorkflowDefinition.SkillOf(step), NextSkillKinds.Step, step, true);
    }

    private static NextSkill Alternative(string step)
    {
        return new NextSkill(WorkflowDefinition.SkillOf(step), NextSkillKinds.Step, step, false);
    }

    private static NextSkill Gate(string skill)
    {
        return new NextSkill(skill, NextSkillKinds.Gate, null, true);
    }
}
