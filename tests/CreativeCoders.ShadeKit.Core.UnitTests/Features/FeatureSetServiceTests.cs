using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureSetServiceTests
{
    private const string PointerFile = ".shadekit/features/current-feature.json";

    private const string OldPointer = """{ "schemaVersion": 1, "id": "b-2" }""";

    private const string PointerToA1 = """
                                       {
                                         "schemaVersion": 1,
                                         "id": "a-1"
                                       }

                                       """;

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src");

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-6")]
    [InlineData("../x")]
    [InlineData("..")]
    [InlineData("A-1")]
    [InlineData("a--1")]
    [InlineData("a-1-")]
    [InlineData("a/1")]
    [InlineData("a_1")]
    [InlineData("a-1\n")]
    [InlineData(" a-1")]
    [InlineData("-a")]
    [InlineData("a.1")]
    [InlineData("")]
    [InlineData(" ")]
    public async Task SetAsync_InvalidId_FailsWithUsageErrorWithoutTouchingFiles(string id)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WritePointer(fileSystem, Root, OldPointer);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root, "main");
        var sut = new FeatureCurrentService(git, fileSystem);

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, id),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.UsageError,
            $"The feature ID '{id}' is not valid: use lower-case letters a-z and digits 0-9 in words separated by " +
            "single hyphens."));
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-33")]
    public async Task SetAsync_UnknownOrValidId_FailsOrWritesPointer()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteRaw(fileSystem, Root, "broken-1", "{ broken");
        FeatureFolders.WritePointer(fileSystem, Root, OldPointer);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var unknown = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "unknown-id"),
            TestContext.Current.CancellationToken);
        var invalid = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "broken-1"),
            TestContext.Current.CancellationToken);
        var afterFailures = FileSystemSnapshot.Capture(fileSystem);
        var valid = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        unknown.Ok.Should().BeFalse();
        unknown.Data.Should().BeNull();
        unknown.Error.Should().Be(new ShadeKitError(ShadeKitCodes.FeatureNotFound,
            "The feature 'unknown-id' does not exist in .shadekit/features/unknown-id."));
        invalid.Ok.Should().BeFalse();
        invalid.Data.Should().BeNull();
        invalid.Error.Should().Be(new ShadeKitError(ShadeKitCodes.FeatureNotFound,
            "The feature 'broken-1' is not a valid feature: .shadekit/features/broken-1 does not hold a valid " +
            "feature.json."));
        afterFailures.Should().BeEquivalentTo(before);
        valid.Ok.Should().BeTrue();
        valid.Error.Should().BeNull();
        valid.Warnings.Should().BeEmpty();
        valid.Data.Should().Be(new FeatureSetData("a-1", PointerFile));
        fileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(PointerToA1);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-33")]
    public async Task SetAsync_BranchNamesOtherFeature_WritesPointerAndWarnsBranchOverridesPointer()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteFeature(fileSystem, Root, "gh-142-login-sso");
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "feature/gh-142-login-sso"), fileSystem);

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().Be(new FeatureSetData("a-1", PointerFile));
        envelope.Warnings.Should().ContainSingle().Which.Should().Be(new ShadeKitWarning(
            ShadeKitCodes.BranchOverridesPointer,
            $"{PointerFile} now names the feature 'a-1', but the current branch names the feature " +
            "'gh-142-login-sso', which stays the current feature while that branch is checked out."));
        fileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(PointerToA1);
    }

    [Theory]
    [InlineData("feature/a-1")]
    [InlineData("a-1")]
    [InlineData("main")]
    [InlineData("feature/gh-999-missing")]
    [InlineData("feature/broken-1")]
    [InlineData(null)]
    public async Task SetAsync_BranchNamesSameOrNoFeature_WritesPointerWithoutWarning(string? branch)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteRaw(fileSystem, Root, "broken-1", "{ broken");
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, branch), fileSystem);

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().Be(new FeatureSetData("a-1", PointerFile));
        envelope.Warnings.Should().BeEmpty();
        fileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(PointerToA1);
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("""{ "schemaVersion": 1, "id": "gh-999-missing" }""")]
    [InlineData("""{ "schemaVersion": 1, "id": "a-1" }""")]
    public async Task SetAsync_ExistingPointer_ReplacesPointerWithoutWarning(string oldPointer)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WritePointer(fileSystem, Root, oldPointer);
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        fileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(PointerToA1);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-2")]
    public async Task SetAsync_InvalidConfig_WritesPointer()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ broken"));
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().Be(new FeatureSetData("a-1", PointerFile));
        fileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(PointerToA1);
    }

    [Fact]
    public async Task SetAsync_NotInitialized_ReturnsNotInitializedError()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NotInitialized);
        fileSystem.FileExists(FullPath(PointerFile)).Should().BeFalse();
    }

    [Fact]
    public async Task SetAsync_NotAGitRepositoryAndInvalidId_ReturnsLocatorError()
    {
        // Arrange
        var git = FakeGit.Create(isBare: false, isInsideGitDir: false, workingTreeRoot: null);
        var sut = new FeatureCurrentService(git, CreateInitializedRoot());

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "../x"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NotAGitRepo);
    }

    [Fact]
    public async Task SetAsync_GitMissingWhileReadingBranch_ReturnsGitNotFound()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var git = FakeGit.InWorkTree(Root);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._))
            .Throws(new GitNotFoundException("git cannot be started"));
        var sut = new FeatureCurrentService(git, fileSystem);

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
        envelope.Error.Message.Should().Contain(Root);
    }

    [Fact]
    public async Task SetAsync_FeatureJsonNotReadable_ReturnsIoErrorWithoutWritingPointer()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(FullPath(".shadekit/features/a-1/feature.json")))
            .Throws(new IOException("Disk failure."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            "Disk failure. (.shadekit/features/a-1/feature.json)"));
        mockFileSystem.FileExists(FullPath(PointerFile)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-51")]
    public async Task SetAsync_PointerWriteDeniedWithOldPointer_ReturnsIoErrorAndKeepsOldPointer()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        FeatureFolders.WritePointer(mockFileSystem, Root, OldPointer);
        var before = FileSystemSnapshot.Capture(mockFileSystem);
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.WriteAllBytes(FullPath(PointerFile), A<byte[]>._))
            .Throws(new UnauthorizedAccessException("Access denied."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError, $"Access denied. ({PointerFile})"));
        FileSystemSnapshot.Capture(mockFileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task SetAsync_NullRequest_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), CreateInitializedRoot());

        // Act
        var act = () => sut.SetAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task SetAsync_NullStartDirectory_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), CreateInitializedRoot());

        // Act
        var act = () => sut.SetAsync(new FeatureSetRequest(null!, "a-1"), TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-6")]
    public async Task SetAsync_NullId_FailsWithUsageError()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.SetAsync(new FeatureSetRequest(StartDirectory, null!),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.UsageError);
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    private static MockFileSystem CreateInitializedRoot()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ \"schemaVersion\": 1 }\n"));
        fileSystem.AddFile(FullPath(".shadekit/features/.gitkeep"), new MockFileData([]));

        return fileSystem;
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
