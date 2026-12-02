using System.Text;
using CreativeCoders.ShadeKit.Core.Files;

namespace CreativeCoders.ShadeKit.Core.GitHub;

/// <summary>
/// Renders the <c>request.md</c> of a feature that was created from a GitHub issue.
/// </summary>
/// <remarks>
/// The content consists of blocks separated by one blank line: <c># &lt;title&gt;</c>, <c>Source: &lt;canonical
/// url&gt;</c>, the issue body, and, if the issue has comments, <c>## Comments</c> followed by
/// <c>### &lt;author&gt; — &lt;createdAt&gt;</c> (with an em dash, U+2014) and the comment body per comment, in the
/// given order. Bodies are written unchanged, including their own line endings; a body that does not end with LF gets
/// one LF, and an empty body is left out together with its blank line. All generated line breaks are LF, so
/// the content always ends with a line break. The bytes are UTF-8 without BOM.
/// </remarks>
internal static class IssueRequestRenderer
{
    private const char LineFeed = '\n';

    /// <summary>
    /// Renders the <c>request.md</c> content for the specified issue.
    /// </summary>
    /// <param name="issue">The issue that was read.</param>
    /// <param name="url">The issue URL whose canonical form is written in the <c>Source:</c> line.</param>
    /// <returns>The UTF-8 bytes of <c>request.md</c>, without BOM.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="issue" /> or <paramref name="url" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="EncoderFallbackException">A text of the issue contains an unpaired surrogate.</exception>
    public static byte[] Render(GitHubIssue issue, GitHubIssueUrl url)
    {
        ArgumentNullException.ThrowIfNull(issue);
        ArgumentNullException.ThrowIfNull(url);

        var blocks = new List<string> { $"# {issue.Title}", $"Source: {url.Canonical}", issue.Body };

        if (issue.Comments.Count > 0)
        {
            blocks.Add("## Comments");

            foreach (var comment in issue.Comments)
            {
                blocks.Add($"### {comment.Author} — {comment.CreatedAt}");
                blocks.Add(comment.Body);
            }
        }

        var content = string.Join(LineFeed, blocks.Where(block => block.Length > 0).Select(EndWithLineBreak));

        return Utf8.StrictWithoutBom.GetBytes(content);
    }

    private static string EndWithLineBreak(string block)
    {
        // A CRLF line ending also ends with LF; a lone CR does not count as a line break.
        return block.EndsWith(LineFeed) ? block : block + LineFeed;
    }
}
