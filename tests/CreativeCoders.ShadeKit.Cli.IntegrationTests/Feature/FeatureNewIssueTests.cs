using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.GitHub;
using CreativeCoders.ShadeKit.Core.Output;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Feature;

public class FeatureNewIssueTests
{
    private const string IssueUrl = "https://github.com/acme/shop/issues/142";

    // spec §6.3 for the issue of CreateIssue.
    private const string ExpectedRequest = """
                                           # Login with SSO

                                           Source: https://github.com/acme/shop/issues/142

                                           Users sign in with their company account.

                                           ## Comments

                                           ### octocat — 2026-11-20T09:12:00Z

                                           Please support Azure AD.

                                           ### hubot — 2026-11-21T10:30:00Z

                                           Okta too, please.

                                           """;

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-4")]
    public async Task New_IssueUrl_RendersIssueAndUsesTrackerPrefix()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        var issueReader = InProcessFeature.IssueReaderReturning(CreateIssue());

        // Act
        var envelope = await InProcessFeature.NewAsync(Request(repository, IssueUrl), issueReader: issueReader);

        // Assert
        // Plan Change Log D-7: FR-16 turns the title "Login with SSO" into the slug "login-with-sso".
        const string id = "gh-142-login-with-sso";
        const string folder = $".shadekit/features/{id}";
        envelope.Ok.Should().BeTrue();
        ShadeKitExitCodes.For(envelope.Error).Should().Be(0);
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be(id);
        envelope.Data.Title.Should().Be("Login with SSO");
        envelope.Data.SourceKind.Should().Be(FeatureSourceKind.Issue);
        envelope.Data.Files.Should().Equal($"{folder}/request.md", $"{folder}/feature.json");
        envelope.Data.SuggestedBranch.Should().Be($"feature/{id}");
        (await repository.ReadTextAsync($"{folder}/request.md")).Should().Be(ExpectedRequest.ReplaceLineEndings("\n"));
        var feature = JsonNode.Parse(await repository.ReadBytesAsync($"{folder}/feature.json"))!;
        feature["id"]!.GetValue<string>().Should().Be(id);
        feature["title"]!.GetValue<string>().Should().Be("Login with SSO");
        feature["source"]!["kind"]!.GetValue<string>().Should().Be("issue");
        feature["source"]!["value"]!.GetValue<string>().Should().Be(IssueUrl);
        A.CallTo(() => issueReader.ReadAsync(new GitHubIssueUrl("acme", "shop", 142), A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:AC-8")]
    [InlineData(ShadeKitCodes.GhNotFound)]
    [InlineData(ShadeKitCodes.GhAuthRequired)]
    [InlineData(ShadeKitCodes.IssueReadFailed)]
    public async Task New_GhMissingUnauthenticatedOrFailing_FailsAndWritesNothing(string code)
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        var error = new ShadeKitError(code, $"gh failed with {code}.");
        var before = SnapshotWorkTree(repository);

        // Act
        var envelope = await InProcessFeature.NewAsync(Request(repository, IssueUrl),
            issueReader: InProcessFeature.IssueReaderFailing(error));

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(error);
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Failure);
        AssertUnchanged(before, SnapshotWorkTree(repository));
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:AC-10")]
    [InlineData("sso-login", "gh-142-sso-login")]
    [InlineData("SSO Login", null)]
    [InlineData("../x", null)]
    public async Task New_SlugOption_UsesValidSlugOrFailsWithUsageError(string slug, string? expectedId)
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        var before = SnapshotWorkTree(repository);
        var request = Request(repository, IssueUrl) with { Slug = slug };

        // Act
        var envelope = await InProcessFeature.NewAsync(request,
            issueReader: InProcessFeature.IssueReaderReturning(CreateIssue()));

        // Assert
        if (expectedId is not null)
        {
            envelope.Ok.Should().BeTrue();
            envelope.Data.Should().NotBeNull();
            envelope.Data.Id.Should().Be(expectedId);
            Directory.Exists(repository.PathOf($".shadekit/features/{expectedId}")).Should().BeTrue();
            return;
        }

        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.UsageError);
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Usage);
        AssertUnchanged(before, SnapshotWorkTree(repository));
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:AC-11")]
    [InlineData(IssueUrl, null, null)]
    [InlineData(IssueUrl, "single-sign-on", null)]
    [InlineData("https://github.com/ACME/shop/issues/142", null, null)]
    [InlineData("https://github.com/acme/other/issues/142", "other-login", "gh-142-other-login")]
    public async Task New_SameIssueUrlAgain_FailsWithFeatureExistsUnlessOtherRepository(string source, string? slug,
        string? expectedId)
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        var issueReader = InProcessFeature.IssueReaderReturning(CreateIssue());
        var existing = await InProcessFeature.NewAsync(Request(repository, IssueUrl) with { Slug = "sso" },
            issueReader: issueReader);
        var before = SnapshotWorkTree(repository);

        // Act
        var envelope = await InProcessFeature.NewAsync(Request(repository, source) with { Slug = slug },
            issueReader: issueReader);

        // Assert
        existing.Ok.Should().BeTrue();
        existing.Data.Should().NotBeNull();
        existing.Data.Id.Should().Be("gh-142-sso");

        if (expectedId is not null)
        {
            envelope.Ok.Should().BeTrue();
            envelope.Data.Should().NotBeNull();
            envelope.Data.Id.Should().Be(expectedId);
            var feature = JsonNode.Parse(await repository.ReadBytesAsync($"{envelope.Data.Path}/feature.json"))!;
            feature["source"]!["value"]!.GetValue<string>().Should().Be(source);
            return;
        }

        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.FeatureExists);
        envelope.Error.Message.Should().Contain("'gh-142-sso'");
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Failure);
        AssertUnchanged(before, SnapshotWorkTree(repository));
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:AC-30")]
    [InlineData("https://github.com/acme/shop/issues/142#issuecomment-1", null)]
    [InlineData("http://github.com/acme/shop/issues/142", ShadeKitCodes.UnsupportedSource)]
    public async Task New_IssueUrlWithFragmentOrHttp_StoresCanonicalUrlOrFails(string source, string? expectedCode)
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        var before = SnapshotWorkTree(repository);
        // A strict fake: an unsupported URL must fail before the issue is read.
        var issueReader = expectedCode is null
            ? InProcessFeature.IssueReaderReturning(CreateIssue())
            : A.Fake<IGitHubIssueReader>(options => options.Strict());

        // Act
        var envelope = await InProcessFeature.NewAsync(Request(repository, source), issueReader: issueReader);

        // Assert
        if (expectedCode is null)
        {
            envelope.Ok.Should().BeTrue();
            envelope.Data.Should().NotBeNull();
            var feature = JsonNode.Parse(await repository.ReadBytesAsync($"{envelope.Data.Path}/feature.json"))!;
            feature["source"]!["value"]!.GetValue<string>().Should().Be(IssueUrl);
            (await repository.ReadTextAsync($"{envelope.Data.Path}/request.md"))
                .Should().Contain($"Source: {IssueUrl}\n");
            return;
        }

        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(expectedCode);
        AssertUnchanged(before, SnapshotWorkTree(repository));
    }

    private static GitHubIssue CreateIssue()
    {
        return new GitHubIssue("Login with SSO", "Users sign in with their company account.", IssueUrl,
        [
            new GitHubIssueComment("octocat", "2026-11-20T09:12:00Z", "Please support Azure AD."),
            new GitHubIssueComment("hubot", "2026-11-21T10:30:00Z", "Okta too, please.\n")
        ]);
    }

    private static FeatureNewRequest Request(TempGitRepository repository, string source)
    {
        return new FeatureNewRequest(repository.Root, source, Title: null, Slug: null, Profile: null);
    }

    private static void AssertUnchanged(Dictionary<string, byte[]> before, Dictionary<string, byte[]> after)
    {
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    private static Dictionary<string, byte[]> SnapshotWorkTree(TempGitRepository repository)
    {
        var gitDirectory = Path.Combine(repository.Root, ".git") + Path.DirectorySeparatorChar;

        return Directory.EnumerateFileSystemEntries(repository.Root, "*", SearchOption.AllDirectories)
            .Where(path => !path.StartsWith(gitDirectory, StringComparison.Ordinal))
            .ToDictionary(
                path => Path.GetRelativePath(repository.Root, path),
                path => File.Exists(path) ? File.ReadAllBytes(path) : [],
                StringComparer.Ordinal);
    }
}
