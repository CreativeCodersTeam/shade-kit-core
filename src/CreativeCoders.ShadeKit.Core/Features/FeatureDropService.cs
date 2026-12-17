using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Deletes the folder of one feature of the repository that contains a start directory.
/// </summary>
/// <remarks>
/// The service does not parse <c>.shadekit/config.json</c>; it only requires that it exists. An
/// <see cref="IOException" /> or <see cref="UnauthorizedAccessException" /> while reading or deleting gives the error
/// <see cref="ShadeKitCodes.IoError" />, except while deleting the pointer file, which gives the warning
/// <see cref="ShadeKitCodes.StalePointer" />.
/// </remarks>
/// <param name="git">The git client used to locate the repository and to read the current branch.</param>
/// <param name="fileSystem">The file system that holds the repository.</param>
/// <param name="confirmationPrompt">The prompt that asks the human when the request is not confirmed.</param>
public sealed class FeatureDropService(
    IGitClient git,
    IFileSystem fileSystem,
    IConfirmationPrompt confirmationPrompt) : IFeatureDropService
{
    private readonly InitializedRepositoryLocator _locator = new InitializedRepositoryLocator(git, fileSystem);

    private readonly CurrentFeatureResolver _resolver = new CurrentFeatureResolver(git);

    /// <inheritdoc />
    public async Task<Envelope<FeatureDropData>> DropAsync(FeatureDropRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.StartDirectory);

        var location = await _locator.LocateAsync(request.StartDirectory, cancellationToken).ConfigureAwait(false);

        if (location.Repository is not { } repository)
        {
            // InitializedRepositoryResult carries an error whenever it has no repository.
            return Envelope<FeatureDropData>.Failure(location.Error!, []);
        }

        if (!FeatureIds.IsValid(request.Id))
        {
            return Envelope<FeatureDropData>.Failure(FeatureFailures.InvalidId(request.Id), []);
        }

        return await FeatureFailures.MapAsync(repository, () => DropAsync(repository, request, cancellationToken))
            .ConfigureAwait(false);
    }

    private async Task<Envelope<FeatureDropData>> DropAsync(InitializedRepository repository,
        FeatureDropRequest request, CancellationToken cancellationToken)
    {
        var store = new FeatureStore(repository.Files);
        var target = await ReadTargetAsync(repository, store, request.Id, cancellationToken).ConfigureAwait(false);

        if (target is not null && !request.Confirmed)
        {
            if (!await AskAsync(request, target, cancellationToken).ConfigureAwait(false))
            {
                return Envelope<FeatureDropData>.Failure(new ShadeKitError(ShadeKitCodes.ConfirmationRequired,
                    $"{Describe(target)} Nothing was deleted: confirm with --yes."), []);
            }

            // The human may have answered much later, so the files, the pointer, and the branch can have changed.
            target = await ReadTargetAsync(repository, store, request.Id, cancellationToken).ConfigureAwait(false);
        }

        return target is null
            ? Envelope<FeatureDropData>.Failure(FeatureFailures.NotFound(request.Id), [])
            : Delete(repository, store, target);
    }

    // Reads everything the question and the result need, so that no read can fail after the deletion has started.
    // Returns null if the feature has no folder.
    private async Task<DropTarget?> ReadTargetAsync(InitializedRepository repository, FeatureStore store, string id,
        CancellationToken cancellationToken)
    {
        var lookup = store.Find(id);

        if (lookup.Status == FeatureLookupStatus.NotFound)
        {
            return null;
        }

        var resolution = await _resolver.ResolveAsync(repository, store, cancellationToken).ConfigureAwait(false);
        var isCurrent = string.Equals(resolution.Feature?.Id, id, StringComparison.Ordinal);
        var pointer = CurrentFeaturePointer.Read(repository.Files);

        return new DropTarget(
            id,
            lookup.Feature,
            repository.Files.ListFiles(FeaturePaths.FeatureDirectory(id)),
            isCurrent ? resolution.ResolvedBy : ResolvedBy.None,
            string.Equals(pointer.Id, id, StringComparison.Ordinal));
    }

    private async Task<bool> AskAsync(FeatureDropRequest request, DropTarget target,
        CancellationToken cancellationToken)
    {
        return request.AllowPrompt
               && await confirmationPrompt.ConfirmAsync($"{Describe(target)} Drop it?", cancellationToken)
                   .ConfigureAwait(false);
    }

    private static Envelope<FeatureDropData> Delete(InitializedRepository repository, FeatureStore store,
        DropTarget target)
    {
        var warnings = new List<ShadeKitWarning>();

        store.Delete(target.Id);

        if (target.CurrentBy != ResolvedBy.None)
        {
            warnings.Add(CurrentFeatureDropped(target));
        }

        var pointerRemoved = target.IsNamedByPointer && TryDeletePointer(repository, target.Id, warnings);
        var data = new FeatureDropData(target.Id, target.Feature?.Title, target.Feature?.Phase,
            FeaturePaths.FeatureDirectory(target.Id), target.Files, pointerRemoved);

        return Envelope<FeatureDropData>.Success(data, warnings);
    }

    private static bool TryDeletePointer(InitializedRepository repository, string id, List<ShadeKitWarning> warnings)
    {
        try
        {
            CurrentFeaturePointer.Delete(repository.Files);

            return true;
        }
        catch (FileOperationException exception)
        {
            // The feature is already gone, so the run succeeds and only reports what is left behind.
            warnings.Add(new ShadeKitWarning(ShadeKitCodes.StalePointer,
                $"{FeaturePaths.PointerFile} still names the dropped feature '{id}', because it cannot be deleted: " +
                exception.Message));

            return false;
        }
    }

    private static ShadeKitWarning CurrentFeatureDropped(DropTarget target)
    {
        var message = $"The dropped feature '{target.Id}' was the current feature.";

        if (target.CurrentBy == ResolvedBy.Branch)
        {
            message += " The current branch still names it; SHADE Kit does not delete branches.";
        }

        return new ShadeKitWarning(ShadeKitCodes.CurrentFeatureDropped, message);
    }

    private static string Describe(DropTarget target)
    {
        var state = target.Feature is { } feature
            ? $"\"{Printable(feature.Title)}\", phase {Printable(feature.Phase)}"
            : "no valid feature.json";
        var current = target.CurrentBy == ResolvedBy.None ? string.Empty : ", the current feature,";
        var fileCount = target.Files.Count == 1 ? "1 file" : $"{target.Files.Count} files";

        return $"The feature '{target.Id}' ({state}){current} would be dropped, which deletes " +
               $"{FeaturePaths.FeatureDirectory(target.Id)} ({fileCount}). Files that are not committed to git " +
               "cannot be restored.";
    }

    // The title comes from the request, which is untrusted (P5): a terminal control sequence or a change of the text
    // direction in it could hide the question that guards the deletion.
    private static string Printable(string value)
    {
        return string.Concat(value.Select(character => CanHideText(character) ? ' ' : character));
    }

    private static bool CanHideText(char character)
    {
        return char.IsControl(character)
               || character is '\u061C' or '\u200E' or '\u200F' // direction marks
                   or '\u2028' or '\u2029' // line and paragraph separator
                   or (>= '\u202A' and <= '\u202E') // direction embeddings and overrides
                   or (>= '\u2066' and <= '\u2069'); // direction isolates
    }

    /// <summary>
    /// Represents the feature to drop as it was last read before the deletion.
    /// </summary>
    /// <param name="Id">The ID of the feature.</param>
    /// <param name="Feature">The feature, or <see langword="null" /> if its folder holds no valid feature.</param>
    /// <param name="Files">The files of the folder, relative to the repository root.</param>
    /// <param name="CurrentBy">
    /// One of the enumeration values that specifies what makes the feature the current one;
    /// <see cref="ResolvedBy.None" /> if it is not the current feature.
    /// </param>
    /// <param name="IsNamedByPointer">
    /// <see langword="true" /> if the pointer file is valid and names the feature; otherwise, <see langword="false" />.
    /// </param>
    private sealed record DropTarget(
        string Id,
        StoredFeature? Feature,
        IReadOnlyList<string> Files,
        ResolvedBy CurrentBy,
        bool IsNamedByPointer);
}
