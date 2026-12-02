using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Lists the valid features of the repository that contains a start directory.
/// </summary>
/// <remarks>
/// The service never writes to the file system and does not parse <c>.shadekit/config.json</c>; it only requires that
/// it exists. The filter options are checked after the repository is located and before any feature is read. An
/// <see cref="IOException" /> or <see cref="UnauthorizedAccessException" /> while reading a feature folder, a
/// <c>feature.json</c> file, or the pointer file gives the error <see cref="ShadeKitCodes.IoError" />; a git executable
/// that cannot be started while the current branch is read gives <see cref="ShadeKitCodes.GitNotFound" />.
/// </remarks>
/// <param name="git">The git client used to locate the repository and to read the current branch.</param>
/// <param name="fileSystem">The file system that holds the repository.</param>
public sealed class FeatureListService(IGitClient git, IFileSystem fileSystem)
{
    private readonly InitializedRepositoryLocator _locator = new InitializedRepositoryLocator(git, fileSystem);

    private readonly CurrentFeatureResolver _resolver = new CurrentFeatureResolver(git);

    /// <summary>
    /// Runs <c>feature list</c> with the specified input.
    /// </summary>
    /// <remarks>
    /// The features are sorted by the point in time of <c>createdAt</c> ascending, so values with different offsets
    /// compare correctly, and then by ID (ordinal). The current feature is resolved from the branch and then from the
    /// pointer file, as <c>feature current</c> does. Every folder below <c>.shadekit/features/</c> that is not a valid
    /// feature is left out and reported as a <see cref="ShadeKitCodes.FeatureInvalid" /> warning, whether or not the
    /// filter would have matched it.
    /// </remarks>
    /// <param name="request">The input of <c>feature list</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <c>feature list</c>: on success the sorted features that match the filter, with the
    /// <see cref="ShadeKitCodes.FeatureInvalid" /> warnings first, in folder order, followed by the
    /// <see cref="ShadeKitCodes.PointerInvalid" /> or <see cref="ShadeKitCodes.StalePointer" /> warning of the pointer
    /// file, if any; otherwise, no data and the error of the failed precondition, a
    /// <see cref="ShadeKitCodes.UsageError" /> error for invalid filter options, an <see cref="ShadeKitCodes.IoError" />
    /// error, or a <see cref="ShadeKitCodes.GitNotFound" /> error.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="FeatureListRequest.StartDirectory" /> is <see langword="null" />.
    /// </exception>
    public async Task<Envelope<FeatureListData>> ListAsync(FeatureListRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.StartDirectory);

        var location = await _locator.LocateAsync(request.StartDirectory, cancellationToken).ConfigureAwait(false);

        if (location.Repository is not { } repository)
        {
            // InitializedRepositoryResult carries an error whenever it has no repository.
            return Envelope<FeatureListData>.Failure(location.Error!, []);
        }

        var parse = FeatureListFilter.Parse(request.Phases, request.Active);

        if (parse.Filter is not { } filter)
        {
            // FeatureListFilterParse carries an error whenever it has no filter.
            return Envelope<FeatureListData>.Failure(parse.Error!, []);
        }

        return await RunAsync(repository, () => ListFeaturesAsync(repository, filter, cancellationToken))
            .ConfigureAwait(false);
    }

    private async Task<Envelope<FeatureListData>> ListFeaturesAsync(InitializedRepository repository,
        FeatureListFilter filter, CancellationToken cancellationToken)
    {
        var store = new FeatureStore(repository.Files);
        var listing = store.List();
        var resolution = await _resolver.ResolveAsync(repository, store, cancellationToken).ConfigureAwait(false);
        var currentId = resolution.Feature?.Id;

        var features = listing.Features
            .Where(feature => filter.Matches(feature.Phase))
            .OrderBy(feature => feature.CreatedAtInstant)
            .ThenBy(feature => feature.Id, StringComparer.Ordinal)
            .Select(feature => ToItem(feature, string.Equals(feature.Id, currentId, StringComparison.Ordinal)))
            .ToList();

        return Envelope<FeatureListData>.Success(new FeatureListData(features),
            [.. listing.Warnings, .. resolution.Warnings]);
    }

    private static async Task<Envelope<FeatureListData>> RunAsync(InitializedRepository repository,
        Func<Task<Envelope<FeatureListData>>> command)
    {
        try
        {
            return await command().ConfigureAwait(false);
        }
        catch (FileOperationException exception)
        {
            return Envelope<FeatureListData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, exception.Message), []);
        }
        catch (GitNotFoundException)
        {
            return Envelope<FeatureListData>.Failure(new ShadeKitError(ShadeKitCodes.GitNotFound,
                $"The git executable cannot be found or started, so the current branch of '{repository.Root}' " +
                "cannot be read."), []);
        }
    }

    private static FeatureListItem ToItem(StoredFeature feature, bool isCurrent)
    {
        return new FeatureListItem(feature.Id, feature.Title, feature.Profile, feature.Phase, feature.CreatedAt,
            isCurrent);
    }
}
