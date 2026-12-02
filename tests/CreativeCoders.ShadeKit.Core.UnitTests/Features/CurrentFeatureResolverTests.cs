using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class CurrentFeatureResolverTests
{
    private const string BranchFeatureId = "gh-142-login-sso";

    private const string PointerFeatureId = "a-1";

    private const string InvalidFeatureId = "b-2";

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-30")]
    [InlineData("feature/gh-142-login-sso", true, "gh-142-login-sso", ResolvedBy.Branch)]
    [InlineData("users/jane/feature/gh-142-login-sso", true, "gh-142-login-sso", ResolvedBy.Branch)]
    [InlineData("gh-142-login-sso", true, "gh-142-login-sso", ResolvedBy.Branch)]
    [InlineData("feature/Login_SSO", true, PointerFeatureId, ResolvedBy.Pointer)]
    [InlineData("feature/gh-999-missing", true, PointerFeatureId, ResolvedBy.Pointer)]
    [InlineData("feature/b-2", true, PointerFeatureId, ResolvedBy.Pointer)]
    [InlineData(null, true, PointerFeatureId, ResolvedBy.Pointer)]
    [InlineData("main", false, null, ResolvedBy.None)]
    [InlineData(null, false, null, ResolvedBy.None)]
    public async Task ResolveAsync_BranchPointerOrNone_FollowsSpecifiedOrder(string? branch, bool hasPointer,
        string? expectedId, ResolvedBy expectedResolvedBy)
    {
        // Arrange
        var fileSystem = CreateRootWithFeatures();
        if (hasPointer)
        {
            FeatureFolders.WritePointer(fileSystem, Root, $$"""{ "schemaVersion": 1, "id": "{{PointerFeatureId}}" }""");
        }

        var repository = CreateRepository(fileSystem);
        var sut = new CurrentFeatureResolver(FakeGit.InWorkTree(Root, branch));

        // Act
        var resolution = await sut.ResolveAsync(repository, new FeatureStore(repository.Files),
            TestContext.Current.CancellationToken);

        // Assert
        resolution.ResolvedBy.Should().Be(expectedResolvedBy);
        (resolution.Feature?.Id).Should().Be(expectedId);
        resolution.BranchFeatureId.Should().Be(expectedResolvedBy == ResolvedBy.Branch ? expectedId : null);
        resolution.Warnings.Should().BeEmpty();
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-31")]
    [InlineData("{ broken", ShadeKitCodes.PointerInvalid)]
    [InlineData("""{ "schemaVersion": 2, "id": "a-1" }""", ShadeKitCodes.PointerInvalid)]
    [InlineData("""{ "schemaVersion": 1, "id": "../x" }""", ShadeKitCodes.PointerInvalid)]
    [InlineData("""{ "schemaVersion": 1, "id": "gh-999-missing" }""", ShadeKitCodes.StalePointer)]
    [InlineData("""{ "schemaVersion": 1, "id": "b-2" }""", ShadeKitCodes.StalePointer)]
    public async Task ResolveAsync_InvalidOrStalePointer_WarnsAndResolvesNone(string pointerContent,
        string expectedCode)
    {
        // Arrange
        var fileSystem = CreateRootWithFeatures();
        FeatureFolders.WritePointer(fileSystem, Root, pointerContent);
        var repository = CreateRepository(fileSystem);
        var sut = new CurrentFeatureResolver(FakeGit.InWorkTree(Root, "main"));

        // Act
        var resolution = await sut.ResolveAsync(repository, new FeatureStore(repository.Files),
            TestContext.Current.CancellationToken);

        // Assert
        resolution.Feature.Should().BeNull();
        resolution.ResolvedBy.Should().Be(ResolvedBy.None);
        resolution.BranchFeatureId.Should().BeNull();
        resolution.Warnings.Should().ContainSingle()
            .Which.Code.Should().Be(expectedCode);
        resolution.Warnings[0].Message.Should().Contain(".shadekit/features/current-feature.json");
    }

    [Theory]
    [InlineData("gh-999-missing", "does not exist")]
    [InlineData("b-2", "is not a valid feature")]
    public async Task ResolveAsync_StalePointer_WarningNamesFeatureAndReason(string pointerId, string expectedReason)
    {
        // Arrange
        var fileSystem = CreateRootWithFeatures();
        FeatureFolders.WritePointer(fileSystem, Root, $$"""{ "schemaVersion": 1, "id": "{{pointerId}}" }""");
        var repository = CreateRepository(fileSystem);
        var sut = new CurrentFeatureResolver(FakeGit.InWorkTree(Root, "main"));

        // Act
        var resolution = await sut.ResolveAsync(repository, new FeatureStore(repository.Files),
            TestContext.Current.CancellationToken);

        // Assert
        resolution.Warnings.Should().ContainSingle()
            .Which.Message.Should().Contain($"'{pointerId}'").And.Contain(expectedReason);
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("""{ "schemaVersion": 1, "id": "gh-999-missing" }""")]
    public async Task ResolveAsync_BranchResolvesAndPointerInvalidOrStale_ReturnsBranchFeatureWithoutWarning(
        string pointerContent)
    {
        // Arrange
        var fileSystem = CreateRootWithFeatures();
        FeatureFolders.WritePointer(fileSystem, Root, pointerContent);
        var repository = CreateRepository(fileSystem);
        var sut = new CurrentFeatureResolver(FakeGit.InWorkTree(Root, $"feature/{BranchFeatureId}"));

        // Act
        var resolution = await sut.ResolveAsync(repository, new FeatureStore(repository.Files),
            TestContext.Current.CancellationToken);

        // Assert
        resolution.Feature.Should().NotBeNull();
        resolution.Feature.Id.Should().Be(BranchFeatureId);
        resolution.ResolvedBy.Should().Be(ResolvedBy.Branch);
        resolution.BranchFeatureId.Should().Be(BranchFeatureId);
        resolution.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task ResolveAsync_BranchResolves_DoesNotReadPointer()
    {
        // Arrange
        var mockFileSystem = CreateRootWithFeatures();
        FeatureFolders.WritePointer(mockFileSystem, Root, $$"""{ "schemaVersion": 1, "id": "{{PointerFeatureId}}" }""");
        var fileSystem = FailingRead(mockFileSystem, ".shadekit/features/current-feature.json");
        var repository = new InitializedRepository(Root, new RepositoryFiles(fileSystem, Root));
        var sut = new CurrentFeatureResolver(FakeGit.InWorkTree(Root, $"feature/{BranchFeatureId}"));

        // Act
        var resolution = await sut.ResolveAsync(repository, new FeatureStore(repository.Files),
            TestContext.Current.CancellationToken);

        // Assert
        resolution.ResolvedBy.Should().Be(ResolvedBy.Branch);
        resolution.BranchFeatureId.Should().Be(BranchFeatureId);
        resolution.Warnings.Should().BeEmpty();
    }

    [Theory]
    [InlineData(".shadekit/features/current-feature.json")]
    [InlineData(".shadekit/features/a-1/feature.json")]
    public async Task ResolveAsync_PointerOrItsFeatureNotReadable_ThrowsFileOperationException(string failingPath)
    {
        // Arrange
        var mockFileSystem = CreateRootWithFeatures();
        FeatureFolders.WritePointer(mockFileSystem, Root, $$"""{ "schemaVersion": 1, "id": "{{PointerFeatureId}}" }""");
        var fileSystem = FailingRead(mockFileSystem, failingPath);
        var repository = new InitializedRepository(Root, new RepositoryFiles(fileSystem, Root));
        var sut = new CurrentFeatureResolver(FakeGit.InWorkTree(Root, "main"));

        // Act
        var act = () => sut.ResolveAsync(repository, new FeatureStore(repository.Files),
            TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<FileOperationException>())
            .Which.Message.Should().EndWith($"({failingPath})");
    }

    [Fact]
    public async Task ResolveAsync_Always_AsksGitForBranchOfRepositoryRootWithCallerToken()
    {
        // Arrange
        var fileSystem = CreateRootWithFeatures();
        var repository = CreateRepository(fileSystem);
        var git = FakeGit.InWorkTree(Root, "main");
        var sut = new CurrentFeatureResolver(git);
        using var cancellation = new CancellationTokenSource();

        // Act
        await sut.ResolveAsync(repository, new FeatureStore(repository.Files), cancellation.Token);

        // Assert
        A.CallTo(() => git.GetCurrentBranchAsync(Root, cancellation.Token)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ResolveAsync_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange
        var fileSystem = CreateRootWithFeatures();
        var repository = CreateRepository(fileSystem);
        var store = new FeatureStore(repository.Files);
        var sut = new CurrentFeatureResolver(FakeGit.InWorkTree(Root, "main"));

        // Act
        var withoutRepository = () => sut.ResolveAsync(null!, store, TestContext.Current.CancellationToken);
        var withoutStore = () => sut.ResolveAsync(repository, null!, TestContext.Current.CancellationToken);

        // Assert
        await withoutRepository.Should().ThrowAsync<ArgumentNullException>();
        await withoutStore.Should().ThrowAsync<ArgumentNullException>();
    }

    private static MockFileSystem CreateRootWithFeatures()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ \"schemaVersion\": 1 }\n"));
        fileSystem.AddFile(FullPath(".shadekit/features/.gitkeep"), new MockFileData([]));
        FeatureFolders.WriteFeature(fileSystem, Root, BranchFeatureId);
        FeatureFolders.WriteFeature(fileSystem, Root, PointerFeatureId);
        FeatureFolders.WriteRaw(fileSystem, Root, InvalidFeatureId, "{ \"schemaVersion\": 1 }\n");

        return fileSystem;
    }

    private static IFileSystem FailingRead(MockFileSystem mockFileSystem, string relativePath)
    {
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(FullPath(relativePath))).Throws(new IOException("Disk failure."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);

        return fileSystem;
    }

    private static InitializedRepository CreateRepository(MockFileSystem fileSystem)
    {
        return new InitializedRepository(Root, new RepositoryFiles(fileSystem, Root));
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
