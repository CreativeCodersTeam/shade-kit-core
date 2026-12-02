using CreativeCoders.ShadeKit.Core.GitHub;
using CreativeCoders.ShadeKit.Core.Output;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

/// <summary>
/// Creates FakeItEasy fakes of <see cref="IGitHubIssueReader" />.
/// </summary>
internal static class FakeIssueReader
{
    /// <summary>
    /// Creates an issue reader that must not be called.
    /// </summary>
    /// <returns>A strict fake that throws an <see cref="ExpectationException" /> for every call.</returns>
    public static IGitHubIssueReader NotCalled()
    {
        return A.Fake<IGitHubIssueReader>(options => options.Strict());
    }

    /// <summary>
    /// Creates an issue reader that returns the specified issue for every URL.
    /// </summary>
    /// <param name="issue">The issue to return.</param>
    /// <returns>A fake whose <see cref="IGitHubIssueReader.ReadAsync" /> returns <paramref name="issue" />.</returns>
    public static IGitHubIssueReader Returns(GitHubIssue issue)
    {
        return Reading(new IssueReadResult(issue, Error: null));
    }

    /// <summary>
    /// Creates an issue reader that fails with the specified error for every URL.
    /// </summary>
    /// <param name="error">The error to return.</param>
    /// <returns>A fake whose <see cref="IGitHubIssueReader.ReadAsync" /> returns <paramref name="error" />.</returns>
    public static IGitHubIssueReader Fails(ShadeKitError error)
    {
        return Reading(new IssueReadResult(Issue: null, error));
    }

    private static IGitHubIssueReader Reading(IssueReadResult result)
    {
        var reader = A.Fake<IGitHubIssueReader>();
        A.CallTo(() => reader.ReadAsync(A<GitHubIssueUrl>._, A<CancellationToken>._)).Returns(result);

        return reader;
    }
}
