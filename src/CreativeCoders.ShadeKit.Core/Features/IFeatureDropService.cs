using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Runs <c>feature drop</c>, which deletes the folder of an unwanted feature.
/// </summary>
public interface IFeatureDropService
{
    /// <summary>
    /// Runs <c>feature drop</c>: deletes the folder of the specified feature, and the pointer file if it names the
    /// feature.
    /// </summary>
    /// <remarks>
    /// The feature can be in any phase, and its folder does not need to hold a valid feature. Every check runs before
    /// the confirmation, and nothing is deleted without one. After a "yes" to the question the feature is read again,
    /// because it can have changed while the question was open; a failure of this second read deletes nothing either.
    /// Git is only read: branches, commits, and the index stay as they are. If the folder cannot be deleted
    /// completely, some of its files may be gone; another run finishes the deletion.
    /// </remarks>
    /// <param name="request">The input of <c>feature drop</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <c>feature drop</c>: on success the dropped feature and its deleted files, with the warning
    /// <see cref="ShadeKitCodes.CurrentFeatureDropped" /> if it was the current feature and the warning
    /// <see cref="ShadeKitCodes.StalePointer" /> if the pointer file names it but cannot be deleted; otherwise, no
    /// data and the error of the failed precondition, a <see cref="ShadeKitCodes.UsageError" /> error for an ID that
    /// does not match the ID pattern, or a <see cref="ShadeKitCodes.FeatureNotFound" />,
    /// <see cref="ShadeKitCodes.ConfirmationRequired" />, <see cref="ShadeKitCodes.IoError" />, or
    /// <see cref="ShadeKitCodes.GitNotFound" /> error.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="FeatureDropRequest.StartDirectory" /> is <see langword="null" />.
    /// </exception>
    Task<Envelope<FeatureDropData>> DropAsync(FeatureDropRequest request,
        CancellationToken cancellationToken = default);
}
