using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Reports and sets the current feature of the repository that contains a start directory.
/// </summary>
/// <remarks>
/// <see cref="GetCurrentAsync" /> never writes to the file system; <see cref="SetAsync" /> writes only the pointer file.
/// Neither parses <c>.shadekit/config.json</c>; they only require that it exists. An <see cref="IOException" /> or
/// <see cref="UnauthorizedAccessException" /> while reading a <c>feature.json</c> file or while reading or writing the
/// pointer file gives the error <see cref="ShadeKitCodes.IoError" />; a git executable that cannot be started while the
/// current branch is read gives <see cref="ShadeKitCodes.GitNotFound" />, as it does while the repository is located.
/// </remarks>
/// <param name="git">The git client used to locate the repository and to read the current branch.</param>
/// <param name="fileSystem">The file system that holds the repository.</param>
public sealed class FeatureCurrentService(IGitClient git, IFileSystem fileSystem)
{
    private readonly InitializedRepositoryLocator _locator = new InitializedRepositoryLocator(git, fileSystem);

    private readonly CurrentFeatureResolver _resolver = new CurrentFeatureResolver(git);

    /// <summary>
    /// Runs <c>feature current</c> for the repository that contains the specified start directory.
    /// </summary>
    /// <param name="startDirectory">The directory to start from, usually the current directory.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <c>feature current</c>: on success the current feature, or <see langword="null" /> with
    /// <see cref="ResolvedBy.None" /> if there is none, and the warning of the pointer file, if any; otherwise, no data
    /// and the error of the failed precondition, an <see cref="ShadeKitCodes.IoError" /> error, or a
    /// <see cref="ShadeKitCodes.GitNotFound" /> error.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="startDirectory" /> is <see langword="null" />.</exception>
    public async Task<Envelope<FeatureCurrentData>> GetCurrentAsync(string startDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(startDirectory);

        var location = await _locator.LocateAsync(startDirectory, cancellationToken).ConfigureAwait(false);

        if (location.Repository is not { } repository)
        {
            // InitializedRepositoryResult carries an error whenever it has no repository.
            return Envelope<FeatureCurrentData>.Failure(location.Error!, []);
        }

        return await RunAsync(repository, () => ReportCurrentAsync(repository, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Runs <c>feature set</c>: makes the specified feature the current feature by writing the pointer file.
    /// </summary>
    /// <remarks>
    /// The feature ID is checked against the ID pattern before it is used as a folder name. An ID that does not match,
    /// or a feature that does not exist or is not valid, fails the run before anything is written. When the current
    /// branch names another valid feature, that feature stays the current feature, and the pointer file is written
    /// all the same.
    /// </remarks>
    /// <param name="request">The input of <c>feature set</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <c>feature set</c>: on success the feature ID and the path of the pointer file, with the warning
    /// <see cref="ShadeKitCodes.BranchOverridesPointer" /> if the current branch names another feature; otherwise, no
    /// data and the error of the failed precondition, a <see cref="ShadeKitCodes.UsageError" /> error for an ID that
    /// does not match the ID pattern, a <see cref="ShadeKitCodes.FeatureNotFound" /> error, an
    /// <see cref="ShadeKitCodes.IoError" /> error, or a <see cref="ShadeKitCodes.GitNotFound" /> error.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="FeatureSetRequest.StartDirectory" /> is <see langword="null" />.
    /// </exception>
    public async Task<Envelope<FeatureSetData>> SetAsync(FeatureSetRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.StartDirectory);

        var location = await _locator.LocateAsync(request.StartDirectory, cancellationToken).ConfigureAwait(false);

        if (location.Repository is not { } repository)
        {
            // InitializedRepositoryResult carries an error whenever it has no repository.
            return Envelope<FeatureSetData>.Failure(location.Error!, []);
        }

        var id = request.Id;

        if (!FeatureIds.IsValid(id))
        {
            return Envelope<FeatureSetData>.Failure(new ShadeKitError(ShadeKitCodes.UsageError,
                $"The feature ID '{id}' is not valid: use lower-case letters a-z and digits 0-9 in words separated " +
                "by single hyphens."), []);
        }

        return await RunAsync(repository, () => SetPointerAsync(repository, id, cancellationToken))
            .ConfigureAwait(false);
    }

    private async Task<Envelope<FeatureCurrentData>> ReportCurrentAsync(InitializedRepository repository,
        CancellationToken cancellationToken)
    {
        var resolution = await _resolver.ResolveAsync(repository, new FeatureStore(repository.Files),
            cancellationToken).ConfigureAwait(false);
        var data = new FeatureCurrentData(ToSummary(resolution.Feature), resolution.ResolvedBy);

        return Envelope<FeatureCurrentData>.Success(data, resolution.Warnings);
    }

    private async Task<Envelope<FeatureSetData>> SetPointerAsync(InitializedRepository repository, string id,
        CancellationToken cancellationToken)
    {
        var store = new FeatureStore(repository.Files);
        var lookup = store.Find(id);

        if (lookup.Status != FeatureLookupStatus.Found)
        {
            return Envelope<FeatureSetData>.Failure(FeatureNotFound(id, lookup.Status), []);
        }

        CurrentFeaturePointer.Write(repository.Files, id);

        // The pointer was just written for a valid feature, so the resolution has no pointer warnings to report.
        var resolution = await _resolver.ResolveAsync(repository, store, cancellationToken).ConfigureAwait(false);
        var data = new FeatureSetData(id, FeaturePaths.PointerFile);

        return Envelope<FeatureSetData>.Success(data,
            BranchOverridesPointer(resolution.BranchFeatureId, id) is { } warning ? [warning] : []);
    }

    private static async Task<Envelope<TData>> RunAsync<TData>(InitializedRepository repository,
        Func<Task<Envelope<TData>>> command)
        where TData : class
    {
        try
        {
            return await command().ConfigureAwait(false);
        }
        catch (FileOperationException exception)
        {
            return Envelope<TData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, exception.Message), []);
        }
        catch (GitNotFoundException)
        {
            return Envelope<TData>.Failure(new ShadeKitError(ShadeKitCodes.GitNotFound,
                $"The git executable cannot be found or started, so the current branch of '{repository.Root}' " +
                "cannot be read."), []);
        }
    }

    private static ShadeKitError FeatureNotFound(string id, FeatureLookupStatus status)
    {
        var folder = FeaturePaths.FeatureDirectory(id);
        var message = status == FeatureLookupStatus.Invalid
            ? $"The feature '{id}' is not a valid feature: {folder} does not hold a valid feature.json."
            : $"The feature '{id}' does not exist in {folder}.";

        return new ShadeKitError(ShadeKitCodes.FeatureNotFound, message);
    }

    private static ShadeKitWarning? BranchOverridesPointer(string? branchFeatureId, string id)
    {
        if (branchFeatureId is null || string.Equals(branchFeatureId, id, StringComparison.Ordinal))
        {
            return null;
        }

        return new ShadeKitWarning(ShadeKitCodes.BranchOverridesPointer,
            $"{FeaturePaths.PointerFile} now names the feature '{id}', but the current branch names the feature " +
            $"'{branchFeatureId}', which stays the current feature while that branch is checked out.");
    }

    private static FeatureSummary? ToSummary(StoredFeature? feature)
    {
        return feature is null ? null : new FeatureSummary(feature.Id, feature.Title, feature.Profile, feature.Phase);
    }
}
