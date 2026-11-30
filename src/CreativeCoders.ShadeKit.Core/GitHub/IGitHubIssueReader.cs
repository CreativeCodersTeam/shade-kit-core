using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.GitHub;

/// <summary>
/// Represents the result of reading a GitHub issue.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Issue" /> and <see cref="Error" /> is set.
/// </remarks>
/// <param name="Issue">The issue that was read, or <see langword="null" /> if reading failed.</param>
/// <param name="Error">
/// The <see cref="ShadeKitCodes.GhNotFound" />, <see cref="ShadeKitCodes.GhAuthRequired" />, or
/// <see cref="ShadeKitCodes.IssueReadFailed" /> error, or <see langword="null" /> if the issue was read.
/// </param>
public sealed record IssueReadResult(GitHubIssue? Issue, ShadeKitError? Error);

/// <summary>
/// Defines the seam through which SHADE Kit reads GitHub issues.
/// </summary>
public interface IGitHubIssueReader
{
    /// <summary>
    /// Reads the title, body, URL, and comments of the specified issue.
    /// </summary>
    /// <param name="url">The URL of the issue to read.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    /// A task that represents the asynchronous read. The task result contains the issue, or an error with the code
    /// <see cref="ShadeKitCodes.GhNotFound" />, <see cref="ShadeKitCodes.GhAuthRequired" />, or
    /// <see cref="ShadeKitCodes.IssueReadFailed" />. Failures are reported in the result, not thrown.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="url" /> is <see langword="null" />.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was canceled.</exception>
    Task<IssueReadResult> ReadAsync(GitHubIssueUrl url, CancellationToken cancellationToken);
}
