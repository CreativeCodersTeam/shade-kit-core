using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Runs <c>feature new</c>, which creates a new feature.
/// </summary>
public interface IFeatureNewService
{
    /// <summary>
    /// Runs <c>feature new</c> with the specified request.
    /// </summary>
    /// <param name="request">The input of <c>feature new</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <c>feature new</c>: on success the new feature and the current feature after the run (no feature if it cannot
    /// be resolved because of an IO failure or a missing git executable), with the warnings
    /// <see cref="ShadeKitCodes.PointerNotSet" />, <see cref="ShadeKitCodes.PointerInvalid" />,
    /// <see cref="ShadeKitCodes.StalePointer" />, and <see cref="ShadeKitCodes.BranchOverridesPointer" /> in this order,
    /// where they apply; otherwise, no data and the error of the failed check, or an
    /// <see cref="ShadeKitCodes.IoError" /> or <see cref="ShadeKitCodes.GitNotFound" /> error that occurred before the
    /// feature folder was written.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="FeatureNewRequest.StartDirectory" /> is <see langword="null" />.
    /// </exception>
    Task<Envelope<FeatureNewData>> CreateAsync(FeatureNewRequest request,
        CancellationToken cancellationToken = default);
}
