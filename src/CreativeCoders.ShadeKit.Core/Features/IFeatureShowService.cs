using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Runs <c>feature show</c>, which shows one feature.
/// </summary>
public interface IFeatureShowService
{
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
    Task<Envelope<FeatureShowData>> ShowAsync(FeatureShowRequest request,
        CancellationToken cancellationToken = default);
}
