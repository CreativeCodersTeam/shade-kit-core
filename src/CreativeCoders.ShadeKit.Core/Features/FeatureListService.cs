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
public sealed class FeatureListService(IGitClient git, IFileSystem fileSystem) : IFeatureListService
{
    private readonly InitializedRepositoryLocator _locator = new InitializedRepositoryLocator(git, fileSystem);

    private readonly CurrentFeatureResolver _resolver = new CurrentFeatureResolver(git);

    /// <inheritdoc />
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
