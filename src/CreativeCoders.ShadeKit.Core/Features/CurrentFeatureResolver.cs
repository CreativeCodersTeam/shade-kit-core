using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the current feature of a repository and how it was resolved.
/// </summary>
/// <param name="Feature">The current feature, or <see langword="null" /> if there is no current feature.</param>
/// <param name="ResolvedBy">One of the enumeration values that specifies how <paramref name="Feature" /> was resolved.</param>
/// <param name="BranchFeatureId">
/// The ID of the feature that the current branch names, or <see langword="null" /> if the branch names no valid
/// feature.
/// </param>
/// <param name="Warnings">
/// The <see cref="ShadeKitCodes.PointerInvalid" /> or <see cref="ShadeKitCodes.StalePointer" /> warning of the pointer
/// file; empty if there is none.
/// </param>
internal sealed record CurrentFeatureResolution(
    StoredFeature? Feature,
    ResolvedBy ResolvedBy,
    string? BranchFeatureId,
    IReadOnlyList<ShadeKitWarning> Warnings);

/// <summary>
/// Resolves the current feature of a repository: first from the current branch, then from the pointer file.
/// </summary>
/// <remarks>
/// The branch names a feature when the part of its name after the last <c>/</c> matches the ID pattern and names a
/// valid feature. A detached HEAD names no feature. Only if the branch names no feature is the pointer file read; a
/// pointer that is invalid, or that names a feature that does not exist or is not valid, adds a warning and gives no
/// current feature.
/// </remarks>
/// <param name="git">The git client used to read the current branch.</param>
internal sealed class CurrentFeatureResolver(IGitClient git)
{
    private readonly IGitClient _git = git ?? throw new ArgumentNullException(nameof(git));

    /// <summary>
    /// Resolves the current feature of the specified repository.
    /// </summary>
    /// <param name="repository">The initialised repository.</param>
    /// <param name="store">The features of <paramref name="repository" />.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the feature that the branch names
    /// with <see cref="ResolvedBy.Branch" />; otherwise, the feature that the pointer file names with
    /// <see cref="ResolvedBy.Pointer" />; otherwise, no feature with <see cref="ResolvedBy.None" /> and the warning of
    /// the pointer file, if any.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="repository" /> or <paramref name="store" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="GitNotFoundException">The git executable cannot be found or started.</exception>
    /// <exception cref="FileOperationException">A <c>feature.json</c> file or the pointer file cannot be read.</exception>
    public async Task<CurrentFeatureResolution> ResolveAsync(InitializedRepository repository, FeatureStore store,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(store);

        var branch = await _git.GetCurrentBranchAsync(repository.Root, cancellationToken).ConfigureAwait(false);

        if (FindBranchFeature(branch, store) is { } branchFeature)
        {
            return new CurrentFeatureResolution(branchFeature, ResolvedBy.Branch, branchFeature.Id, Warnings: []);
        }

        var pointer = CurrentFeaturePointer.Read(repository.Files);

        if (pointer.Id is null)
        {
            // No pointer file, or an invalid one with its warning.
            return NoCurrentFeature(pointer.Warning);
        }

        var lookup = store.Find(pointer.Id);

        return lookup.Status == FeatureLookupStatus.Found
            ? new CurrentFeatureResolution(lookup.Feature, ResolvedBy.Pointer, BranchFeatureId: null, Warnings: [])
            : NoCurrentFeature(StalePointer(pointer.Id, lookup.Status));
    }

    private static StoredFeature? FindBranchFeature(string? branch, FeatureStore store)
    {
        if (branch is null)
        {
            return null;
        }

        // Find reports a segment that does not match the ID pattern as not found, before it becomes a path.
        var lookup = store.Find(branch[(branch.LastIndexOf('/') + 1)..]);

        return lookup.Status == FeatureLookupStatus.Found ? lookup.Feature : null;
    }

    private static ShadeKitWarning StalePointer(string id, FeatureLookupStatus status)
    {
        var reason = status == FeatureLookupStatus.Invalid ? "is not a valid feature" : "does not exist";

        return new ShadeKitWarning(ShadeKitCodes.StalePointer,
            $"{FeaturePaths.PointerFile} names the feature '{id}', which {reason}.");
    }

    private static CurrentFeatureResolution NoCurrentFeature(ShadeKitWarning? warning)
    {
        return new CurrentFeatureResolution(Feature: null, ResolvedBy.None, BranchFeatureId: null,
            warning is null ? [] : [warning]);
    }
}
