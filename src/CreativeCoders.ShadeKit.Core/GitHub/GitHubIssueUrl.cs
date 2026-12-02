using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CreativeCoders.ShadeKit.Core.GitHub;

/// <summary>
/// Represents the URL of an issue on <c>github.com</c>.
/// </summary>
/// <remarks>
/// <see cref="TryParse" /> accepts only <c>https://github.com/&lt;owner&gt;/&lt;repo&gt;/issues/&lt;number&gt;</c>.
/// The scheme and the host are compared case-insensitively; the path is case-sensitive. A trailing <c>/</c>, a query,
/// and a fragment are allowed and ignored. Every other URL is rejected, including <c>http://</c> URLs, other hosts,
/// URLs with user information or a port, pull-request URLs, and numbers with leading zeros.
/// </remarks>
/// <param name="Owner">The owner of the repository, as it appears in the URL.</param>
/// <param name="Repository">The name of the repository, as it appears in the URL.</param>
/// <param name="Number">The issue number, greater than zero.</param>
public sealed partial record GitHubIssueUrl(string Owner, string Repository, int Number)
{
    /// <summary>
    /// Gets the canonical form of the issue URL.
    /// </summary>
    /// <value>
    /// <c>https://github.com/&lt;owner&gt;/&lt;repo&gt;/issues/&lt;number&gt;</c> with a lower-case scheme and host and
    /// without a trailing <c>/</c>, query, or fragment.
    /// </value>
    public string Canonical =>
        string.Create(CultureInfo.InvariantCulture, $"https://github.com/{Owner}/{Repository}/issues/{Number}");

    /// <summary>
    /// Tries to parse the specified value as a GitHub issue URL.
    /// </summary>
    /// <param name="value">The value to parse.</param>
    /// <param name="url">
    /// When this method returns <see langword="true" />, the parsed issue URL; otherwise, <see langword="null" />.
    /// </param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="value" /> is a GitHub issue URL; <see langword="false" /> if it is not
    /// or is <see langword="null" />.
    /// </returns>
    public static bool TryParse(string value, [NotNullWhen(true)] out GitHubIssueUrl? url)
    {
        url = null;

        if (value is null)
        {
            return false;
        }

        var match = IssueUrlPattern().Match(value);

        if (!match.Success
            || !int.TryParse(match.Groups["number"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture,
                out var number))
        {
            return false;
        }

        url = new GitHubIssueUrl(match.Groups["owner"].Value, match.Groups["repo"].Value, number);

        return true;
    }

    // Owner: letters, digits, and hyphens, not starting with a hyphen. Repository: letters, digits, '.', '_', '-',
    // but not "." or "..". Number: no leading zero; int.TryParse rejects values that do not fit into an int.
    // \S* keeps white space out of the query and fragment; \z instead of $ so a final line feed is rejected.
    [GeneratedRegex(
        @"^(?i:https://github\.com)/(?<owner>[A-Za-z0-9][A-Za-z0-9-]*)/(?<repo>(?!\.\.?/)[A-Za-z0-9._-]+)/issues/(?<number>[1-9][0-9]*)/?(?:[?#]\S*)?\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex IssueUrlPattern();
}
