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
public sealed class WorkflowService(IGitClient git, IFileSystem fileSystem, TimeProvider timeProvider) : IWorkflowService
{
    private readonly WorkflowContextLoader _loader = new WorkflowContextLoader(git, fileSystem);

    /// <inheritdoc />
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

    /// <inheritdoc />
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

    /// <inheritdoc />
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
