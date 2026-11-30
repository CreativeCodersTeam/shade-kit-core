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
public sealed class FeatureShowService(IGitClient git, IFileSystem fileSystem)
{
    private readonly InitializedRepositoryLocator _locator = new InitializedRepositoryLocator(git, fileSystem);

    private readonly CurrentFeatureResolver _resolver = new CurrentFeatureResolver(git);

    /// <summary>
    /// Runs <c>feature show</c> with the specified input.
    /// </summary>
    /// <remarks>
    /// A given feature ID is checked against the ID pattern before it is used as a folder name, and the current branch
    /// and the pointer file are not read. Without a feature ID the current feature is resolved from the branch and then
    /// from the pointer file, as <c>feature current</c> does; the <see cref="ShadeKitCodes.PointerInvalid" /> or
    /// <see cref="ShadeKitCodes.StalePointer" /> warning of that resolution is reported both on success and with the
    /// <see cref="ShadeKitCodes.NoCurrentFeature" /> error.
    /// </remarks>
    /// <param name="request">The input of <c>feature show</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <c>feature show</c>: on success the complete content of <c>feature.json</c> and the sorted files of the feature
    /// folder; otherwise, no data and the error of the failed precondition, a <see cref="ShadeKitCodes.UsageError" />
    /// error for an ID that does not match the ID pattern, a <see cref="ShadeKitCodes.FeatureNotFound" />,
    /// <see cref="ShadeKitCodes.FeatureInvalid" />, or <see cref="ShadeKitCodes.NoCurrentFeature" /> error, an
    /// <see cref="ShadeKitCodes.IoError" /> error, or a <see cref="ShadeKitCodes.GitNotFound" /> error.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="FeatureShowRequest.StartDirectory" /> is <see langword="null" />.
    /// </exception>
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
            return Envelope<FeatureShowData>.Failure(new ShadeKitError(ShadeKitCodes.UsageError,
                $"The feature ID '{id}' is not valid: use lower-case letters a-z and digits 0-9 in words separated " +
                "by single hyphens."), []);
        }

        return await RunAsync(repository, async () => id is null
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
                    $"The feature '{id}' is not a valid feature: {FeaturePaths.FeatureDirectory(id)} does not hold a " +
                    "valid feature.json."), []),
            _ => Envelope<FeatureShowData>.Failure(new ShadeKitError(ShadeKitCodes.FeatureNotFound,
                $"The feature '{id}' does not exist in {FeaturePaths.FeatureDirectory(id)}."), [])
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

    private static async Task<Envelope<FeatureShowData>> RunAsync(InitializedRepository repository,
        Func<Task<Envelope<FeatureShowData>>> command)
    {
        try
        {
            return await command().ConfigureAwait(false);
        }
        catch (FileOperationException exception)
        {
            return Envelope<FeatureShowData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, exception.Message), []);
        }
        catch (GitNotFoundException)
        {
            return Envelope<FeatureShowData>.Failure(new ShadeKitError(ShadeKitCodes.GitNotFound,
                $"The git executable cannot be found or started, so the current branch of '{repository.Root}' " +
                "cannot be read."), []);
        }
    }
}
