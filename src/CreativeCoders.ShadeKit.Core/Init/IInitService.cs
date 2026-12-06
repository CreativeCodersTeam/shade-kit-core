using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Runs <c>init</c>, which sets up the SHADE Kit structure in a repository.
/// </summary>
public interface IInitService
{
    /// <summary>
    /// Runs <c>init</c> for the repository that contains the start directory of the specified request.
    /// </summary>
    /// <param name="request">The input of <c>init</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of <c>init</c>: on
    /// success the repository root, the processed entries (the <c>.shadekit/</c> structure, then <c>AGENTS.md</c>,
    /// then <c>CLAUDE.md</c>), and the warnings in the same order; otherwise, no data and the error of the first
    /// precondition that failed, or an <see cref="ShadeKitCodes.IoError" /> error whose message ends with the
    /// root-relative failing path in parentheses, together with the warnings reported before the failure.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="request" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    /// A shipped template path leaves <c>.shadekit/templates/</c>; nothing has been written.
    /// </exception>
    Task<Envelope<InitData>> InitializeAsync(InitRequest request,
        CancellationToken cancellationToken = default);
}
