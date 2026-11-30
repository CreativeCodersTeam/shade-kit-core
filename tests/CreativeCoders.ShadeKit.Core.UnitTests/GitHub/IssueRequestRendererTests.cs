using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.GitHub;

namespace CreativeCoders.ShadeKit.Core.UnitTests.GitHub;

public class IssueRequestRendererTests
{
    private const string IssueUrl = "https://github.com/acme/shop/issues/142";

    private static readonly GitHubIssueUrl Url = new GitHubIssueUrl("acme", "shop", 142);

    private static readonly UTF8Encoding Utf8WithoutBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-3")]
    public void Render_IssueWithoutComments_MatchesSpecifiedFormatExactly()
    {
        // Arrange
        var issue = new GitHubIssue("Login with SSO", "Users want to log in with SSO.", IssueUrl, []);

        // Act
        var content = IssueRequestRenderer.Render(issue, Url);

        // Assert
        content.Should().Equal(Utf8WithoutBom.GetBytes(
            "# Login with SSO\n" +
            "\n" +
            "Source: https://github.com/acme/shop/issues/142\n" +
            "\n" +
            "Users want to log in with SSO.\n"));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-13")]
    [Trait("Requirement", "cli-feature-commands:IF-3")]
    public void Render_IssueWithComments_WritesTitleSourceBodyAndCommentsInOrder()
    {
        // Arrange
        var issue = new GitHubIssue("Login with SSO", "We need SSO.\r\nFor Größe & <all>.\n",
            "https://github.com/Acme/Shop/issues/142",
            [
                new GitHubIssueComment("octocat", "2026-11-20T09:12:00Z", "Which provider?"),
                new GitHubIssueComment("hubot", "2026-11-21T10:00:00Z", "Azure AD.\n\nMaybe Okta.")
            ]);

        // Act
        var content = IssueRequestRenderer.Render(issue, Url);

        // Assert
        content.Should().Equal(Utf8WithoutBom.GetBytes(
            "# Login with SSO\n" +
            "\n" +
            "Source: https://github.com/acme/shop/issues/142\n" +
            "\n" +
            "We need SSO.\r\nFor Größe & <all>.\n" +
            "\n" +
            "## Comments\n" +
            "\n" +
            "### octocat — 2026-11-20T09:12:00Z\n" +
            "\n" +
            "Which provider?\n" +
            "\n" +
            "### hubot — 2026-11-21T10:00:00Z\n" +
            "\n" +
            "Azure AD.\n\nMaybe Okta.\n"));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-13")]
    public void Render_EmptyBodies_LeavesOutTheirBlocks()
    {
        // Arrange
        var issue = new GitHubIssue("Login with SSO", "", IssueUrl,
            [new GitHubIssueComment("octocat", "2026-11-20T09:12:00Z", "")]);

        // Act
        var content = IssueRequestRenderer.Render(issue, Url);

        // Assert
        content.Should().Equal(Utf8WithoutBom.GetBytes(
            "# Login with SSO\n" +
            "\n" +
            "Source: https://github.com/acme/shop/issues/142\n" +
            "\n" +
            "## Comments\n" +
            "\n" +
            "### octocat — 2026-11-20T09:12:00Z\n"));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-3")]
    public void Render_BodyEndingWithCarriageReturnLineFeed_KeepsBodyAndAddsNoLineBreak()
    {
        // Arrange
        var issue = new GitHubIssue("T", "Line one\r\nLine two\r\n", IssueUrl, []);

        // Act
        var content = IssueRequestRenderer.Render(issue, Url);

        // Assert
        content.Should().Equal(Utf8WithoutBom.GetBytes(
            "# T\n\nSource: https://github.com/acme/shop/issues/142\n\nLine one\r\nLine two\r\n"));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-3")]
    public void Render_BodyEndingWithCarriageReturn_AppendsLineFeed()
    {
        // Arrange
        var issue = new GitHubIssue("T", "Text\r", IssueUrl, []);

        // Act
        var content = IssueRequestRenderer.Render(issue, Url);

        // Assert
        content.Should().Equal(Utf8WithoutBom.GetBytes(
            "# T\n\nSource: https://github.com/acme/shop/issues/142\n\nText\r\n"));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-13")]
    public void Render_EmptyCommentBodyBetweenComments_LeavesOutOnlyThatBody()
    {
        // Arrange
        var issue = new GitHubIssue("T", "B", IssueUrl,
            [
                new GitHubIssueComment("a", "t1", "First"),
                new GitHubIssueComment("b", "t2", ""),
                new GitHubIssueComment("c", "t3", "Third")
            ]);

        // Act
        var content = IssueRequestRenderer.Render(issue, Url);

        // Assert
        content.Should().Equal(Utf8WithoutBom.GetBytes(
            "# T\n\nSource: https://github.com/acme/shop/issues/142\n\nB\n\n## Comments\n\n" +
            "### a \u2014 t1\n\nFirst\n\n### b \u2014 t2\n\n### c \u2014 t3\n\nThird\n"));
    }

    [Fact]
    public void Render_UnpairedSurrogate_ThrowsEncoderFallbackException()
    {
        // Arrange
        var issue = new GitHubIssue("T", "\ud800", IssueUrl, []);

        // Act
        var act = () => IssueRequestRenderer.Render(issue, Url);

        // Assert
        act.Should().Throw<EncoderFallbackException>();
    }

    [Fact]
    public void Render_NullIssue_ThrowsArgumentNullException()
    {
        // Act
        var act = () => IssueRequestRenderer.Render(null!, Url);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("issue");
    }

    [Fact]
    public void Render_NullUrl_ThrowsArgumentNullException()
    {
        // Arrange
        var issue = new GitHubIssue("T", "B", IssueUrl, []);

        // Act
        var act = () => IssueRequestRenderer.Render(issue, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("url");
    }
}
