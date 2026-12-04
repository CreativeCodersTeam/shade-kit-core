using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Runs <c>feature current</c> and <c>feature set</c>, which read and set the current feature.
/// </summary>
public interface IFeatureCurrentService
{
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
    Task<Envelope<FeatureCurrentData>> GetCurrentAsync(string startDirectory,
        CancellationToken cancellationToken = default);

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
    Task<Envelope<FeatureSetData>> SetAsync(FeatureSetRequest request,
        CancellationToken cancellationToken = default);
}
