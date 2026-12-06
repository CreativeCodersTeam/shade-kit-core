using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Runs <c>feature list</c>, which lists the features of a repository.
/// </summary>
public interface IFeatureListService
{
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
    Task<Envelope<FeatureListData>> ListAsync(FeatureListRequest request,
        CancellationToken cancellationToken = default);
}
