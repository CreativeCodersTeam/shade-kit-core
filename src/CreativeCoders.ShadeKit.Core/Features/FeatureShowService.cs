using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Shows one feature of the repository that contains a start directory: the feature with a given ID, or the current
/// feature.
/// </summary>
/// <remarks>
/// The service never writes to the file system and does not parse <c>.shadekit/config.json</c>; it only requires that
/// it exists. An <see cref="IOException" /> or <see cref="UnauthorizedAccessException" /> while reading a
/// <c>feature.json</c> file, the pointer file, or the feature folder gives the error
/// <see cref="ShadeKitCodes.IoError" />; a git executable that cannot be started while the current branch is read gives
/// <see cref="ShadeKitCodes.GitNotFound" />.
/// </remarks>
/// <param name="git">The git client used to locate the repository and to read the current branch.</param>
/// <param name="fileSystem">The file system that holds the repository.</param>
public sealed class FeatureShowService(IGitClient git, IFileSystem fileSystem) : IFeatureShowService
{
    private readonly InitializedRepositoryLocator _locator = new InitializedRepositoryLocator(git, fileSystem);

    private readonly CurrentFeatureResolver _resolver = new CurrentFeatureResolver(git);

    /// <inheritdoc />
    public async Task<Envelope<FeatureShowData>> ShowAsync(FeatureShowRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.StartDirectory);

        var location = await _locator.LocateAsync(request.StartDirectory, cancellationToken).ConfigureAwait(false);

        if (location.Repository is not { } repository)
        {
            // InitializedRepositoryResult carries an error whenever it has no repository.
            return Envelope<FeatureShowData>.Failure(location.Error!, []);
        }

        var id = request.Id;

        if (id is not null && !FeatureIds.IsValid(id))
        {
            return Envelope<FeatureShowData>.Failure(FeatureFailures.InvalidId(id), []);
        }

        return await FeatureFailures.MapAsync(repository, async () => id is null
                ? await ShowCurrentAsync(repository, cancellationToken).ConfigureAwait(false)
                : ShowById(repository, id))
            .ConfigureAwait(false);
    }

    private static Envelope<FeatureShowData> ShowById(InitializedRepository repository, string id)
    {
        var lookup = new FeatureStore(repository.Files).Find(id);

        return lookup switch
        {
            { Status: FeatureLookupStatus.Found, Feature: { } feature } =>
                Envelope<FeatureShowData>.Success(ToData(repository, feature), []),
            { Status: FeatureLookupStatus.Invalid } =>
                Envelope<FeatureShowData>.Failure(new ShadeKitError(ShadeKitCodes.FeatureInvalid,
                    FeatureFailures.InvalidFeatureMessage(id)), []),
            _ => Envelope<FeatureShowData>.Failure(FeatureFailures.NotFound(id), [])
        };
    }

    private async Task<Envelope<FeatureShowData>> ShowCurrentAsync(InitializedRepository repository,
        CancellationToken cancellationToken)
    {
        var resolution = await _resolver.ResolveAsync(repository, new FeatureStore(repository.Files),
            cancellationToken).ConfigureAwait(false);

        if (resolution.Feature is not { } feature)
        {
            return Envelope<FeatureShowData>.Failure(new ShadeKitError(ShadeKitCodes.NoCurrentFeature,
                $"There is no current feature: the current branch and {FeaturePaths.PointerFile} name no valid " +
                "feature. Give the feature ID, or select a feature with 'shade-kit feature set <id>'."),
                resolution.Warnings);
        }

        return Envelope<FeatureShowData>.Success(ToData(repository, feature), resolution.Warnings);
    }

    private static FeatureShowData ToData(InitializedRepository repository, StoredFeature feature)
    {
        return new FeatureShowData(feature.Content,
            repository.Files.ListFiles(FeaturePaths.FeatureDirectory(feature.Id)));
    }
}
