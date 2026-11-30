using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureCurrentServiceTests
{
    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src");

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-32")]
    [InlineData(null, 0)]
    [InlineData("{ broken", 1)]
    [InlineData("""{ "schemaVersion": 1, "id": "gh-999-missing" }""", 1)]
    public async Task GetCurrentAsync_NoCurrentFeature_ReturnsOkWithNullFeature(string? pointerContent,
        int expectedWarningCount)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        if (pointerContent is not null)
        {
            FeatureFolders.WritePointer(fileSystem, Root, pointerContent);
        }

        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.GetCurrentAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Data.Should().Be(new FeatureCurrentData(Feature: null, ResolvedBy.None));
        envelope.Warnings.Should().HaveCount(expectedWarningCount);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-32")]
    [InlineData("feature/gh-142-login-sso", "gh-142-login-sso", ResolvedBy.Branch)]
    [InlineData("main", "a-1", ResolvedBy.Pointer)]
    public async Task GetCurrentAsync_CurrentFeature_ReturnsOkWithFeatureSummary(string branch, string expectedId,
        ResolvedBy expectedResolvedBy)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "gh-142-login-sso", phase: "spec");
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", phase: "spec");
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "a-1" }""");
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, branch), fileSystem);

        // Act
        var envelope = await sut.GetCurrentAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().Be(new FeatureCurrentData(
            new FeatureSummary(expectedId, $"Title of {expectedId}", "feature", "spec"), expectedResolvedBy));
        envelope.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCurrentAsync_StalePointer_ReturnsStalePointerWarning()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "gh-999-missing" }""");
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.GetCurrentAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Warnings.Should().ContainSingle().Which.Code.Should().Be(ShadeKitCodes.StalePointer);
    }

    [Fact]
    public async Task GetCurrentAsync_NotInitialized_ReturnsNotInitializedError()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.GetCurrentAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NotInitialized);
        envelope.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCurrentAsync_NotAGitRepository_ReturnsLocatorError()
    {
        // Arrange
        var git = FakeGit.Create(isBare: false, isInsideGitDir: false, workingTreeRoot: null);
        var sut = new FeatureCurrentService(git, CreateInitializedRoot());

        // Act
        var envelope = await sut.GetCurrentAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NotAGitRepo);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task GetCurrentAsync_PointerNotReadable_ReturnsIoError()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WritePointer(mockFileSystem, Root, """{ "schemaVersion": 1, "id": "a-1" }""");
        var pointerPath = FullPath(".shadekit/features/current-feature.json");
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(pointerPath)).Throws(new UnauthorizedAccessException("Access denied."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.GetCurrentAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            "Access denied. (.shadekit/features/current-feature.json)"));
    }

    [Fact]
    public async Task GetCurrentAsync_BranchFeatureNotReadable_ReturnsIoError()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "gh-142-login-sso");
        var featurePath = FullPath(".shadekit/features/gh-142-login-sso/feature.json");
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(featurePath)).Throws(new IOException("Disk failure."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "feature/gh-142-login-sso"), fileSystem);

        // Act
        var envelope = await sut.GetCurrentAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            "Disk failure. (.shadekit/features/gh-142-login-sso/feature.json)"));
    }

    [Fact]
    public async Task GetCurrentAsync_GitMissingWhileReadingBranch_ReturnsGitNotFound()
    {
        // Arrange
        var git = FakeGit.InWorkTree(Root);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._))
            .Throws(new GitNotFoundException("git cannot be started"));
        var sut = new FeatureCurrentService(git, CreateInitializedRoot());

        // Act
        var envelope = await sut.GetCurrentAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
        envelope.Error.Message.Should().Contain(Root);
    }

    [Theory]
    [InlineData("feature/gh-142-login-sso", """{ "schemaVersion": 1, "id": "a-1" }""")]
    [InlineData("main", """{ "schemaVersion": 1, "id": "a-1" }""")]
    [InlineData("main", """{ "schemaVersion": 1, "id": "gh-999-missing" }""")]
    [InlineData("main", "{ broken")]
    public async Task GetCurrentAsync_AnyResolution_LeavesFileSystemUnchanged(string branch, string pointerContent)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "gh-142-login-sso");
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WritePointer(fileSystem, Root, pointerContent);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, branch), fileSystem);

        // Act
        await sut.GetCurrentAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        var after = FileSystemSnapshot.Capture(fileSystem);
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    [Fact]
    public async Task GetCurrentAsync_NullStartDirectory_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new FeatureCurrentService(FakeGit.InWorkTree(Root, "main"), CreateInitializedRoot());

        // Act
        var act = () => sut.GetCurrentAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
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
