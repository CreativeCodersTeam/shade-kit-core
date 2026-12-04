using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Runs the read-only <c>status</c> command on the current feature of the repository that contains a start directory.
/// </summary>
/// <remarks>
/// <para>
/// The service never writes to the file system and never reads the git user, so it works without one. It does not
/// parse <c>.shadekit/config.json</c>; it only requires that it exists. There is no option to name a feature: the
/// command always works on the current feature.
/// </para>
/// <para>
/// An IO failure gives the error <see cref="ShadeKitCodes.IoError" /> naming the path; a git executable that cannot be
/// started gives <see cref="ShadeKitCodes.GitNotFound" />.
/// </para>
/// </remarks>
/// <param name="git">The git client used to locate the repository and to read the current branch.</param>
/// <param name="fileSystem">The file system that holds the repository.</param>
public sealed class StatusService(IGitClient git, IFileSystem fileSystem) : IStatusService
{
    private readonly WorkflowContextLoader _loader = new WorkflowContextLoader(git, fileSystem);

    /// <inheritdoc />
    public Task<Envelope<StatusData>> GetStatusAsync(string startDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(startDirectory);

        return WorkflowFailures.MapAsync(() => RunAsync(startDirectory, cancellationToken));
    }

    private async Task<Envelope<StatusData>> RunAsync(string startDirectory, CancellationToken cancellationToken)
    {
        var load = await _loader.LoadAsync(startDirectory, () => null, cancellationToken).ConfigureAwait(false);

        if (load.Context is not { } context)
        {
            // WorkflowContextResult carries an error whenever it has no context.
            return Envelope<StatusData>.Failure(load.Error!, load.Warnings);
        }

        return Envelope<StatusData>.Success(ToData(context), context.Warnings);
    }

    private static StatusData ToData(WorkflowContext context)
    {
        var state = context.State;
        var steps = WorkflowDefinition.StepsOf(state.Profile)
            .Select(step => new StatusStep(step.Step, step.Phase, step.Skill, state.IsDone(step.Step)))
            .ToArray();

        return new StatusData(
            new FeatureSummary(state.Id, context.Feature.Title, state.Profile, state.Phase),
            context.ResolvedBy,
            state.PlanApproved,
            steps,
            NextSkills.For(state),
            context.Repository.Files.ListFiles(FeaturePaths.FeatureDirectory(state.Id)));
    }
}
