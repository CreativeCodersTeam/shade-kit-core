using System.Globalization;
using System.Text.Json;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Processes;

namespace CreativeCoders.ShadeKit.Core.GitHub;

/// <summary>
/// Provides an <see cref="IGitHubIssueReader" /> that reads issues through the GitHub CLI (<c>gh</c>).
/// </summary>
/// <remarks>
/// <see cref="ReadAsync" /> first runs <c>gh auth status --hostname github.com</c>; a non-zero exit code is reported
/// as <see cref="ShadeKitCodes.GhAuthRequired" />, independent of the wording of the <c>gh</c> output. Then it runs
/// <c>gh issue view &lt;canonical url&gt; --json title,body,comments,url</c>; a non-zero exit code or output that is not
/// the expected JSON is reported as <see cref="ShadeKitCodes.IssueReadFailed" />. A <c>gh</c> executable that cannot
/// be started is reported as <see cref="ShadeKitCodes.GhNotFound" />. Both commands only read, and closed issues are
/// read like open ones.
/// </remarks>
public sealed class GhCliIssueReader : IGitHubIssueReader
{
    private const string DefaultGhExecutable = "gh";

    private const string GitHubHost = "github.com";

    private const string IssueFields = "title,body,comments,url";

    private readonly IExternalCommandRunner _runner;

    private readonly string _ghExecutable;

    /// <summary>
    /// Initializes a new instance of the <see cref="GhCliIssueReader" /> class that runs <c>gh</c> from <c>PATH</c>.
    /// </summary>
    public GhCliIssueReader()
        : this(new ExternalCommandRunner(), DefaultGhExecutable)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GhCliIssueReader" /> class that runs the specified executable
    /// through the specified runner.
    /// </summary>
    /// <param name="runner">The runner that starts the <c>gh</c> processes.</param>
    /// <param name="ghExecutable">The name or path of the <c>gh</c> executable.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="runner" /> or <paramref name="ghExecutable" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="ghExecutable" /> is empty or consists only of white-space characters.
    /// </exception>
    internal GhCliIssueReader(IExternalCommandRunner runner, string ghExecutable)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentException.ThrowIfNullOrWhiteSpace(ghExecutable);

        _runner = runner;
        _ghExecutable = ghExecutable;
    }

    /// <inheritdoc />
    public async Task<IssueReadResult> ReadAsync(GitHubIssueUrl url, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(url);

        try
        {
            return await ReadWithGhAsync(url.Canonical, cancellationToken).ConfigureAwait(false);
        }
        catch (ExecutableNotFoundException)
        {
            return Failure(ShadeKitCodes.GhNotFound,
                $"The GitHub CLI executable '{_ghExecutable}' cannot be found or started. Install the GitHub CLI " +
                "(gh) and try again.");
        }
    }

    private async Task<IssueReadResult> ReadWithGhAsync(string canonicalUrl, CancellationToken cancellationToken)
    {
        var authStatus = await _runner.RunAsync(_ghExecutable, ["auth", "status", "--hostname", GitHubHost],
            cancellationToken).ConfigureAwait(false);

        if (authStatus.ExitCode != 0)
        {
            return Failure(ShadeKitCodes.GhAuthRequired,
                $"The GitHub CLI is not authenticated for {GitHubHost}. Run 'gh auth login' and try again.");
        }

        var issueView = await _runner.RunAsync(_ghExecutable, ["issue", "view", canonicalUrl, "--json", IssueFields],
            cancellationToken).ConfigureAwait(false);

        return issueView.ExitCode == 0
            ? ParseIssue(issueView.StandardOutput, canonicalUrl)
            : Failure(ShadeKitCodes.IssueReadFailed, DescribeIssueViewFailure(issueView, canonicalUrl));
    }

    private static string DescribeIssueViewFailure(ExternalCommandResult issueView, string canonicalUrl)
    {
        var message = string.Create(CultureInfo.InvariantCulture,
            $"The GitHub CLI cannot read the issue {canonicalUrl} (exit code {issueView.ExitCode})");
        var errorOutput = issueView.StandardError.Trim();

        return errorOutput.Length == 0 ? message + "." : $"{message}: {errorOutput}";
    }

    private static IssueReadResult ParseIssue(string output, string canonicalUrl)
    {
        try
        {
            using var document = JsonDocument.Parse(output);
            var root = document.RootElement;
            ExpectKind(root, JsonValueKind.Object, "the output");

            var issue = new GitHubIssue(GetString(root, "title"), GetString(root, "body"), GetString(root, "url"),
                ReadComments(GetProperty(root, "comments", JsonValueKind.Array)));

            return new IssueReadResult(issue, null);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            // InvalidOperationException: a string value that is not valid UTF-16, for example an unpaired surrogate.
            return Failure(ShadeKitCodes.IssueReadFailed,
                $"The GitHub CLI returned output for the issue {canonicalUrl} that is not a readable issue: " +
                exception.Message);
        }
    }

    private static List<GitHubIssueComment> ReadComments(JsonElement comments)
    {
        var result = new List<GitHubIssueComment>(comments.GetArrayLength());

        foreach (var comment in comments.EnumerateArray())
        {
            ExpectKind(comment, JsonValueKind.Object, "a comment");
            var author = GetProperty(comment, "author", JsonValueKind.Object);
            result.Add(new GitHubIssueComment(GetString(author, "login"), GetString(comment, "createdAt"),
                GetString(comment, "body")));
        }

        return result;
    }

    private static string GetString(JsonElement element, string name)
    {
        return GetProperty(element, name, JsonValueKind.String).GetString()!;
    }

    private static JsonElement GetProperty(JsonElement element, string name, JsonValueKind kind)
    {
        if (!element.TryGetProperty(name, out var property))
        {
            throw new JsonException($"The field '{name}' is missing.");
        }

        ExpectKind(property, kind, $"the field '{name}'");

        return property;
    }

    private static void ExpectKind(JsonElement element, JsonValueKind kind, string description)
    {
        if (element.ValueKind != kind)
        {
            throw new JsonException($"Expected {description} to be of kind {kind}, but it is {element.ValueKind}.");
        }
    }

    private static IssueReadResult Failure(string code, string message)
    {
        return new IssueReadResult(null, new ShadeKitError(code, message));
    }
}
