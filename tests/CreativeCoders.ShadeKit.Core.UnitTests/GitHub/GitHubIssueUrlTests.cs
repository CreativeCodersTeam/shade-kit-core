using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.GitHub;

namespace CreativeCoders.ShadeKit.Core.UnitTests.GitHub;

public class GitHubIssueUrlTests
{
    private const string Canonical = "https://github.com/acme/shop/issues/142";

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-8")]
    [InlineData("https://github.com/acme/shop/issues/142", Canonical)]
    [InlineData("https://GitHub.COM/acme/shop/issues/142", Canonical)]
    [InlineData("HTTPS://github.com/acme/shop/issues/142", Canonical)]
    [InlineData("https://github.com/acme/shop/issues/142/", Canonical)]
    [InlineData("https://github.com/acme/shop/issues/142?foo=bar", Canonical)]
    [InlineData("https://github.com/acme/shop/issues/142#issuecomment-1", Canonical)]
    [InlineData("https://github.com/acme/shop/issues/142/?a=1#b", Canonical)]
    [InlineData("https://github.com/Acme-Corp/shop.web_v2/issues/7", "https://github.com/Acme-Corp/shop.web_v2/issues/7")]
    [InlineData("http://github.com/acme/shop/issues/142", null)]
    [InlineData("https://github.com/acme/shop/pull/7", null)]
    [InlineData("https://example.com/x", null)]
    [InlineData("https://gitlab.com/acme/shop/issues/142", null)]
    [InlineData("https://www.github.com/acme/shop/issues/142", null)]
    [InlineData("https://github.com.example.com/acme/shop/issues/142", null)]
    [InlineData("https://user@github.com/acme/shop/issues/142", null)]
    [InlineData("https://github.com:443/acme/shop/issues/142", null)]
    [InlineData("https://github.com/acme/shop/issues/142/comments", null)]
    [InlineData("https://github.com/acme/shop/Issues/142", null)]
    [InlineData("https://github.com/acme/issues/142", null)]
    [InlineData("https://github.com/acme/../issues/142", null)]
    [InlineData("https://github.com/acme/shop/issues/", null)]
    [InlineData("https://github.com/acme/shop/issues/0", null)]
    [InlineData("https://github.com/acme/shop/issues/0142", null)]
    [InlineData("https://github.com/acme/shop/issues/-1", null)]
    [InlineData("https://github.com/acme/shop/issues/abc", null)]
    [InlineData("https://github.com/acme/shop/issues/2147483647", "https://github.com/acme/shop/issues/2147483647")]
    [InlineData("https://github.com/acme/shop/issues/2147483648", null)]
    [InlineData("https://github.com/acme/shop/issues/99999999999", null)]
    [InlineData("https://github.com/-acme/shop/issues/142", null)]
    [InlineData("https://github.com/ac.me/shop/issues/142", null)]
    [InlineData("https://github.com/ac_me/shop/issues/142", null)]
    [InlineData("https://github.com/acme/./issues/142", null)]
    [InlineData("https://github.com/acme/shop/issues/142\nmore", null)]
    [InlineData(" https://github.com/acme/shop/issues/142", null)]
    [InlineData("https://github.com/acme/shop/issues/142 ", null)]
    [InlineData("github.com/acme/shop/issues/142", null)]
    [InlineData("", null)]
    public void TryParse_Value_AcceptsOnlyGitHubIssueUrlsAndCanonicalizes(string value, string? expectedCanonical)
    {
        // Act
        var parsed = GitHubIssueUrl.TryParse(value, out var url);

        // Assert
        parsed.Should().Be(expectedCanonical is not null);
        (url?.Canonical).Should().Be(expectedCanonical);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-8")]
    public void TryParse_IssueUrl_SetsOwnerRepositoryAndNumber()
    {
        // Act
        var parsed = GitHubIssueUrl.TryParse("https://GITHUB.com/acme/shop/issues/142/?tab=x#issuecomment-1",
            out var url);

        // Assert
        parsed.Should().BeTrue();
        url.Should().Be(new GitHubIssueUrl("acme", "shop", 142));
    }

    [Fact]
    public void TryParse_Null_ReturnsFalse()
    {
        // Act
        var parsed = GitHubIssueUrl.TryParse(null!, out var url);

        // Assert
        parsed.Should().BeFalse();
        url.Should().BeNull();
    }
}
