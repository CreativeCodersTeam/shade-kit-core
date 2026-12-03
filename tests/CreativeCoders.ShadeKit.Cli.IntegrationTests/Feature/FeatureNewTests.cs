using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.GitHub;
using CreativeCoders.ShadeKit.Core.Output;
using Microsoft.Extensions.Time.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Feature;

public class FeatureNewTests
{
    // FileSourceReader.MaxSize is internal to Core; 1 MiB is the limit of spec FR-9.
    private const int FileSourceReaderMaxSize = 1024 * 1024;

    private const string ExpectedTextFeatureJson = """
                                                   {
                                                     "schemaVersion": 1,
                                                     "id": "20261129-1415-export-customers-as-csv",
                                                     "title": "Export customers as CSV",
                                                     "profile": "feature",
                                                     "source": {
                                                       "kind": "text",
                                                       "value": null
                                                     },
                                                     "createdAt": "2026-11-29T14:15:00+01:00",
                                                     "createdBy": {
                                                       "name": "Jane Doe",
                                                       "email": "jane@example.com"
                                                     },
                                                     "phase": "new",
                                                     "completedSteps": [],
                                                     "planApproved": false,
                                                     "history": []
                                                   }

                                                   """;

    private static readonly TimeZoneInfo PlusOneHour =
        TimeZoneInfo.CreateCustomTimeZone("ShadeKit+01:00", TimeSpan.FromHours(1), "UTC+01:00", "UTC+01:00");

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-1")]
    public async Task New_TextSource_CreatesFeatureFolderWithRequestAndFeatureJson()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 11, 29, 13, 15, 0, TimeSpan.Zero));
        time.SetLocalTimeZone(PlusOneHour);
        const string text = "Export customers as CSV\nwith all fields";

        // Act
        var envelope = await InProcessFeature.NewAsync(Request(repository, text), time);

        // Assert
        const string folder = ".shadekit/features/20261129-1415-export-customers-as-csv";
        envelope.Ok.Should().BeTrue();
        ShadeKitExitCodes.For(envelope.Error).Should().Be(0);
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be("20261129-1415-export-customers-as-csv");
        envelope.Data.Title.Should().Be("Export customers as CSV");
        envelope.Data.Profile.Should().Be("feature");
        envelope.Data.SourceKind.Should().Be(FeatureSourceKind.Text);
        envelope.Data.Path.Should().Be(folder);
        envelope.Data.Files.Should().Equal($"{folder}/request.md", $"{folder}/feature.json");
        envelope.Data.SuggestedBranch.Should().Be("feature/20261129-1415-export-customers-as-csv");
        (await repository.ReadBytesAsync($"{folder}/request.md"))
            .Should().Equal("Export customers as CSV\nwith all fields\n"u8.ToArray());
        (await repository.ReadBytesAsync($"{folder}/feature.json")).Should().Equal(
            System.Text.Encoding.UTF8.GetBytes(ExpectedTextFeatureJson));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-2")]
    public async Task New_MarkdownFile_CopiesFileAndUsesHeadingAsTitle()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        byte[] content = [0xEF, 0xBB, 0xBF, .. "# Login with SSO\r\n\r\nUsers sign in with their company account.\n"u8];
        Directory.CreateDirectory(repository.PathOf("docs"));
        await repository.WriteAsync("docs/req.md", content);

        // Act
        var envelope = await InProcessFeature.NewAsync(Request(repository, "docs/req.md"));

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Title.Should().Be("Login with SSO");
        envelope.Data.SourceKind.Should().Be(FeatureSourceKind.File);
        (await repository.ReadBytesAsync($"{envelope.Data.Path}/request.md")).Should().Equal(content);
        var feature = JsonNode.Parse(await repository.ReadBytesAsync($"{envelope.Data.Path}/feature.json"))!;
        feature["title"]!.GetValue<string>().Should().Be("Login with SSO");
        feature["source"]!["kind"]!.GetValue<string>().Should().Be("file");
        feature["source"]!["value"]!.GetValue<string>().Should().Be("docs/req.md");
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:AC-5")]
    [InlineData("https://example.com/x")]
    [InlineData("https://github.com/acme/shop/pull/7")]
    public async Task New_NonIssueUrl_FailsWithUnsupportedSourceAndWritesNothing(string source)
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        // Act & Assert
        await AssertFailsAndWritesNothingAsync(repository, source, ShadeKitCodes.UnsupportedSource);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:AC-6")]
    [InlineData("missing.md", ShadeKitCodes.SourceFileNotFound)]
    [InlineData("docs", ShadeKitCodes.SourceInvalid)]
    public async Task New_MissingFileOrDirectory_FailsWithSourceCodeAndWritesNothing(string source,
        string expectedCode)
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        Directory.CreateDirectory(repository.PathOf("docs"));
        await repository.WriteAsync("docs/notes.md", "# Notes\n");

        // Act & Assert
        await AssertFailsAndWritesNothingAsync(repository, source, expectedCode);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:AC-7")]
    [InlineData("big.md")]
    [InlineData("bad.md")]
    public async Task New_OversizedOrInvalidUtf8File_FailsWithSourceInvalidAndWritesNothing(string source)
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await repository.WriteAsync("big.md", Enumerable.Repeat((byte)'a', FileSourceReaderMaxSize + 1).ToArray());
        await repository.WriteAsync("bad.md", [0x23, 0x20, 0xC3, 0x28, 0x0A]);

        // Act & Assert
        await AssertFailsAndWritesNothingAsync(repository, source, ShadeKitCodes.SourceInvalid);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-12")]
    public async Task New_SameTitleInSameMinute_FailsWithFeatureExists()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, "20261129-1415-csv-export");
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 11, 29, 13, 15, 59, TimeSpan.Zero));
        time.SetLocalTimeZone(PlusOneHour);
        var before = SnapshotWorkTree(repository);

        // Act
        var envelope = await InProcessFeature.NewAsync(Request(repository, "CSV export\nfor all customers"), time);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.FeatureExists);
        envelope.Error.Message.Should().Contain("20261129-1415-csv-export");
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Failure);
        AssertUnchanged(before, SnapshotWorkTree(repository));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-13")]
    public async Task New_UserEmailMissing_FailsWithGitUserMissingAndWritesNothing()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        // An empty local value hides any global user.email and counts as missing
        // (spec cli-feature-commands FR-19, decision P-12).
        await repository.RunGitAsync("config", "--local", "user.email", "");
        var before = SnapshotWorkTree(repository);

        // Act
        var envelope = await InProcessFeature.NewAsync(Request(repository, "Export customers as CSV"));

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitUserMissing);
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Failure);
        AssertUnchanged(before, SnapshotWorkTree(repository));
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:AC-15")]
    [InlineData("{ \"schemaVersion\": 1, \"defaultProfile\": \"bugfix\" }\n", null, "bugfix", null)]
    [InlineData(null, "quick", null, ShadeKitCodes.UsageError)]
    [InlineData("{ \"schemaVersion\": 1, \"defaultProfile\": \"quick\" }\n", null, null, ShadeKitCodes.ConfigInvalid)]
    [InlineData("{ \"schemaVersion\": 1, ", null, null, ShadeKitCodes.ConfigInvalid)]
    [InlineData("{ \"schemaVersion\": 2 }\n", null, null, ShadeKitCodes.ConfigInvalid)]
    public async Task New_ProfileAndConfigVariants_UsesDefaultsOrFailsWithSpecifiedCode(string? config,
        string? profile, string? expectedProfile, string? expectedCode)
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        if (config is not null)
        {
            await repository.WriteAsync(".shadekit/config.json", config);
        }

        var before = SnapshotWorkTree(repository);
        var request = Request(repository, "Export customers as CSV") with { Profile = profile };

        // Act
        var envelope = await InProcessFeature.NewAsync(request);

        // Assert
        if (expectedCode is null)
        {
            envelope.Ok.Should().BeTrue();
            envelope.Data.Should().NotBeNull();
            envelope.Data.Profile.Should().Be(expectedProfile);
            var feature = JsonNode.Parse(await repository.ReadBytesAsync($"{envelope.Data.Path}/feature.json"))!;
            feature["profile"]!.GetValue<string>().Should().Be(expectedProfile);
            return;
        }

        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(expectedCode);
        ShadeKitExitCodes.For(envelope.Error).Should().Be(expectedCode == ShadeKitCodes.UsageError
            ? ShadeKitExitCodes.Usage
            : ShadeKitExitCodes.Failure);
        AssertUnchanged(before, SnapshotWorkTree(repository));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-15")]
    public async Task New_ConfigWithoutTrackers_UsesPrefixGh()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await repository.WriteAsync(".shadekit/config.json", "{ \"schemaVersion\": 1 }\n");
        var issue = new GitHubIssue("Login with SSO", "Body.\n", "https://github.com/acme/shop/issues/142", []);
        var request = Request(repository, "https://github.com/acme/shop/issues/142");

        // Act
        var envelope = await InProcessFeature.NewAsync(request,
            issueReader: InProcessFeature.IssueReaderReturning(issue));

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be("gh-142-login-with-sso");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-16")]
    public async Task New_OnMainBranch_BecomesCurrentThroughPointer()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        // Act
        var created = await InProcessFeature.NewAsync(Request(repository, "Export customers as CSV"));
        var current = await InProcessFeature.CurrentAsync(repository.Root);

        // Assert
        const string id = "20261129-1415-export-customers-as-csv";
        created.Ok.Should().BeTrue();
        created.Warnings.Should().BeEmpty();
        created.Data.Should().NotBeNull();
        created.Data.Current.Should().Be(new CurrentFeatureRef(id, ResolvedBy.Pointer));
        current.Ok.Should().BeTrue();
        current.Warnings.Should().BeEmpty();
        current.Data.Should().NotBeNull();
        current.Data.ResolvedBy.Should().Be(ResolvedBy.Pointer);
        current.Data.Feature.Should().Be(new FeatureSummary(id, "Export customers as CSV", "feature", "new"));
    }

    private static void AssertUnchanged(Dictionary<string, byte[]> before, Dictionary<string, byte[]> after)
    {
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    private static async Task AssertFailsAndWritesNothingAsync(TempGitRepository repository, string source,
        string expectedCode)
    {
        var before = SnapshotWorkTree(repository);

        var envelope = await InProcessFeature.NewAsync(Request(repository, source));

        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(expectedCode);
        var after = SnapshotWorkTree(repository);
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    private static FeatureNewRequest Request(TempGitRepository repository, string source)
    {
        return new FeatureNewRequest(repository.Root, source, Title: null, Slug: null, Profile: null);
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
