using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.GitHub;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;
using Microsoft.Extensions.Time.Testing;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureNewServiceTests
{
    private const string Initialized = "initialized";

    private const string NotInitialized = "not-initialized";

    private const string InvalidConfig = "invalid-config";

    // The ID of the feature that "Export customers" gives at the clock of CreateTime.
    private const string NewId = "20261129-1415-export-customers";

    private const string PointerFile = ".shadekit/features/current-feature.json";

    private const string IssueUrl = "https://github.com/acme/shop/issues/142";

    private static readonly GitHubIssue Issue = new GitHubIssue("Login with SSO", "Users sign in with SSO.\n",
        IssueUrl, [new GitHubIssueComment("octocat", "2026-11-20T09:12:00Z", "Please add Azure AD.\n")]);

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src");

    private static readonly TimeZoneInfo PlusOneHour =
        TimeZoneInfo.CreateCustomTimeZone("ShadeKit+01:00", TimeSpan.FromHours(1), "UTC+01:00", "UTC+01:00");

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-21")]
    [InlineData(NotInitialized, "Export customers", null, ShadeKitCodes.NotInitialized)]
    [InlineData(InvalidConfig, "Export customers", null, ShadeKitCodes.ConfigInvalid)]
    [InlineData(NotInitialized, IssueUrl, null, ShadeKitCodes.NotInitialized)]
    [InlineData(InvalidConfig, IssueUrl, null, ShadeKitCodes.ConfigInvalid)]
    [InlineData(Initialized, "", null, ShadeKitCodes.UsageError)]
    [InlineData(Initialized, " \t ", null, ShadeKitCodes.UsageError)]
    [InlineData(Initialized, "https://example.com/x", null, ShadeKitCodes.UnsupportedSource)]
    [InlineData(Initialized, "http://github.com/acme/shop/issues/142", null, ShadeKitCodes.UnsupportedSource)]
    [InlineData(Initialized, "missing.md", null, ShadeKitCodes.SourceFileNotFound)]
    [InlineData(Initialized, "docs", null, ShadeKitCodes.SourceInvalid)]
    [InlineData(Initialized, "big.md", null, ShadeKitCodes.SourceInvalid)]
    [InlineData(Initialized, "bad.md", null, ShadeKitCodes.SourceInvalid)]
    [InlineData(Initialized, "Export customers", "", ShadeKitCodes.UsageError)]
    [InlineData(Initialized, "Export customers", "  ", ShadeKitCodes.UsageError)]
    public async Task CreateAsync_AnyCheckFails_LeavesFileSystemUnchanged(string state, string source, string? title,
        string expectedCode)
    {
        // Arrange
        var fileSystem = CreateRepository(state);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request(source, title), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(expectedCode);
        var after = FileSystemSnapshot.Capture(fileSystem);
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    [Theory]
    [InlineData("Export customers\nwith all fields", null, "Export customers")]
    [InlineData("Export customers\nwith all fields", "  Import orders  ", "Import orders")]
    [InlineData("guide.md", "Import orders", "Import orders")]
    [InlineData("guide.md", null, "Guide to SSO")]
    [InlineData("empty.md", null, "empty")]
    public async Task CreateAsync_TitleOptionOrSource_UsesTrimmedOptionBeforeDerivedTitle(string source,
        string? title, string expectedTitle)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request(source, title), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Title.Should().Be(expectedTitle);
    }

    [Fact]
    public async Task CreateAsync_TitleOptionLongerThanLimit_CutsTitleToLimit()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem);
        var title = new string('a', FeatureTitles.MaxLength + 5);

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        envelope.Data.Title.Should().Be(new string('a', FeatureTitles.MaxLength));
    }

    [Theory]
    [InlineData("", "--title must not be empty or white space.")]
    [InlineData(" \t ", "--title must not be empty or white space.")]
    public async Task CreateAsync_EmptyTitleOption_FailsWithUsageError(string title, string expectedMessage)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title), TestContext.Current.CancellationToken);

        // Assert
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.UsageError, expectedMessage));
    }

    [Fact]
    public async Task CreateAsync_TextSource_WritesFeatureAndReturnsData()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers\nwith all fields", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        const string id = "20261129-1415-export-customers";
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().BeEquivalentTo(new FeatureNewData(id, "Export customers", "feature",
            FeatureSourceKind.Text, $".shadekit/features/{id}",
            [$".shadekit/features/{id}/request.md", $".shadekit/features/{id}/feature.json"], $"feature/{id}",
            new CurrentFeatureRef(id, ResolvedBy.Pointer)));
        fileSystem.GetFile(FullPath($".shadekit/features/{id}/request.md")).TextContents
            .Should().Be("Export customers\nwith all fields\n");
        fileSystem.GetFile(FullPath($".shadekit/features/{id}/feature.json")).TextContents
            .Should().Contain("\"createdAt\": \"2026-11-29T14:15:42+01:00\"")
            .And.Contain("\"name\": \"Test User\"");
    }

    [Fact]
    public async Task CreateAsync_FileSource_CopiesBytesAndStoresPathAsGiven()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request("guide.md", title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        envelope.Data.SourceKind.Should().Be(FeatureSourceKind.File);
        fileSystem.GetFile(FullPath($".shadekit/features/{envelope.Data.Id}/request.md")).Contents
            .Should().Equal(fileSystem.GetFile(Path.Combine(StartDirectory, "guide.md")).Contents);
        fileSystem.GetFile(FullPath($".shadekit/features/{envelope.Data.Id}/feature.json")).TextContents
            .Should().Contain("\"source\": {\n    \"kind\": \"file\",\n    \"value\": \"guide.md\"\n  }");
    }

    [Fact]
    public async Task CreateAsync_NoProfileOption_UsesDefaultProfileOfConfig()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        fileSystem.AddFile(FullPath(".shadekit/config.json"),
            new MockFileData("{ \"schemaVersion\": 1, \"defaultProfile\": \"bugfix\" }\n"));
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        envelope.Data.Profile.Should().Be("bugfix");
    }

    [Fact]
    public async Task CreateAsync_IssueSource_WritesRenderedRequestAndCanonicalSource()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var issueReader = FakeIssueReader.Returns(Issue);
        var sut = CreateService(fileSystem, issueReader);

        // Act
        var envelope = await sut.CreateAsync(Request($"{IssueUrl}#issuecomment-1", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        const string id = "gh-142-login-with-sso";
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().BeEquivalentTo(new FeatureNewData(id, "Login with SSO", "feature",
            FeatureSourceKind.Issue, $".shadekit/features/{id}",
            [$".shadekit/features/{id}/request.md", $".shadekit/features/{id}/feature.json"], $"feature/{id}",
            new CurrentFeatureRef(id, ResolvedBy.Pointer)));
        var url = new GitHubIssueUrl("acme", "shop", 142);
        A.CallTo(() => issueReader.ReadAsync(url, TestContext.Current.CancellationToken))
            .MustHaveHappenedOnceExactly();
        fileSystem.GetFile(FullPath($".shadekit/features/{id}/request.md")).Contents
            .Should().Equal(IssueRequestRenderer.Render(Issue, url));
        fileSystem.GetFile(FullPath($".shadekit/features/{id}/feature.json")).TextContents
            .Should().Contain($"\"source\": {{\n    \"kind\": \"issue\",\n    \"value\": \"{IssueUrl}\"\n  }}");
    }

    [Theory]
    [InlineData("https://GITHUB.COM/acme/shop/issues/142/")]
    [InlineData("https://github.com/acme/shop/issues/142?tab=comments")]
    [InlineData("HTTPS://github.com/acme/shop/issues/142/#issuecomment-1")]
    public async Task CreateAsync_IssueUrlVariant_StoresCanonicalUrl(string source)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem, FakeIssueReader.Returns(Issue));

        // Act
        var envelope = await sut.CreateAsync(Request(source, title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        var folder = $".shadekit/features/{envelope.Data.Id}";
        fileSystem.GetFile(FullPath($"{folder}/feature.json")).TextContents
            .Should().Contain($"\"value\": \"{IssueUrl}\"");
        fileSystem.GetFile(FullPath($"{folder}/request.md")).TextContents.Should().Contain($"\nSource: {IssueUrl}\n");
    }

    [Fact]
    public async Task CreateAsync_ReaderReportsOtherIssueUrl_UsesCanonicalRequestedUrl()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var movedIssue = Issue with { Url = "https://github.com/acme/new-shop/issues/7" };
        var sut = CreateService(fileSystem, FakeIssueReader.Returns(movedIssue));

        // Act
        var envelope = await sut.CreateAsync(Request(IssueUrl, title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be("gh-142-login-with-sso");
        var folder = $".shadekit/features/{envelope.Data.Id}";
        fileSystem.GetFile(FullPath($"{folder}/feature.json")).TextContents
            .Should().Contain($"\"value\": \"{IssueUrl}\"");
        fileSystem.GetFile(FullPath($"{folder}/request.md")).TextContents.Should().Contain($"\nSource: {IssueUrl}\n")
            .And.NotContain("new-shop");
    }

    [Fact]
    public async Task CreateAsync_IssueReaderFailsAndTitleOptionEmpty_ReportsReaderError()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var error = new ShadeKitError(ShadeKitCodes.GhAuthRequired, "Run 'gh auth login'.");
        var sut = CreateService(fileSystem, FakeIssueReader.Fails(error));

        // Act
        var envelope = await sut.CreateAsync(Request(IssueUrl, title: " "), TestContext.Current.CancellationToken);

        // Assert
        envelope.Error.Should().Be(error);
    }

    [Fact]
    public async Task CreateAsync_IssueSourceWithTitleOption_UsesTitleOptionForTitleAndId()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem, FakeIssueReader.Returns(Issue));

        // Act
        var envelope = await sut.CreateAsync(Request(IssueUrl, title: "  Single sign-on  "),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be("gh-142-single-sign-on");
        envelope.Data.Title.Should().Be("Single sign-on");
        fileSystem.GetFile(FullPath(".shadekit/features/gh-142-single-sign-on/request.md")).TextContents
            .Should().StartWith("# Login with SSO\n");
    }

    [Fact]
    public async Task CreateAsync_IssueTitleLongerThanLimit_CutsTitleToLimit()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var longTitle = new string('a', FeatureTitles.MaxLength + 5);
        var sut = CreateService(fileSystem, FakeIssueReader.Returns(Issue with { Title = longTitle }));

        // Act
        var envelope = await sut.CreateAsync(Request(IssueUrl, title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        envelope.Data.Title.Should().Be(new string('a', FeatureTitles.MaxLength));
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-21")]
    [InlineData(ShadeKitCodes.GhNotFound)]
    [InlineData(ShadeKitCodes.GhAuthRequired)]
    [InlineData(ShadeKitCodes.IssueReadFailed)]
    public async Task CreateAsync_IssueReaderFails_ReturnsReaderErrorAndWritesNothing(string code)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var error = new ShadeKitError(code, $"Reading failed with {code}.");
        var git = FakeGit.InWorkTree(Root, "main");
        var sut = new FeatureNewService(git, fileSystem, FakeIssueReader.Fails(error), CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request(IssueUrl, title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(error);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
        var after = FileSystemSnapshot.Capture(fileSystem);
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    [Fact]
    public async Task CreateAsync_TrackerPrefixInConfig_UsesPrefixInId()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        fileSystem.AddFile(FullPath(".shadekit/config.json"),
            new MockFileData("{ \"schemaVersion\": 1, \"trackers\": { \"github.com\": \"shop\" } }\n"));
        var sut = CreateService(fileSystem, FakeIssueReader.Returns(Issue));

        // Act
        var envelope = await sut.CreateAsync(Request(IssueUrl, title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be("shop-142-login-with-sso");
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-20")]
    [InlineData("GH")]
    [InlineData("")]
    [InlineData("../x")]
    [InlineData("g h")]
    public async Task CreateAsync_TrackerPrefixGivesInvalidId_FailsWithConfigInvalidAndWritesNothing(string prefix)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        fileSystem.AddFile(FullPath(".shadekit/config.json"),
            new MockFileData($"{{ \"schemaVersion\": 1, \"trackers\": {{ \"github.com\": \"{prefix}\" }} }}\n"));
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root, "main");
        var sut = new FeatureNewService(git, fileSystem, FakeIssueReader.Returns(Issue), CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request(IssueUrl, title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.ConfigInvalid);
        envelope.Error.Message.Should().Contain("trackers[\"github.com\"]").And.Contain($"'{prefix}'");
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
        var after = FileSystemSnapshot.Capture(fileSystem);
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    [Fact]
    public async Task CreateAsync_TrackerPrefixInvalidForTextSource_CreatesFeature()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        fileSystem.AddFile(FullPath(".shadekit/config.json"),
            new MockFileData("{ \"schemaVersion\": 1, \"trackers\": { \"github.com\": \"GH\" } }\n"));
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be(NewId);
    }

    [Fact]
    public async Task CreateAsync_GitMissingWhileReadingUser_ReturnsGitNotFoundAndWritesNothing()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var git = FakeGit.InWorkTree(Root, "main");
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._))
            .Throws(new GitNotFoundException("git cannot be started"));
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new FeatureNewService(git, fileSystem, FakeIssueReader.NotCalled(), CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
        FileSystemSnapshot.Capture(fileSystem).Keys.Should().BeEquivalentTo(before.Keys);
    }

    [Fact]
    public async Task CreateAsync_ProfileOption_OverridesDefaultProfile()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem);
        var request = Request("Export customers", title: null) with { Profile = "bugfix" };

        // Act
        var envelope = await sut.CreateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        envelope.Data.Profile.Should().Be("bugfix");
        fileSystem.GetFile(FullPath($".shadekit/features/{envelope.Data.Id}/feature.json")).TextContents
            .Should().Contain("\"profile\": \"bugfix\"");
    }

    [Fact]
    public async Task CreateAsync_AbsoluteFileOutsideRepository_CopiesFileAndStoresPathAsGiven()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var outsidePath = MockUnixSupport.Path(@"C:\elsewhere\request.txt");
        fileSystem.AddFile(outsidePath, new MockFileData("Import orders\n"));
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request(outsidePath, title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        envelope.Data.SourceKind.Should().Be(FeatureSourceKind.File);
        envelope.Data.Title.Should().Be("Import orders");
        fileSystem.GetFile(FullPath($".shadekit/features/{envelope.Data.Id}/request.md")).TextContents
            .Should().Be("Import orders\n");
        fileSystem.GetFile(FullPath($".shadekit/features/{envelope.Data.Id}/feature.json")).TextContents
            .Should().Contain($"\"value\": \"{outsidePath.Replace(@"\", @"\\", StringComparison.Ordinal)}\"");
    }

    [Fact]
    public async Task CreateAsync_FileSourceNotReadable_ReturnsIoErrorAndWritesNothing()
    {
        // Arrange
        var mockFileSystem = CreateRepository(Initialized);
        var sourcePath = Path.Combine(StartDirectory, "guide.md");
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.OpenRead(sourcePath)).Throws(new UnauthorizedAccessException("Access denied."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var before = FileSystemSnapshot.Capture(mockFileSystem);
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, FakeIssueReader.NotCalled(),
            CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("guide.md", title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.IoError);
        FileSystemSnapshot.Capture(mockFileSystem).Keys.Should().BeEquivalentTo(before.Keys);
    }

    [Fact]
    public async Task CreateAsync_ConfigNotReadable_ReturnsIoErrorAndWritesNothing()
    {
        // Arrange
        var mockFileSystem = CreateRepository(Initialized);
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(FullPath(".shadekit/config.json"))).Throws(new IOException("Disk failure."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var before = FileSystemSnapshot.Capture(mockFileSystem);
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, FakeIssueReader.NotCalled(),
            CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError, "Disk failure. (.shadekit/config.json)"));
        FileSystemSnapshot.Capture(mockFileSystem).Keys.Should().BeEquivalentTo(before.Keys);
    }

    [Fact]
    public async Task CreateAsync_BranchNamesExistingFeature_ReportsCurrentResolvedByBranch()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "feature/a-1"), fileSystem,
            FakeIssueReader.NotCalled(), CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().NotBeNull();
        envelope.Data.Current.Should().Be(new CurrentFeatureRef("a-1", ResolvedBy.Branch));
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-15")]
    [InlineData(null, null, "feature", null)]
    [InlineData("bugfix", null, "bugfix", null)]
    [InlineData("feature", null, "feature", null)]
    [InlineData(null, "bugfix", "bugfix", null)]
    [InlineData("bugfix", "feature", "feature", null)]
    [InlineData("quick", "bugfix", "bugfix", null)]
    [InlineData(null, "quick", null, ShadeKitCodes.UsageError)]
    [InlineData(null, "", null, ShadeKitCodes.UsageError)]
    [InlineData(null, "Feature", null, ShadeKitCodes.UsageError)]
    [InlineData("bugfix", "quick", null, ShadeKitCodes.UsageError)]
    [InlineData("quick", null, null, ShadeKitCodes.ConfigInvalid)]
    [InlineData("", null, null, ShadeKitCodes.ConfigInvalid)]
    [InlineData("Bugfix", null, null, ShadeKitCodes.ConfigInvalid)]
    [InlineData(null, " bugfix", null, ShadeKitCodes.UsageError)]
    [InlineData("feature ", null, null, ShadeKitCodes.ConfigInvalid)]
    public async Task CreateAsync_ProfileOptionOrDefault_UsesValidProfileOrFails(string? defaultProfile,
        string? profileOption, string? expectedProfile, string? expectedCode)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var config = defaultProfile is null
            ? "{ \"schemaVersion\": 1 }\n"
            : $"{{ \"schemaVersion\": 1, \"defaultProfile\": \"{defaultProfile}\" }}\n";
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData(config));
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = CreateService(fileSystem);
        var request = Request("Export customers", title: null) with { Profile = profileOption };

        // Act
        var envelope = await sut.CreateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        if (expectedCode is null)
        {
            envelope.Ok.Should().BeTrue();
            envelope.Data.Should().NotBeNull();
            envelope.Data.Profile.Should().Be(expectedProfile);
            fileSystem.GetFile(FullPath($".shadekit/features/{envelope.Data.Id}/feature.json")).TextContents
                .Should().Contain($"\"profile\": \"{expectedProfile}\"");
            return;
        }

        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(expectedCode);
        envelope.Error.Message.Should().Contain(expectedCode == ShadeKitCodes.UsageError
            ? $"'{profileOption}'"
            : $"'{defaultProfile}'");
        FileSystemSnapshot.Capture(fileSystem).Keys.Should().BeEquivalentTo(before.Keys);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-19")]
    [InlineData(null, "test@example.invalid")]
    [InlineData("Test User", null)]
    [InlineData(null, null)]
    public async Task CreateAsync_GitUserIncomplete_FailsWithGitUserMissing(string? name, string? email)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main", new GitUser(name, email)), fileSystem,
            FakeIssueReader.NotCalled(), CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitUserMissing);
        envelope.Error.Message.Should().Contain("user.name").And.Contain("user.email");
        FileSystemSnapshot.Capture(fileSystem).Keys.Should().BeEquivalentTo(before.Keys);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-16")]
    [InlineData("sso-login", "20261129-1415-sso-login")]
    [InlineData("a", "20261129-1415-a")]
    [InlineData("v2", "20261129-1415-v2")]
    [InlineData("abcdefghij-abcdefghij-abcdefghij-abcdefg", "20261129-1415-abcdefghij-abcdefghij-abcdefghij-abcdefg")]
    public async Task CreateAsync_ValidSlugOption_ReplacesDerivedSlugInId(string slug, string expectedId)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem);
        var request = Request("Export customers", title: null) with { Slug = slug };

        // Act
        var envelope = await sut.CreateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be(expectedId);
        envelope.Data.Title.Should().Be("Export customers");
        fileSystem.Directory.Exists(FullPath($".shadekit/features/{expectedId}")).Should().BeTrue();
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-6")]
    [Trait("Requirement", "cli-feature-commands:FR-16")]
    [InlineData("SSO Login")]
    [InlineData("../x")]
    [InlineData("")]
    [InlineData("sso_login")]
    [InlineData("-sso")]
    [InlineData("sso-")]
    [InlineData("sso--login")]
    [InlineData("abcdefghij-abcdefghij-abcdefghij-abcdefgh")]
    public async Task CreateAsync_InvalidSlugOption_FailsWithUsageErrorAndWritesNothing(string slug)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = CreateService(fileSystem);
        var request = Request("Export customers", title: null) with { Slug = slug };

        // Act
        var envelope = await sut.CreateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.UsageError);
        envelope.Error.Message.Should().Contain($"'{slug}'");
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Usage);
        FileSystemSnapshot.Capture(fileSystem).Keys.Should().BeEquivalentTo(before.Keys);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-18")]
    [InlineData(null)]
    [InlineData("export-customers")]
    public async Task CreateAsync_FeatureFolderExists_FailsWithFeatureExistsNamingId(string? slug)
    {
        // Arrange
        const string id = "20261129-1415-export-customers";
        var fileSystem = CreateRepository(Initialized);
        fileSystem.AddDirectory(FullPath($".shadekit/features/{id}"));
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = CreateService(fileSystem);
        var request = Request("Export customers", title: null) with { Slug = slug };

        // Act
        var envelope = await sut.CreateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.FeatureExists);
        envelope.Error.Message.Should().Contain($"'{id}'");
        var after = FileSystemSnapshot.Capture(fileSystem);
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-18")]
    public async Task CreateAsync_FeatureFileWithIdNameExists_FailsWithFeatureExists()
    {
        // Arrange
        const string id = "20261129-1415-export-customers";
        var fileSystem = CreateRepository(Initialized);
        fileSystem.AddFile(FullPath($".shadekit/features/{id}"), new MockFileData("not a folder"));
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.FeatureExists);
        fileSystem.GetFile(FullPath($".shadekit/features/{id}")).TextContents.Should().Be("not a folder");
    }

    [Fact]
    public async Task CreateAsync_FeatureFolderExistsAndGitUserMissing_ChecksDuplicateFirst()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        fileSystem.AddDirectory(FullPath(".shadekit/features/20261129-1415-export-customers"));
        var git = FakeGit.InWorkTree(Root, "main", new GitUser(Name: null, Email: null));
        var sut = new FeatureNewService(git, fileSystem, FakeIssueReader.NotCalled(), CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.FeatureExists);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-18")]
    [InlineData("20261129-1414-export-customers", "20261129-1415-export-customers")]
    [InlineData("20261129-1415-import-orders", "20261129-1415-export-customers")]
    public async Task CreateAsync_OtherMinuteOrOtherSlugExists_CreatesFeature(string existingId, string expectedId)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        FeatureFolders.WriteFeature(fileSystem, Root, existingId);
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be(expectedId);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-18")]
    public async Task CreateAsync_SecondRunInSameMinute_FailsWithFeatureExistsAndKeepsFirstFeature()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem);
        var first = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);
        var before = FileSystemSnapshot.Capture(fileSystem);

        // Act
        var second = await sut.CreateAsync(Request("Export customers\nagain", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        first.Ok.Should().BeTrue();
        second.Error.Should().NotBeNull();
        second.Error.Code.Should().Be(ShadeKitCodes.FeatureExists);
        var after = FileSystemSnapshot.Capture(fileSystem);
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-18")]
    // The folder of the new ID exists (a text feature, so only the folder rule matches).
    [InlineData("gh-142-login-with-sso", null, IssueUrl, null, "gh-142-login-with-sso")]
    // A valid issue feature with the same canonical URL and another slug.
    [InlineData("gh-142-sso", IssueUrl, IssueUrl, null, "gh-142-sso")]
    // The same, with another --slug.
    [InlineData("gh-142-sso", IssueUrl, IssueUrl, "single-sign-on", "gh-142-sso")]
    // The same URL in other case, query, fragment, and trailing slash.
    [InlineData("gh-142-sso", IssueUrl, "https://GitHub.com/ACME/Shop/issues/142/?x=1#c", null, "gh-142-sso")]
    // Another repository with the same number and the same derived slug: the folder rule names that feature.
    [InlineData("gh-142-login-with-sso", "https://github.com/acme/other/issues/142", IssueUrl, null,
        "gh-142-login-with-sso")]
    // The stored URL in other case.
    [InlineData("gh-142-sso", "https://github.com/Acme/SHOP/issues/142", IssueUrl, "other-slug", "gh-142-sso")]
    public async Task CreateAsync_ExistingFolderOrSameIssueUrl_FailsWithFeatureExists(string existingId,
        string? existingIssueUrl, string source, string? slug, string expectedExistingId)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        FeatureFolders.WriteFeature(fileSystem, Root, existingId, issueUrl: existingIssueUrl);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root, "main");
        var sut = new FeatureNewService(git, fileSystem, FakeIssueReader.Returns(Issue), CreateTime());
        var request = Request(source, title: null) with { Slug = slug };

        // Act
        var envelope = await sut.CreateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.FeatureExists);
        envelope.Error.Message.Should().Contain($"'{expectedExistingId}'");
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
        var after = FileSystemSnapshot.Capture(fileSystem);
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-18")]
    public async Task CreateAsync_InvalidFeatureWithSameIssueUrl_IgnoresItAndCreatesFeature()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        FeatureFolders.WriteRaw(fileSystem, Root, "gh-142-broken",
            $"{{ \"schemaVersion\": 2, \"id\": \"gh-142-broken\", \"source\": {{ \"kind\": \"issue\", " +
            $"\"value\": \"{IssueUrl}\" }} }}\n");
        var sut = CreateService(fileSystem, FakeIssueReader.Returns(Issue));

        // Act
        var envelope = await sut.CreateAsync(Request(IssueUrl, title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be("gh-142-login-with-sso");
        envelope.Warnings.Should().BeEmpty();
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-18")]
    // Another repository with the same issue number.
    [InlineData("gh-142-sso", "issue", "https://github.com/acme/other/issues/142")]
    // Another issue number of the same repository.
    [InlineData("gh-14-sso", "issue", "https://github.com/acme/shop/issues/14")]
    // The same URL, but the feature was created from a file of that name.
    [InlineData("20261129-1415-sso", "file", IssueUrl)]
    public async Task CreateAsync_OtherIssueOrOtherSourceKind_CreatesFeature(string existingId, string existingKind,
        string existingValue)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        FeatureFolders.WriteFeature(fileSystem, Root, existingId, issueUrl: existingValue);

        if (existingKind != "issue")
        {
            var featureJson = fileSystem.GetFile(FullPath($".shadekit/features/{existingId}/feature.json")).TextContents;
            FeatureFolders.WriteRaw(fileSystem, Root, existingId,
                featureJson.Replace("\"kind\": \"issue\"", $"\"kind\": \"{existingKind}\"", StringComparison.Ordinal));
        }

        var sut = CreateService(fileSystem, FakeIssueReader.Returns(Issue));

        // Act
        var envelope = await sut.CreateAsync(Request(IssueUrl, title: null), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be("gh-142-login-with-sso");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-18")]
    public async Task CreateAsync_TextSourceWithIssueFeatures_ChecksOnlyFolder()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        FeatureFolders.WriteFeature(fileSystem, Root, "gh-142-sso", issueUrl: IssueUrl);
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request($"Login with SSO\nsee {IssueUrl}", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.SourceKind.Should().Be(FeatureSourceKind.Text);
    }

    [Fact]
    public async Task CreateAsync_InvalidDefaultProfileAndExistingFolder_ReportsConfigInvalidFirst()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        fileSystem.AddFile(FullPath(".shadekit/config.json"),
            new MockFileData("{ \"schemaVersion\": 1, \"defaultProfile\": \"quick\" }\n"));
        fileSystem.AddDirectory(FullPath(".shadekit/features/20261129-1415-export-customers"));
        var git = FakeGit.InWorkTree(Root, "main");
        var sut = new FeatureNewService(git, fileSystem, FakeIssueReader.NotCalled(), CreateTime());
        var request = Request("Export customers", title: null) with { Slug = "../x" };

        // Act
        var envelope = await sut.CreateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.ConfigInvalid);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task CreateAsync_InvalidProfileAndInvalidSlug_ReportsProfileFirst()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = CreateService(fileSystem);
        var request = Request("Export customers", title: null) with { Profile = "quick", Slug = "../x" };

        // Act
        var envelope = await sut.CreateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.UsageError);
        envelope.Error.Message.Should().Contain("--profile");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-24")]
    public async Task CreateAsync_Success_WritesPointerToNewFeature()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WritePointer(fileSystem, Root, "{ \"schemaVersion\": 1, \"id\": \"a-1\" }\n");
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Current.Should().Be(new CurrentFeatureRef(NewId, ResolvedBy.Pointer));
        fileSystem.GetFile(FullPath(PointerFile)).TextContents
            .Should().Be($"{{\n  \"schemaVersion\": 1,\n  \"id\": \"{NewId}\"\n}}\n");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-25")]
    public async Task CreateAsync_BranchNamesOtherFeature_AddsBranchOverridesPointerWarning()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "feature/a-1"), fileSystem,
            FakeIssueReader.NotCalled(), CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Current.Should().Be(new CurrentFeatureRef("a-1", ResolvedBy.Branch));
        envelope.Warnings.Should().ContainSingle()
            .Which.Should().Be(new ShadeKitWarning(ShadeKitCodes.BranchOverridesPointer,
                "The current branch names the feature 'a-1', which stays the current feature instead of " +
                $"the new feature '{NewId}'; switch to the branch 'feature/{NewId}' to work on the new feature."));
        fileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Contain($"\"id\": \"{NewId}\"");
    }

    [Fact]
    public async Task CreateAsync_BranchNamesNewFeature_ResolvesByBranchWithoutWarning()
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, $"feature/{NewId}"), fileSystem,
            FakeIssueReader.NotCalled(), CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Current.Should().Be(new CurrentFeatureRef(NewId, ResolvedBy.Branch));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-51")]
    public async Task CreateAsync_PointerWriteFails_ReturnsOkWithPointerNotSet()
    {
        // Arrange
        var mockFileSystem = CreateRepository(Initialized);
        // Write 1 is request.md, write 2 is feature.json, write 3 is the pointer.
        var fileSystem = FaultyFileSystem.FailOnWrite(mockFileSystem, failingWriteNumber: 3);
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, FakeIssueReader.NotCalled(),
            CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be(NewId);
        envelope.Data.Current.Should().Be(new CurrentFeatureRef(Id: null, ResolvedBy.None));
        envelope.Warnings.Should().ContainSingle()
            .Which.Should().Be(new ShadeKitWarning(ShadeKitCodes.PointerNotSet,
                $"The feature '{NewId}' was created, but {PointerFile} could not be written " +
                $"({FaultyFileSystem.FailureMessage}); run 'feature set {NewId}' to make it the current feature."));
        mockFileSystem.FileExists(FullPath(PointerFile)).Should().BeFalse();
        mockFileSystem.GetFile(FullPath($".shadekit/features/{NewId}/request.md")).TextContents
            .Should().Be("Export customers\n");
        mockFileSystem.GetFile(FullPath($".shadekit/features/{NewId}/feature.json")).TextContents
            .Should().Contain($"\"id\": \"{NewId}\"").And.EndWith("}\n");
    }

    [Fact]
    public async Task CreateAsync_PointerWriteFailsWithOldPointer_KeepsOldCurrentFeatureAndWarns()
    {
        // Arrange
        var mockFileSystem = CreateRepository(Initialized);
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        FeatureFolders.WritePointer(mockFileSystem, Root, "{ \"schemaVersion\": 1, \"id\": \"a-1\" }\n");
        // Write 1 is request.md, write 2 is feature.json, write 3 is the pointer.
        var fileSystem = FaultyFileSystem.FailOnWrite(mockFileSystem, failingWriteNumber: 3);
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, FakeIssueReader.NotCalled(),
            CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Current.Should().Be(new CurrentFeatureRef("a-1", ResolvedBy.Pointer));
        envelope.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.PointerNotSet);
        mockFileSystem.GetFile(FullPath(PointerFile)).TextContents
            .Should().Be("{ \"schemaVersion\": 1, \"id\": \"a-1\" }\n");
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("{ \"schemaVersion\": 1, \"id\": \"deleted-1\" }\n")]
    public async Task CreateAsync_InvalidOrStaleOldPointer_ReplacesPointerWithoutWarning(string oldPointer)
    {
        // Arrange
        var fileSystem = CreateRepository(Initialized);
        FeatureFolders.WritePointer(fileSystem, Root, oldPointer);
        var sut = CreateService(fileSystem);

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Current.Should().Be(new CurrentFeatureRef(NewId, ResolvedBy.Pointer));
    }

    [Fact]
    public async Task CreateAsync_PointerWriteFailsAndBranchNamesOtherFeature_ReportsPointerWarningFirst()
    {
        // Arrange
        var mockFileSystem = CreateRepository(Initialized);
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        // Write 1 is request.md, write 2 is feature.json, write 3 is the pointer.
        var fileSystem = FaultyFileSystem.FailOnWrite(mockFileSystem, failingWriteNumber: 3);
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "feature/a-1"), fileSystem,
            FakeIssueReader.NotCalled(), CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Current.Should().Be(new CurrentFeatureRef("a-1", ResolvedBy.Branch));
        envelope.Warnings.Select(warning => warning.Code).Should()
            .Equal(ShadeKitCodes.PointerNotSet, ShadeKitCodes.BranchOverridesPointer);
    }

    [Fact]
    public async Task CreateAsync_PointerWriteFailsWithStaleOldPointer_ReportsPointerNotSetBeforeStalePointer()
    {
        // Arrange
        var mockFileSystem = CreateRepository(Initialized);
        FeatureFolders.WritePointer(mockFileSystem, Root, "{ \"schemaVersion\": 1, \"id\": \"deleted-1\" }\n");
        // Write 1 is request.md, write 2 is feature.json, write 3 is the pointer.
        var fileSystem = FaultyFileSystem.FailOnWrite(mockFileSystem, failingWriteNumber: 3);
        var sut = new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, FakeIssueReader.NotCalled(),
            CreateTime());

        // Act
        var envelope = await sut.CreateAsync(Request("Export customers", title: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Current.Should().Be(new CurrentFeatureRef(Id: null, ResolvedBy.None));
        envelope.Warnings.Select(warning => warning.Code).Should()
            .Equal(ShadeKitCodes.PointerNotSet, ShadeKitCodes.StalePointer);
    }

    [Fact]
    public async Task CreateAsync_NullStartDirectory_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateService(CreateRepository(Initialized));

        // Act
        var act = () => sut.CreateAsync(Request("Export customers", title: null) with { StartDirectory = null! },
            TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task CreateAsync_NullRequest_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateService(CreateRepository(Initialized));

        // Act
        var act = () => sut.CreateAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    private static FeatureNewService CreateService(MockFileSystem fileSystem)
    {
        return CreateService(fileSystem, FakeIssueReader.NotCalled());
    }

    private static FeatureNewService CreateService(MockFileSystem fileSystem, IGitHubIssueReader issueReader)
    {
        return new FeatureNewService(FakeGit.InWorkTree(Root, "main"), fileSystem, issueReader, CreateTime());
    }

    private static FakeTimeProvider CreateTime()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 11, 29, 13, 15, 42, TimeSpan.Zero));
        time.SetLocalTimeZone(PlusOneHour);

        return time;
    }

    private static FeatureNewRequest Request(string source, string? title)
    {
        return new FeatureNewRequest(StartDirectory, source, title, Slug: null, Profile: null);
    }

    private static MockFileSystem CreateRepository(string state)
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        fileSystem.AddDirectory(Path.Combine(StartDirectory, "docs"));
        fileSystem.AddFile(Path.Combine(StartDirectory, "guide.md"),
            new MockFileData("\uFEFF# Guide to SSO\r\n\r\nBody\r\n"u8.ToArray()));
        fileSystem.AddFile(Path.Combine(StartDirectory, "big.md"), new MockFileData(new byte[FileSourceReader.MaxSize + 1]));
        fileSystem.AddFile(Path.Combine(StartDirectory, "bad.md"), new MockFileData([0x23, 0x20, 0xC3, 0x28, 0x0A]));
        fileSystem.AddFile(Path.Combine(StartDirectory, "empty.md"), new MockFileData([]));

        switch (state)
        {
            case Initialized:
                fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ \"schemaVersion\": 1 }\n"));
                fileSystem.AddFile(FullPath(".shadekit/features/.gitkeep"), new MockFileData([]));
                break;
            case InvalidConfig:
                fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ broken"));
                fileSystem.AddFile(FullPath(".shadekit/features/.gitkeep"), new MockFileData([]));
                break;
        }

        return fileSystem;
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
