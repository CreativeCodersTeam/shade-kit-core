namespace CreativeCoders.ShadeKit.Core.GitHub;

/// <summary>
/// Represents a GitHub issue as it is read for a feature request.
/// </summary>
/// <param name="Title">The title of the issue.</param>
/// <param name="Body">The body of the issue, unchanged; an empty string if the issue has no body.</param>
/// <param name="Url">The URL of the issue as GitHub reports it.</param>
/// <param name="Comments">The comments of the issue, in the order GitHub returns them.</param>
public sealed record GitHubIssue(string Title, string Body, string Url, IReadOnlyList<GitHubIssueComment> Comments);

/// <summary>
/// Represents a comment on a GitHub issue.
/// </summary>
/// <param name="Author">The login of the comment author.</param>
/// <param name="CreatedAt">The creation time of the comment, unchanged as GitHub reports it.</param>
/// <param name="Body">The body of the comment, unchanged.</param>
public sealed record GitHubIssueComment(string Author, string CreatedAt, string Body);
