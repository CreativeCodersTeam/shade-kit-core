using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureListServiceTests
{
    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src");

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-40")]
    public async Task ListAsync_Features_SortsByCreatedAtThenIdAndMarksCurrent()
    {
        // Arrange
        // Instants: c-3 13:00Z, a-1 13:15Z, b-1 13:15Z, a-2 13:30Z. Sorting the strings or the folder names would
        // give another order.
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "b-1", phase: "spec", createdAt: "2026-11-29T14:15:00+01:00");
        FeatureFolders.WriteFeature(fileSystem, Root, "a-2", createdAt: "2026-11-29T13:30:00+00:00");
        FeatureFolders.WriteFeature(fileSystem, Root, "c-3", phase: "done", createdAt: "2026-11-29T08:00:00-05:00");
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", createdAt: "2026-11-29T13:15:00Z");
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "b-1" }""");
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Features.Should().Equal(
            new FeatureListItem("c-3", "Title of c-3", "feature", "done", "2026-11-29T08:00:00-05:00", false),
            new FeatureListItem("a-1", "Title of a-1", "feature", "new", "2026-11-29T13:15:00Z", false),
            new FeatureListItem("b-1", "Title of b-1", "feature", "spec", "2026-11-29T14:15:00+01:00", true),
            new FeatureListItem("a-2", "Title of a-2", "feature", "new", "2026-11-29T13:30:00+00:00", false));
    }

    [Fact]
    public async Task ListAsync_BranchNamesFeature_MarksBranchFeatureAsCurrent()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteFeature(fileSystem, Root, "gh-142-login-sso");
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "a-1" }""");
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "feature/gh-142-login-sso"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data!.Features.Where(item => item.IsCurrent).Select(item => item.Id).Should()
            .Equal("gh-142-login-sso");
    }

    [Fact]
    public async Task ListAsync_NoCurrentFeature_MarksNoFeatureAsCurrent()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Features.Should().ContainSingle().Which.IsCurrent.Should().BeFalse();
        envelope.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task ListAsync_NoFeatures_ReturnsEmptyList()
    {
        // Arrange
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), CreateInitializedRoot());

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Features.Should().BeEmpty();
        envelope.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task ListAsync_FeaturesDirectoryMissing_ReturnsEmptyList()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ \"schemaVersion\": 1 }\n"));
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Features.Should().BeEmpty();
    }

    [Fact]
    public async Task ListAsync_InvalidFolderAndStalePointer_ReturnsStoreWarningsBeforePointerWarning()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteRaw(fileSystem, Root, "broken-1", "{ broken");
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "broken-1" }""");
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Features.Select(item => item.Id).Should().Equal("a-1");
        envelope.Warnings.Select(warning => warning.Code).Should()
            .Equal(ShadeKitCodes.FeatureInvalid, ShadeKitCodes.StalePointer);
        envelope.Warnings[0].Message.Should().StartWith(".shadekit/features/broken-1 ");
    }

    [Fact]
    public async Task ListAsync_BrokenPointer_ReturnsPointerInvalidWarning()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WritePointer(fileSystem, Root, "{ broken");
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Features.Should().ContainSingle().Which.IsCurrent.Should().BeFalse();
        envelope.Warnings.Should().ContainSingle().Which.Code.Should().Be(ShadeKitCodes.PointerInvalid);
    }

    [Theory]
    [InlineData("new,spec", false, "a-1,b-2")]
    [InlineData("done", false, "d-4")]
    [InlineData(null, true, "a-1,b-2,c-3")]
    [InlineData(null, false, "a-1,b-2,c-3,d-4")]
    public async Task ListAsync_Filter_ReturnsOnlyMatchingFeaturesInSortOrder(string? phases, bool active,
        string expectedIds)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "d-4", phase: "done", createdAt: "2026-11-29T10:00:00Z");
        FeatureFolders.WriteFeature(fileSystem, Root, "c-3", phase: "implement", createdAt: "2026-11-29T09:00:00Z");
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2", phase: "spec", createdAt: "2026-11-29T08:00:00Z");
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", phase: "new", createdAt: "2026-11-29T07:00:00Z");
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(phases, active), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Features.Select(item => item.Id).Should().Equal(expectedIds.Split(','));
    }

    [Fact]
    public async Task ListAsync_FilteredOutCurrentFeature_KeepsStoreWarnings()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", phase: "done");
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2", phase: "spec");
        FeatureFolders.WriteRaw(fileSystem, Root, "broken-1", "{ broken");
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "a-1" }""");
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(active: true), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Features.Should().ContainSingle().Which.Should()
            .Be(new FeatureListItem("b-2", "Title of b-2", "feature", "spec", "2026-11-29T14:15:00+01:00", false));
        envelope.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.FeatureInvalid);
    }

    [Theory]
    [InlineData("foo", false)]
    [InlineData("new", true)]
    public async Task ListAsync_InvalidFilter_ReturnsUsageErrorWithoutReadingFeatures(string phases, bool active)
    {
        // Arrange
        // Reading the feature would fail with io-error, and reading the branch is not configured to succeed.
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(FullPath(".shadekit/features/a-1/feature.json")))
            .Throws(new IOException("Disk failure."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var git = FakeGit.InWorkTree(Root, "main");
        var sut = new FeatureListService(git, fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(phases, active), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.UsageError);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ListAsync_NotInitialized_ReturnsNotInitializedError()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NotInitialized);
    }

    [Fact]
    public async Task ListAsync_NotAGitRepository_ReturnsLocatorErrorBeforeFilterError()
    {
        // Arrange
        var git = FakeGit.Create(isBare: false, isInsideGitDir: false, workingTreeRoot: null);
        var sut = new FeatureListService(git, CreateInitializedRoot());

        // Act
        var envelope = await sut.ListAsync(Request("foo"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NotAGitRepo);
    }

    [Fact]
    public async Task ListAsync_InvalidConfig_ListsFeatures()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ broken"));
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Features.Select(item => item.Id).Should().Equal("a-1");
    }

    [Fact]
    public async Task ListAsync_FeatureNotReadable_ReturnsIoError()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(FullPath(".shadekit/features/a-1/feature.json")))
            .Throws(new IOException("Disk failure."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            "Disk failure. (.shadekit/features/a-1/feature.json)"));
    }

    [Fact]
    public async Task ListAsync_GitMissingWhileReadingBranch_ReturnsGitNotFound()
    {
        // Arrange
        var git = FakeGit.InWorkTree(Root);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._))
            .Throws(new GitNotFoundException("git cannot be started"));
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var sut = new FeatureListService(git, fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
        envelope.Error.Message.Should().Contain(Root);
    }

    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    public async Task ListAsync_PointerNotReadable_ReturnsIoError(Type exceptionType)
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        FeatureFolders.WritePointer(mockFileSystem, Root, """{ "schemaVersion": 1, "id": "a-1" }""");
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Access denied.")!;
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(FullPath(".shadekit/features/current-feature.json"))).Throws(exception);
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            "Access denied. (.shadekit/features/current-feature.json)"));
    }

    [Fact]
    public async Task ListAsync_GitCanceled_ThrowsOperationCanceledException()
    {
        // Arrange
        var git = FakeGit.InWorkTree(Root);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._))
            .Throws(new OperationCanceledException());
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var sut = new FeatureListService(git, fileSystem);

        // Act
        var act = () => sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Theory]
    [InlineData("""{ "schemaVersion": 1, "id": "gh-999-missing" }""")]
    [InlineData("{ broken")]
    public async Task ListAsync_BranchNamesFeatureWithBadPointer_MarksBranchFeatureWithoutPointerWarning(
        string pointerContent)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteFeature(fileSystem, Root, "gh-142-login-sso");
        FeatureFolders.WritePointer(fileSystem, Root, pointerContent);
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "feature/gh-142-login-sso"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Features.Where(item => item.IsCurrent).Select(item => item.Id).Should()
            .Equal("gh-142-login-sso");
        envelope.Warnings.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null, false, "a-1,b-2")]
    [InlineData(null, true, "a-1,b-2")]
    [InlineData("new,spec,implement,done", false, "")]
    public async Task ListAsync_StoredPhaseOutsideKnownPhases_FollowsTheFilter(string? phases, bool active,
        string expectedIds)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", phase: "review", createdAt: "2026-11-29T07:00:00Z");
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2", phase: "Done", createdAt: "2026-11-29T08:00:00Z");
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(phases, active), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Features.Select(item => item.Id).Should()
            .Equal(expectedIds.Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public async Task ListAsync_FractionalSeconds_SortsByInstantBeforeId()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", createdAt: "2026-11-29T13:15:00.5Z");
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2", createdAt: "2026-11-29T13:15:00Z");
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data!.Features.Select(item => item.Id).Should().Equal("b-2", "a-1");
    }

    [Fact]
    public async Task ListAsync_NotInitializedAndInvalidFilter_ReturnsNotInitializedError()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ListAsync(Request("foo", active: true), TestContext.Current.CancellationToken);

        // Assert
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NotInitialized);
    }

    [Fact]
    public async Task ListAsync_AnyResult_LeavesFileSystemUnchanged()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteRaw(fileSystem, Root, "broken-1", "{ broken");
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "gh-999-missing" }""");
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        await sut.ListAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        var after = FileSystemSnapshot.Capture(fileSystem);
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    [Fact]
    public async Task ListAsync_NullRequest_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), CreateInitializedRoot());

        // Act
        var act = () => sut.ListAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task ListAsync_NullStartDirectory_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new FeatureListService(FakeGit.InWorkTree(Root, "main"), CreateInitializedRoot());

        // Act
        var act = () => sut.ListAsync(new FeatureListRequest(null!, Phases: null, Active: false),
            TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    private static FeatureListRequest Request(string? phases = null, bool active = false)
    {
        return new FeatureListRequest(StartDirectory, phases, active);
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
