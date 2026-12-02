using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureShowServiceTests
{
    private const string FeatureWithUnknownFields = """
                                                    {
                                                      "schemaVersion": 1,
                                                      "id": "a-1",
                                                      "title": "Title of a-1",
                                                      "profile": "feature",
                                                      "phase": "spec",
                                                      "createdAt": "2026-11-29T14:15:00+01:00",
                                                      "history": [ { "step": "research", "Note": "kept" } ],
                                                      "CustomField": { "Nested_Key": [1, 2, 3] },
                                                      "x-extra": null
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
    [InlineData("a/1")]
    [InlineData("a_1")]
    [InlineData("a-1\n")]
    [InlineData(" a-1")]
    [InlineData("")]
    [InlineData(" ")]
    public async Task ShowAsync_InvalidId_FailsWithUsageError(string id)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var git = FakeGit.InWorkTree(Root, "feature/a-1");
        var sut = new FeatureShowService(git, fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, id),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.UsageError,
            $"The feature ID '{id}' is not valid: use lower-case letters a-z and digits 0-9 in words separated by " +
            "single hyphens."));
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-43")]
    public async Task ShowAsync_IdOrCurrent_ResolvesTargetOrFailsWithSpecifiedCode()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2");
        FeatureFolders.WriteRaw(fileSystem, Root, "broken-1", "{ broken");
        var onMain = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), fileSystem);
        var onBranch = new FeatureShowService(FakeGit.InWorkTree(Root, "feature/b-2"), fileSystem);

        // Act
        var noCurrent = await onMain.ShowAsync(new FeatureShowRequest(StartDirectory, Id: null),
            TestContext.Current.CancellationToken);
        var byId = await onMain.ShowAsync(new FeatureShowRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);
        var unknown = await onMain.ShowAsync(new FeatureShowRequest(StartDirectory, "unknown-id"),
            TestContext.Current.CancellationToken);
        var invalid = await onMain.ShowAsync(new FeatureShowRequest(StartDirectory, "broken-1"),
            TestContext.Current.CancellationToken);
        var byBranch = await onBranch.ShowAsync(new FeatureShowRequest(StartDirectory, Id: null),
            TestContext.Current.CancellationToken);
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "a-1" }""");
        var byPointer = await onMain.ShowAsync(new FeatureShowRequest(StartDirectory, Id: null),
            TestContext.Current.CancellationToken);

        // Assert
        noCurrent.Ok.Should().BeFalse();
        noCurrent.Data.Should().BeNull();
        noCurrent.Warnings.Should().BeEmpty();
        noCurrent.Error.Should().Be(new ShadeKitError(ShadeKitCodes.NoCurrentFeature,
            "There is no current feature: the current branch and .shadekit/features/current-feature.json name no " +
            "valid feature. Give the feature ID, or select a feature with 'shade-kit feature set <id>'."));
        byId.Ok.Should().BeTrue();
        byId.Data!.Feature["id"]!.GetValue<string>().Should().Be("a-1");
        unknown.Ok.Should().BeFalse();
        unknown.Data.Should().BeNull();
        unknown.Error.Should().Be(new ShadeKitError(ShadeKitCodes.FeatureNotFound,
            "The feature 'unknown-id' does not exist in .shadekit/features/unknown-id."));
        invalid.Ok.Should().BeFalse();
        invalid.Data.Should().BeNull();
        invalid.Error.Should().Be(new ShadeKitError(ShadeKitCodes.FeatureInvalid,
            "The feature 'broken-1' is not a valid feature: .shadekit/features/broken-1 does not hold a valid " +
            "feature.json."));
        byBranch.Ok.Should().BeTrue();
        byBranch.Data!.Feature["id"]!.GetValue<string>().Should().Be("b-2");
        byPointer.Ok.Should().BeTrue();
        byPointer.Data!.Feature["id"]!.GetValue<string>().Should().Be("a-1");
        byPointer.Warnings.Should().BeEmpty();
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-43")]
    [InlineData("""{ "schemaVersion": 1, "id": "b-2" }""")]
    [InlineData("{ broken")]
    [InlineData("""{ "schemaVersion": 1, "id": "gh-999-missing" }""")]
    public async Task ShowAsync_NoIdAndBranchNamesFeature_ShowsBranchFeatureWithoutPointerWarning(
        string pointerContent)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2");
        FeatureFolders.WritePointer(fileSystem, Root, pointerContent);
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "feature/a-1"), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, Id: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data!.Feature["id"]!.GetValue<string>().Should().Be("a-1");
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-43")]
    [InlineData(null)]
    [InlineData("main")]
    [InlineData("feature/broken-1")]
    [InlineData("feature/gh-999-missing")]
    public async Task ShowAsync_NoIdAndBranchNamesNoValidFeature_ShowsPointerFeature(string? branch)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteRaw(fileSystem, Root, "broken-1", "{ broken");
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "a-1" }""");
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, branch), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, Id: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data!.Feature["id"]!.GetValue<string>().Should().Be("a-1");
    }

    [Fact]
    public async Task ShowAsync_NoIdAndPointerNotReadable_ReturnsIoError()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        FeatureFolders.WritePointer(mockFileSystem, Root, """{ "schemaVersion": 1, "id": "a-1" }""");
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(FullPath(".shadekit/features/current-feature.json")))
            .Throws(new UnauthorizedAccessException("Access denied."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, Id: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            "Access denied. (.shadekit/features/current-feature.json)"));
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-43")]
    [InlineData("{ broken", ShadeKitCodes.PointerInvalid)]
    [InlineData("""{ "schemaVersion": 1, "id": "gh-999-missing" }""", ShadeKitCodes.StalePointer)]
    [InlineData("""{ "schemaVersion": 1, "id": "broken-1" }""", ShadeKitCodes.StalePointer)]
    public async Task ShowAsync_NoIdAndUnusablePointer_FailsWithNoCurrentFeatureAndPointerWarning(
        string pointerContent, string expectedWarningCode)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteRaw(fileSystem, Root, "broken-1", "{ broken");
        FeatureFolders.WritePointer(fileSystem, Root, pointerContent);
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, Id: null),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NoCurrentFeature);
        envelope.Warnings.Select(warning => warning.Code).Should().Equal(expectedWarningCode);
    }

    [Fact]
    public async Task ShowAsync_IdGivenAndUnusablePointer_ShowsFeatureWithoutPointerWarning()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WritePointer(fileSystem, Root, "{ broken");
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data!.Feature["id"]!.GetValue<string>().Should().Be("a-1");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-44")]
    public async Task ShowAsync_ValidFeature_ReturnsContentAndSortedFiles()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteRaw(fileSystem, Root, "a-1", FeatureWithUnknownFields);
        AddFeatureFile(fileSystem, "a-1", "request.md");
        AddFeatureFile(fileSystem, "a-1", "spec.md");
        AddFeatureFile(fileSystem, "a-1", "Z.md");
        AddFeatureFile(fileSystem, "a-1", ".hidden");
        AddFeatureFile(fileSystem, "a-1", "checks/definition-of-ready.md");
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2");
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        JsonNode.DeepEquals(envelope.Data.Feature, JsonNode.Parse(FeatureWithUnknownFields)).Should().BeTrue();
        envelope.Data.Files.Should().Equal(
            ".shadekit/features/a-1/.hidden",
            ".shadekit/features/a-1/Z.md",
            ".shadekit/features/a-1/checks/definition-of-ready.md",
            ".shadekit/features/a-1/feature.json",
            ".shadekit/features/a-1/request.md",
            ".shadekit/features/a-1/spec.md");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:NFR-1")]
    public async Task ShowAsync_ValidFeature_ReturnsRepositoryRelativeSlashPaths()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        AddFeatureFile(fileSystem, "a-1", "checks/nested/definition-of-done.md");
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Files.Should().Equal(
            ".shadekit/features/a-1/checks/nested/definition-of-done.md",
            ".shadekit/features/a-1/feature.json",
            ".shadekit/features/a-1/request.md");
        envelope.Data.Files.Should().AllSatisfy(path =>
        {
            path.Should().NotContain("\\");
            path.Should().NotStartWith("/");
            path.Should().NotContain(Root);
            Path.IsPathRooted(path).Should().BeFalse();
        });
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-2")]
    public async Task ShowAsync_InvalidConfig_ShowsFeature()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ broken"));
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Feature["id"]!.GetValue<string>().Should().Be("a-1");
    }

    [Fact]
    public async Task ShowAsync_NotInitialized_ReturnsNotInitializedError()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NotInitialized);
    }

    [Fact]
    public async Task ShowAsync_NotAGitRepositoryAndInvalidId_ReturnsLocatorError()
    {
        // Arrange
        var git = FakeGit.Create(isBare: false, isInsideGitDir: false, workingTreeRoot: null);
        var sut = new FeatureShowService(git, CreateInitializedRoot());

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, "../x"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NotAGitRepo);
    }

    [Fact]
    public async Task ShowAsync_GitMissingWhileReadingBranch_ReturnsGitNotFound()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var git = FakeGit.InWorkTree(Root);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._))
            .Throws(new GitNotFoundException("git cannot be started"));
        var sut = new FeatureShowService(git, fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, Id: null),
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
    public async Task ShowAsync_FeatureJsonNotReadable_ReturnsIoError()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(FullPath(".shadekit/features/a-1/feature.json")))
            .Throws(new IOException("Disk failure."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            "Disk failure. (.shadekit/features/a-1/feature.json)"));
    }

    [Fact]
    public async Task ShowAsync_FeatureFolderNotListable_ReturnsIoError()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        var directory = A.Fake<IDirectory>(options => options.Wrapping(mockFileSystem.Directory));
        A.CallTo(() => directory.EnumerateFiles(FullPath(".shadekit/features/a-1")))
            .Throws(new UnauthorizedAccessException("Access denied."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.Directory).Returns(directory);
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.ShowAsync(new FeatureShowRequest(StartDirectory, "a-1"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            "Access denied. (.shadekit/features/a-1)"));
    }

    [Fact]
    public async Task ShowAsync_NullRequest_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), CreateInitializedRoot());

        // Act
        var act = () => sut.ShowAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task ShowAsync_NullStartDirectory_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new FeatureShowService(FakeGit.InWorkTree(Root, "main"), CreateInitializedRoot());

        // Act
        var act = () => sut.ShowAsync(new FeatureShowRequest(null!, "a-1"), TestContext.Current.CancellationToken);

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

    private static void AddFeatureFile(MockFileSystem fileSystem, string id, string relativePath)
    {
        fileSystem.AddFile(FullPath($".shadekit/features/{id}/{relativePath}"), new MockFileData("content\n"));
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
