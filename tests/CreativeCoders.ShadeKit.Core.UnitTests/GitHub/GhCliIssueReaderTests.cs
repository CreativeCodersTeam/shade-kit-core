using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.GitHub;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

namespace CreativeCoders.ShadeKit.Core.UnitTests.GitHub;

public class GhCliIssueReaderTests
{
    private const string Gh = "gh";

    private const string IssueUrl = "https://github.com/acme/shop/issues/142";

    private static readonly string[] AuthStatusArguments = ["auth", "status", "--hostname", "github.com"];

    private static readonly string[] IssueViewArguments = ["issue", "view", IssueUrl, "--json", "title,body,comments,url"];

    private static readonly GitHubIssueUrl Url = new GitHubIssueUrl("acme", "shop", 142);

    // The shape of "gh issue view --json title,body,comments,url", including fields the reader ignores.
    private const string IssueJson =
        """
        {
          "body": "Users want to log in with SSO.\r\nSee the spec.",
          "comments": [
            {
              "id": "IC_1",
              "author": { "login": "octocat" },
              "authorAssociation": "MEMBER",
              "body": "Which provider?",
              "createdAt": "2026-11-20T09:12:00Z",
              "includesCreatedEdit": false,
              "isMinimized": false,
              "minimizedReason": "",
              "reactionGroups": [],
              "url": "https://github.com/acme/shop/issues/142#issuecomment-1",
              "viewerDidAuthor": false
            },
            {
              "id": "IC_2",
              "author": { "login": "hubot" },
              "authorAssociation": "NONE",
              "body": "Azure AD.",
              "createdAt": "2026-11-21T10:00:00Z",
              "includesCreatedEdit": true,
              "isMinimized": false,
              "minimizedReason": "",
              "reactionGroups": [],
              "url": "https://github.com/acme/shop/issues/142#issuecomment-2",
              "viewerDidAuthor": false
            }
          ],
          "title": "Login with SSO",
          "url": "https://github.com/acme/shop/issues/142"
        }
        """;

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-6")]
    public async Task ReadAsync_AuthenticatedGh_RunsSpecifiedCommandsAndParsesJson()
    {
        // Arrange
        var runner = new FakeCommandRunner()
            .Returns(Gh, AuthStatusArguments, 0, standardError: "Logged in to github.com")
            .Returns(Gh, IssueViewArguments, 0, IssueJson);
        var sut = new GhCliIssueReader(runner, Gh);

        // Act
        var result = await sut.ReadAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        result.Error.Should().BeNull();
        result.Issue.Should().BeEquivalentTo(new GitHubIssue("Login with SSO",
            "Users want to log in with SSO.\r\nSee the spec.", IssueUrl,
            [
                new GitHubIssueComment("octocat", "2026-11-20T09:12:00Z", "Which provider?"),
                new GitHubIssueComment("hubot", "2026-11-21T10:00:00Z", "Azure AD.")
            ]), options => options.WithStrictOrdering());
        runner.Calls.Should().BeEquivalentTo(
            [
                new FakeCommandRunner.RecordedCall(Gh, AuthStatusArguments),
                new FakeCommandRunner.RecordedCall(Gh, IssueViewArguments)
            ], options => options.WithStrictOrdering());
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-10")]
    [InlineData("missing", ShadeKitCodes.GhNotFound, "'gh'")]
    [InlineData("not-authenticated", ShadeKitCodes.GhAuthRequired, "gh auth login")]
    [InlineData("issue-view-fails", ShadeKitCodes.IssueReadFailed, "GraphQL: Could not resolve to an issue")]
    public async Task ReadAsync_GhFailures_MapToSpecifiedCodes(string scenario, string expectedCode,
        string expectedMessagePart)
    {
        // Arrange
        var runner = scenario switch
        {
            "missing" => new FakeCommandRunner().Missing(Gh),
            "not-authenticated" => new FakeCommandRunner()
                .Returns(Gh, AuthStatusArguments, 1, standardError: "You are not logged into any GitHub hosts."),
            _ => new FakeCommandRunner()
                .Returns(Gh, AuthStatusArguments, 0)
                .Returns(Gh, IssueViewArguments, 1,
                    standardError: "GraphQL: Could not resolve to an issue or pull request with the number of 142.\n")
        };
        var sut = new GhCliIssueReader(runner, Gh);

        // Act
        var result = await sut.ReadAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        result.Issue.Should().BeNull();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(expectedCode);
        result.Error.Message.Should().Contain(expectedMessagePart);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-10")]
    public async Task ReadAsync_NotAuthenticated_DoesNotRunIssueView()
    {
        // Arrange
        var runner = new FakeCommandRunner().Returns(Gh, AuthStatusArguments, 4);
        var sut = new GhCliIssueReader(runner, Gh);

        // Act
        var result = await sut.ReadAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        result.Error!.Code.Should().Be(ShadeKitCodes.GhAuthRequired);
        runner.Calls.Should().ContainSingle();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-10")]
    public async Task ReadAsync_IssueViewFailsWithoutErrorOutput_ReturnsIssueReadFailedWithExitCode()
    {
        // Arrange
        var runner = new FakeCommandRunner()
            .Returns(Gh, AuthStatusArguments, 0)
            .Returns(Gh, IssueViewArguments, 2, "partial output");
        var sut = new GhCliIssueReader(runner, Gh);

        // Act
        var result = await sut.ReadAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        result.Issue.Should().BeNull();
        result.Error!.Code.Should().Be(ShadeKitCodes.IssueReadFailed);
        result.Error.Message.Should().Contain(IssueUrl).And.Contain("exit code 2");
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-10")]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{ "body": "b", "comments": [], "url": "u" }""")]
    [InlineData("""{ "title": 1, "body": "b", "comments": [], "url": "u" }""")]
    [InlineData("""{ "title": "t", "body": null, "comments": [], "url": "u" }""")]
    [InlineData("""{ "title": "t", "body": "b", "url": "u" }""")]
    [InlineData("""{ "title": "t", "body": "b", "comments": {}, "url": "u" }""")]
    [InlineData("""{ "title": "t", "body": "b", "comments": [], "url": null }""")]
    [InlineData("""{ "title": "t", "body": "b", "comments": [1], "url": "u" }""")]
    [InlineData("""{ "title": "t", "body": "b", "comments": [{ "author": null, "body": "c", "createdAt": "d" }], "url": "u" }""")]
    [InlineData("""{ "title": "t", "body": "b", "comments": [{ "author": {}, "body": "c", "createdAt": "d" }], "url": "u" }""")]
    [InlineData("""{ "title": "t", "body": "b", "comments": [{ "author": { "login": "a" }, "createdAt": "d" }], "url": "u" }""")]
    [InlineData("""{ "title": "t", "body": "b", "comments": [{ "author": { "login": "a" }, "body": "c" }], "url": "u" }""")]
    [InlineData("""{ "title": "\ud800", "body": "b", "comments": [], "url": "u" }""")]
    [InlineData("""{ "title": "t", "body": "b", "comments": [{ "author": { "login": "a" }, "body": "\udc00", "createdAt": "d" }], "url": "u" }""")]
    public async Task ReadAsync_MalformedIssueJson_ReturnsIssueReadFailed(string output)
    {
        // Arrange
        var runner = new FakeCommandRunner()
            .Returns(Gh, AuthStatusArguments, 0)
            .Returns(Gh, IssueViewArguments, 0, output);
        var sut = new GhCliIssueReader(runner, Gh);

        // Act
        var result = await sut.ReadAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        result.Issue.Should().BeNull();
        result.Error!.Code.Should().Be(ShadeKitCodes.IssueReadFailed);
        result.Error.Message.Should().Contain(IssueUrl);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-10")]
    public async Task ReadAsync_IssueWithoutComments_ReturnsEmptyCommentList()
    {
        // Arrange
        var runner = new FakeCommandRunner()
            .Returns(Gh, AuthStatusArguments, 0)
            .Returns(Gh, IssueViewArguments, 0,
                """{ "title": "Closed one", "body": "", "comments": [], "url": "https://github.com/acme/shop/issues/142" }""");
        var sut = new GhCliIssueReader(runner, Gh);

        // Act
        var result = await sut.ReadAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        result.Error.Should().BeNull();
        result.Issue.Should().BeEquivalentTo(new GitHubIssue("Closed one", "", IssueUrl, []));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-6")]
    public async Task ReadAsync_OutputWithTrailingLineFeed_ParsesIssue()
    {
        // Arrange
        var runner = new FakeCommandRunner()
            .Returns(Gh, AuthStatusArguments, 0)
            .Returns(Gh, IssueViewArguments, 0, IssueJson + "\n");
        var sut = new GhCliIssueReader(runner, Gh);

        // Act
        var result = await sut.ReadAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        result.Error.Should().BeNull();
        result.Issue!.Comments.Should().HaveCount(2);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-10")]
    public async Task ReadAsync_IssueViewFailsWithWhiteSpaceErrorOutput_EndsMessageWithExitCode()
    {
        // Arrange
        var runner = new FakeCommandRunner()
            .Returns(Gh, AuthStatusArguments, 0)
            .Returns(Gh, IssueViewArguments, 1, standardError: "  \n");
        var sut = new GhCliIssueReader(runner, Gh);

        // Act
        var result = await sut.ReadAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        result.Error!.Code.Should().Be(ShadeKitCodes.IssueReadFailed);
        result.Error.Message.Should().EndWith("(exit code 1).");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-10")]
    public async Task ReadAsync_CustomExecutable_RunsItAndNamesItWhenMissing()
    {
        // Arrange
        const string executable = "/opt/tools/gh";
        var runner = new FakeCommandRunner()
            .Returns(executable, AuthStatusArguments, 0)
            .Returns(executable, IssueViewArguments, 0, IssueJson);
        var missingRunner = new FakeCommandRunner().Missing(executable);

        // Act
        var result = await new GhCliIssueReader(runner, executable)
            .ReadAsync(Url, TestContext.Current.CancellationToken);
        var missingResult = await new GhCliIssueReader(missingRunner, executable)
            .ReadAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        result.Error.Should().BeNull();
        runner.Calls.Should().OnlyContain(call => call.Executable == executable).And.HaveCount(2);
        missingResult.Error!.Code.Should().Be(ShadeKitCodes.GhNotFound);
        missingResult.Error.Message.Should().Contain(executable);
    }

    [Fact]
    public async Task ReadAsync_RunnerThrowsOtherException_PropagatesException()
    {
        // Arrange
        var sut = new GhCliIssueReader(new FakeCommandRunner(), Gh);

        // Act
        var act = () => sut.ReadAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public void Constructor_NullRunner_ThrowsArgumentNullException()
    {
        // Act
        var act = () => new GhCliIssueReader(null!, Gh);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("runner");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_NullOrWhiteSpaceExecutable_ThrowsArgumentException(string? ghExecutable)
    {
        // Act
        var act = () => new GhCliIssueReader(new FakeCommandRunner(), ghExecutable!);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName(nameof(ghExecutable));
    }

    [Fact]
    public async Task ReadAsync_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();
        var sut = new GhCliIssueReader(new FakeCommandRunner(), Gh);

        // Act
        var act = () => sut.ReadAsync(Url, cancellationTokenSource.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task ReadAsync_NullUrl_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new GhCliIssueReader(new FakeCommandRunner(), Gh);

        // Act
        var act = () => sut.ReadAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("url");
    }
}
