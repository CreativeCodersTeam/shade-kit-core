using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Runs <c>status</c>, which reports the workflow state of the current feature.
/// </summary>
public interface IStatusService
{
    /// <summary>
    /// Runs <c>status</c> on the current feature of the repository that contains the specified directory.
    /// </summary>
    /// <remarks>
    /// The <see cref="ShadeKitCodes.PointerInvalid" /> or <see cref="ShadeKitCodes.StalePointer" /> warning of the
    /// resolution of the current feature is reported both on success and with the error.
    /// </remarks>
    /// <param name="startDirectory">The directory to start from, usually the current directory. The repository is
    /// located from it.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of <c>status</c>: on
    /// success the current feature, how it was resolved, the approval of its plan, the steps of its profile, the skills
    /// that the human can call next, and the sorted files of its folder; otherwise, no data and the error of the failed
    /// precondition, a <see cref="ShadeKitCodes.NoCurrentFeature" /> or <see cref="ShadeKitCodes.FeatureInvalid" />
    /// error, an <see cref="ShadeKitCodes.IoError" /> error, or a <see cref="ShadeKitCodes.GitNotFound" /> error.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="startDirectory" /> is <see langword="null" />.</exception>
    Task<Envelope<StatusData>> GetStatusAsync(string startDirectory,
        CancellationToken cancellationToken = default);
}
