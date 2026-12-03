using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Represents the current feature of an initialised repository together with its valid workflow state.
/// </summary>
/// <param name="Repository">The initialised repository that contains the start directory.</param>
/// <param name="Feature">The current feature as it is stored in <c>feature.json</c>.</param>
/// <param name="State">The valid workflow state of <paramref name="Feature" />.</param>
/// <param name="ResolvedBy">
/// One of the enumeration values that specifies how <paramref name="Feature" /> was resolved.
/// </param>
/// <param name="Warnings">The warnings of the resolution of the current feature; empty if there are none.</param>
internal sealed record WorkflowContext(
    InitializedRepository Repository,
    StoredFeature Feature,
    FeatureState State,
    ResolvedBy ResolvedBy,
    IReadOnlyList<ShadeKitWarning> Warnings);

/// <summary>
/// Represents the result of loading the <see cref="WorkflowContext" /> of a workflow command.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Context" /> and <see cref="Error" /> is set.
/// </remarks>
/// <param name="Context">The loaded context, or <see langword="null" /> if a precondition failed.</param>
/// <param name="Error">The error of the failed precondition, or <see langword="null" /> if the context was loaded.</param>
/// <param name="Warnings">
/// The <see cref="ShadeKitCodes.PointerInvalid" /> or <see cref="ShadeKitCodes.StalePointer" /> warning of the
/// resolution of the current feature, also when <paramref name="Error" /> is set; empty if there is none or if the
/// command failed before the current feature was resolved.
/// </param>
internal sealed record WorkflowContextResult(
    WorkflowContext? Context,
    ShadeKitError? Error,
    IReadOnlyList<ShadeKitWarning> Warnings);

/// <summary>
/// Loads the common context of the workflow commands: the initialised repository, the current feature, and its valid
/// workflow state.
/// </summary>
/// <remarks>
/// The loader never writes to the file system and does not parse <c>.shadekit/config.json</c>; it only requires that it
/// exists. There is no option to name a feature: the commands always work on the current feature.
/// </remarks>
/// <param name="git">The git client used to locate the repository and to read the current branch.</param>
/// <param name="fileSystem">The file system that holds the repository.</param>
internal sealed class WorkflowContextLoader(IGitClient git, IFileSystem fileSystem)
{
    private readonly InitializedRepositoryLocator _locator = new InitializedRepositoryLocator(git, fileSystem);

    private readonly CurrentFeatureResolver _resolver = new CurrentFeatureResolver(git);

    /// <summary>
    /// Loads the context of a workflow command that runs in the specified start directory.
    /// </summary>
    /// <remarks>
    /// The steps run in this order, and the first one that fails ends the load: locate the initialised repository,
    /// check the arguments of the command with <paramref name="checkArguments" />, resolve the current feature from the
    /// branch and then from the pointer file, and read its workflow state.
    /// </remarks>
    /// <param name="startDirectory">The directory in which the command runs.</param>
    /// <param name="checkArguments">
    /// A function that checks the arguments of the command and returns the error of an invalid argument, or
    /// <see langword="null" /> if the arguments are valid. It runs only after the repository was located.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the context and the resolution
    /// warnings; otherwise, the error of the failed precondition, the error of <paramref name="checkArguments" />, a
    /// <see cref="ShadeKitCodes.NoCurrentFeature" /> error, or a <see cref="ShadeKitCodes.FeatureInvalid" /> error
    /// that names the first broken field, each with the resolution warnings, if any.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="startDirectory" /> or <paramref name="checkArguments" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="GitNotFoundException">
    /// The git executable cannot be found or started while the current branch is read.
    /// </exception>
    /// <exception cref="FileOperationException">A <c>feature.json</c> file or the pointer file cannot be read.</exception>
    public async Task<WorkflowContextResult> LoadAsync(string startDirectory, Func<ShadeKitError?> checkArguments,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(startDirectory);
        ArgumentNullException.ThrowIfNull(checkArguments);

        var location = await _locator.LocateAsync(startDirectory, cancellationToken).ConfigureAwait(false);

        if (location.Repository is not { } repository)
        {
            // InitializedRepositoryResult carries an error whenever it has no repository.
            return Failed(location.Error!, []);
        }

        if (checkArguments() is { } argumentError)
        {
            return Failed(argumentError, []);
        }

        var resolution = await _resolver.ResolveAsync(repository, new FeatureStore(repository.Files),
            cancellationToken).ConfigureAwait(false);

        if (resolution.Feature is not { } feature)
        {
            return Failed(new ShadeKitError(ShadeKitCodes.NoCurrentFeature,
                $"There is no current feature: the current branch and {FeaturePaths.PointerFile} name no valid " +
                "feature. Switch to the branch of a feature, or select a feature with 'shade-kit feature set <id>'."),
                resolution.Warnings);
        }

        var stateResult = FeatureStateReader.Read(feature);

        if (stateResult.State is not { } state)
        {
            // FeatureStateResult carries an error whenever it has no state.
            return Failed(stateResult.Error!, resolution.Warnings);
        }

        var context = new WorkflowContext(repository, feature, state, resolution.ResolvedBy, resolution.Warnings);

        return new WorkflowContextResult(context, null, resolution.Warnings);
    }

    private static WorkflowContextResult Failed(ShadeKitError error, IReadOnlyList<ShadeKitWarning> warnings)
    {
        return new WorkflowContextResult(null, error, warnings);
    }
}
