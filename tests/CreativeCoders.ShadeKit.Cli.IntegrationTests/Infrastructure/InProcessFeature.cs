using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.GitHub;
using CreativeCoders.ShadeKit.Core.Output;
using FakeItEasy;
using Microsoft.Extensions.Time.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the <c>feature</c> services in the test process against the real file system and the real git.
/// </summary>
/// <remarks>
/// It uses the same services as the CLI, so tests that only check what a <c>feature</c> command does to files and which
/// envelope it returns run without starting a <c>shade-kit</c> process. Tests of the command-line contract (exit codes,
/// standard output, usage errors) start the process with <see cref="ShadeKitProcess" /> instead. Services that need the
/// clock or GitHub get a <c>FakeTimeProvider</c> and a fake <c>IGitHubIssueReader</c> here, so no test depends on the
/// time of day or reaches GitHub.
/// </remarks>
internal static class InProcessFeature
{
    /// <summary>
    /// The UTC time of the clock that <see cref="NewAsync" /> uses when no clock is given: 2026-11-29 14:15 local time.
    /// </summary>
    private static readonly DateTimeOffset DefaultUtcNow = new DateTimeOffset(2026, 11, 29, 13, 15, 0, TimeSpan.Zero);

    /// <summary>
    /// The local time zone of the clock that <see cref="NewAsync" /> uses when no clock is given: UTC+01:00 without
    /// daylight saving time, so the result does not depend on the time zone of the machine.
    /// </summary>
    private static readonly TimeZoneInfo DefaultTimeZone =
        TimeZoneInfo.CreateCustomTimeZone("ShadeKit+01:00", TimeSpan.FromHours(1), "UTC+01:00", "UTC+01:00");

    /// <summary>
    /// Runs <c>feature current</c> for the specified start directory.
    /// </summary>
    /// <param name="startDirectory">The directory <c>feature current</c> starts from.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<FeatureCurrentData>> CurrentAsync(string startDirectory)
    {
        var service = new FeatureCurrentService(new GitCliClient(), new FileSystem());

        return service.GetCurrentAsync(startDirectory, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Runs <c>feature set</c> with the specified request.
    /// </summary>
    /// <param name="request">The input of <c>feature set</c>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<FeatureSetData>> SetAsync(FeatureSetRequest request)
    {
        var service = new FeatureCurrentService(new GitCliClient(), new FileSystem());

        return service.SetAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Runs <c>feature list</c> with the specified request.
    /// </summary>
    /// <param name="request">The input of <c>feature list</c>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<FeatureListData>> ListAsync(FeatureListRequest request)
    {
        var service = new FeatureListService(new GitCliClient(), new FileSystem());

        return service.ListAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Runs <c>feature show</c> with the specified request.
    /// </summary>
    /// <param name="request">The input of <c>feature show</c>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<FeatureShowData>> ShowAsync(FeatureShowRequest request)
    {
        var service = new FeatureShowService(new GitCliClient(), new FileSystem());

        return service.ShowAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Runs <c>feature drop</c> with the specified request.
    /// </summary>
    /// <param name="request">
    /// The input of <c>feature drop</c>; it must be confirmed, because the confirmation prompt is a strict fake that
    /// fails the test when it is called.
    /// </param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<FeatureDropData>> DropAsync(FeatureDropRequest request)
    {
        var service = new FeatureDropService(new GitCliClient(), new FileSystem(),
            A.Fake<IConfirmationPrompt>(options => options.Strict()));

        return service.DropAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Runs <c>feature new</c> with the specified request.
    /// </summary>
    /// <param name="request">The input of <c>feature new</c>.</param>
    /// <param name="time">
    /// The clock to use, or <see langword="null" /> to use a clock that stands at 2026-11-29 14:15 in UTC+01:00.
    /// </param>
    /// <param name="issueReader">
    /// The GitHub issue reader to use, or <see langword="null" /> to use a strict fake that fails the test when it is
    /// called.
    /// </param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<FeatureNewData>> NewAsync(FeatureNewRequest request, FakeTimeProvider? time = null,
        IGitHubIssueReader? issueReader = null)
    {
        var service = new FeatureNewService(new GitCliClient(), new FileSystem(),
            issueReader ?? A.Fake<IGitHubIssueReader>(options => options.Strict()), time ?? CreateDefaultTime());

        return service.CreateAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Creates a GitHub issue reader that returns the specified issue for every URL.
    /// </summary>
    /// <param name="issue">The issue to return.</param>
    /// <returns>A fake whose <see cref="IGitHubIssueReader.ReadAsync" /> returns <paramref name="issue" />.</returns>
    public static IGitHubIssueReader IssueReaderReturning(GitHubIssue issue)
    {
        return IssueReaderWith(new IssueReadResult(issue, Error: null));
    }

    /// <summary>
    /// Creates a GitHub issue reader that fails with the specified error for every URL, as the <c>gh</c> reader does
    /// when <c>gh</c> is missing, not authenticated, or fails.
    /// </summary>
    /// <param name="error">The error to return.</param>
    /// <returns>A fake whose <see cref="IGitHubIssueReader.ReadAsync" /> returns <paramref name="error" />.</returns>
    public static IGitHubIssueReader IssueReaderFailing(ShadeKitError error)
    {
        return IssueReaderWith(new IssueReadResult(Issue: null, error));
    }

    private static IGitHubIssueReader IssueReaderWith(IssueReadResult result)
    {
        var reader = A.Fake<IGitHubIssueReader>();
        A.CallTo(() => reader.ReadAsync(A<GitHubIssueUrl>._, A<CancellationToken>._)).Returns(result);

        return reader;
    }

    private static FakeTimeProvider CreateDefaultTime()
    {
        var time = new FakeTimeProvider(DefaultUtcNow);
        time.SetLocalTimeZone(DefaultTimeZone);

        return time;
    }
}
