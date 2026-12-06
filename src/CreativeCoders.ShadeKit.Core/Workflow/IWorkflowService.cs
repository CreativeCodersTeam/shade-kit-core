using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Runs the workflow commands <c>phase enter</c>, <c>step done</c>, and <c>plan approve</c>, which change the workflow
/// state of the current feature.
/// </summary>
public interface IWorkflowService
{
    /// <summary>
    /// Runs <c>phase enter</c> with the specified input.
    /// </summary>
    /// <remarks>
    /// The phase is checked after the repository checks and before the current feature is resolved, so a phase other
    /// than <see cref="WorkflowDefinition.PhaseSpec" />, <see cref="WorkflowDefinition.PhaseImplement" />, or
    /// <see cref="WorkflowDefinition.PhaseDone" /> gives a <see cref="ShadeKitCodes.UsageError" /> error also when there
    /// is no current feature. The rules of the phase change are those of
    /// <see cref="WorkflowRules.EnterPhase" />.
    /// </remarks>
    /// <param name="request">The input of <c>phase enter</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <c>phase enter</c>: on success the new state of the feature and the <c>history</c> entry of this call;
    /// otherwise, no data and the error of the failed precondition, a <see cref="ShadeKitCodes.UsageError" /> error
    /// for a phase that cannot be entered, a <see cref="ShadeKitCodes.NoCurrentFeature" /> or
    /// <see cref="ShadeKitCodes.FeatureInvalid" /> error, a <see cref="ShadeKitCodes.PhaseTransitionInvalid" /> or
    /// <see cref="ShadeKitCodes.StepRequired" /> error, an <see cref="ShadeKitCodes.IoError" /> error, or a
    /// <see cref="ShadeKitCodes.GitNotFound" /> error.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="PhaseEnterRequest.StartDirectory" /> is <see langword="null" />.
    /// </exception>
    Task<Envelope<WorkflowStateData>> EnterPhaseAsync(PhaseEnterRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <c>step done</c> with the specified input.
    /// </summary>
    /// <remarks>
    /// The step is checked after the repository checks and before the current feature is resolved, so a value that is
    /// not one of <see cref="WorkflowDefinition.StepIds" /> gives a <see cref="ShadeKitCodes.UsageError" /> error also
    /// when there is no current feature. The rules of the step are those of <see cref="WorkflowRules.StepDone" />; an
    /// artifact counts as present when it is a file in the feature folder that is larger than 0 bytes.
    /// </remarks>
    /// <param name="request">The input of <c>step done</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <c>step done</c>: on success the new state of the feature and the <c>history</c> entries of this call, with the
    /// warning <see cref="ShadeKitCodes.PlanApprovalReset" /> when the approval of the plan was reset; otherwise, no
    /// data and the error of the failed precondition, a <see cref="ShadeKitCodes.UsageError" /> error for a value that
    /// is not a step ID, a <see cref="ShadeKitCodes.NoCurrentFeature" /> or <see cref="ShadeKitCodes.FeatureInvalid" />
    /// error, a <see cref="ShadeKitCodes.StepNotAllowed" />, <see cref="ShadeKitCodes.PlanNotApproved" />, or
    /// <see cref="ShadeKitCodes.ArtifactMissing" /> error, an <see cref="ShadeKitCodes.IoError" /> error, or a
    /// <see cref="ShadeKitCodes.GitNotFound" /> error.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="StepDoneRequest.StartDirectory" /> is <see langword="null" />.
    /// </exception>
    Task<Envelope<WorkflowStateData>> StepDoneAsync(StepDoneRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <c>plan approve</c> on the current feature of the repository that contains the specified directory.
    /// </summary>
    /// <remarks>
    /// The rules of the approval are those of <see cref="WorkflowRules.ApprovePlan" />; the plan counts as present
    /// when <c>plan.md</c> is a file in the feature folder that is larger than 0 bytes.
    /// </remarks>
    /// <param name="startDirectory">The directory to start from, usually the current directory. The repository is
    /// located from it.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <c>plan approve</c>: on success the new state of the feature and the <c>history</c> entry of this call;
    /// otherwise, no data and the error of the failed precondition, a <see cref="ShadeKitCodes.NoCurrentFeature" /> or
    /// <see cref="ShadeKitCodes.FeatureInvalid" /> error, a <see cref="ShadeKitCodes.WrongPhase" />,
    /// <see cref="ShadeKitCodes.StepRequired" />, or <see cref="ShadeKitCodes.ArtifactMissing" /> error, an
    /// <see cref="ShadeKitCodes.IoError" /> error, or a <see cref="ShadeKitCodes.GitNotFound" /> error.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="startDirectory" /> is <see langword="null" />.</exception>
    Task<Envelope<WorkflowStateData>> ApprovePlanAsync(string startDirectory,
        CancellationToken cancellationToken = default);
}
