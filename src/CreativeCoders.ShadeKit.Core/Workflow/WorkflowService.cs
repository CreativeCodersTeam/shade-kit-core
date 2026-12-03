using System.IO.Abstractions;
using System.Text.Json.Nodes;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Runs the writing workflow commands on the current feature of the repository that contains a start directory.
/// </summary>
/// <remarks>
/// <para>
/// Every command runs all of its checks before it writes: the repository checks, the argument check, the resolution
/// of the current feature, the check of its workflow state, and the rules of the command. A refused call writes
/// nothing. An allowed call writes the new state and its <c>history</c> entries to <c>feature.json</c> of the current
/// feature and changes no other file.
/// </para>
/// <para>
/// All entries of one call share the local time of <see cref="TimeProvider.GetLocalNow" />, cut to whole seconds, and
/// the git user of the repository. An incomplete git user is written as <c>"by": null</c> and adds the warning
/// <see cref="ShadeKitCodes.GitUserMissing" />. The warnings of an envelope are ordered: the resolution warnings of
/// the current feature, then <see cref="ShadeKitCodes.GitUserMissing" />, then the warnings of the rule.
/// </para>
/// <para>
/// An IO failure gives the error <see cref="ShadeKitCodes.IoError" /> naming the path; a git executable that cannot be
/// started gives <see cref="ShadeKitCodes.GitNotFound" />.
/// </para>
/// </remarks>
/// <param name="git">The git client used to locate the repository and to read the current branch and the git
/// user.</param>
/// <param name="fileSystem">The file system that holds the repository.</param>
/// <param name="timeProvider">The clock that gives the time of the <c>history</c> entries.</param>
public sealed class WorkflowService(IGitClient git, IFileSystem fileSystem, TimeProvider timeProvider)
{
    private readonly WorkflowContextLoader _loader = new WorkflowContextLoader(git, fileSystem);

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
    public Task<Envelope<WorkflowStateData>> EnterPhaseAsync(PhaseEnterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.StartDirectory);

        var phase = request.Phase;

        return WorkflowFailures.MapAsync(() => RunAsync(request.StartDirectory,
            () => CheckEnterablePhase(phase),
            context => WorkflowRules.EnterPhase(context.State, phase),
            cancellationToken));
    }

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
    public Task<Envelope<WorkflowStateData>> StepDoneAsync(StepDoneRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.StartDirectory);

        var step = request.Step;

        return WorkflowFailures.MapAsync(() => RunAsync(request.StartDirectory,
            () => CheckStepId(step),
            context => WorkflowRules.StepDone(context.State, step, artifact => IsArtifactPresent(context, artifact)),
            cancellationToken));
    }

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
    public Task<Envelope<WorkflowStateData>> ApprovePlanAsync(string startDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(startDirectory);

        return WorkflowFailures.MapAsync(() => RunAsync(startDirectory,
            () => null,
            context => WorkflowRules.ApprovePlan(context.State, artifact => IsArtifactPresent(context, artifact)),
            cancellationToken));
    }

    private static ShadeKitError? CheckEnterablePhase(string? phase)
    {
        return WorkflowDefinition.IsEnterablePhase(phase)
            ? null
            : InvalidArgument("phase", phase,
                WorkflowDefinition.Phases.Where(WorkflowDefinition.IsEnterablePhase).ToArray());
    }

    private static ShadeKitError? CheckStepId(string? step)
    {
        return WorkflowDefinition.IsStepId(step) ? null : InvalidArgument("step", step, WorkflowDefinition.StepIds);
    }

    private static ShadeKitError InvalidArgument(string argument, string? value, IReadOnlyList<string> validValues)
    {
        var allButLast = string.Join(", ", validValues.Take(validValues.Count - 1));

        return new ShadeKitError(ShadeKitCodes.UsageError,
            $"The {argument} '{value}' is not valid: use {allButLast}, or {validValues[^1]}.");
    }

    private static bool IsArtifactPresent(WorkflowContext context, string fileName)
    {
        return context.Repository.Files.GetFileLength(FeaturePaths.ArtifactFile(context.State.Id, fileName)) > 0;
    }

    private async Task<Envelope<WorkflowStateData>> RunAsync(string startDirectory,
        Func<ShadeKitError?> checkArguments, Func<WorkflowContext, WorkflowOutcome> applyRule,
        CancellationToken cancellationToken)
    {
        var load = await _loader.LoadAsync(startDirectory, checkArguments, cancellationToken).ConfigureAwait(false);

        if (load.Context is not { } context)
        {
            // WorkflowContextResult carries an error whenever it has no context.
            return Envelope<WorkflowStateData>.Failure(load.Error!, load.Warnings);
        }

        var outcome = applyRule(context);

        if (outcome.Change is not { } change)
        {
            // WorkflowOutcome carries an error whenever it has no change.
            return Envelope<WorkflowStateData>.Failure(outcome.Error!, context.Warnings);
        }

        return await WriteAsync(context, change, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Envelope<WorkflowStateData>> WriteAsync(WorkflowContext context, WorkflowChange change,
        CancellationToken cancellationToken)
    {
        var (by, userWarnings) = await ReadActorAsync(context.Repository, cancellationToken).ConfigureAwait(false);
        var at = timeProvider.GetLocalNow();
        var entries = change.Entries.Select(entry => entry.ToJson(at, by)).ToArray();

        // Apply adds the entry nodes themselves to the document, so the data gets copies that have no parent.
        var returnedEntries = entries.Select(entry => entry.DeepClone().AsObject()).ToArray();

        var feature = context.Feature;
        FeatureStateUpdate.Apply(feature.Content, change.NewState, entries);
        new FeatureStore(context.Repository.Files).Replace(feature.Id, feature.Content);

        var newState = change.NewState;
        var data = new WorkflowStateData(feature.Id, newState.Phase, newState.CompletedSteps, newState.PlanApproved,
            returnedEntries);

        return Envelope<WorkflowStateData>.Success(data, [.. context.Warnings, .. userWarnings, .. change.Warnings]);
    }

    private async Task<(FeatureActor? By, ShadeKitWarning[] Warnings)> ReadActorAsync(
        InitializedRepository repository, CancellationToken cancellationToken)
    {
        var user = await git.GetUserAsync(repository.Root, cancellationToken).ConfigureAwait(false);

        if (user is { Name: { } name, Email: { } email })
        {
            return (new FeatureActor(name, email), []);
        }

        return (null,
        [
            new ShadeKitWarning(ShadeKitCodes.GitUserMissing,
                "The git user of the repository is incomplete, so the history is written with \"by\": null: set " +
                "user.name and user.email with 'git config user.name <name>' and 'git config user.email <email>'.")
        ]);
    }
}
