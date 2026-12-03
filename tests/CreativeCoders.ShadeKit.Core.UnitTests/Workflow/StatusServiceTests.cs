using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using CreativeCoders.ShadeKit.Core.Workflow;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class StatusServiceTests
{
    private const string FeatureId = "20261129-1415-csv-export";

    private const string FeatureBranch = "feature/" + FeatureId;

    private const string FeatureFolder = ".shadekit/features/" + FeatureId;

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src");

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-50")]
    [InlineData("feature", "new", new string[0], false)]
    [InlineData("feature", "spec", new[] { "research" }, false)]
    [InlineData("bugfix", "spec", new[] { "diagnose-bug", "create-spec" }, false)]
    [InlineData("feature", "implement", new[] { "create-spec", "create-dev-plan" }, false)]
    [InlineData("feature", "implement", new[] { "create-spec", "create-dev-plan", "implement-dev-plan" }, true)]
    [InlineData("bugfix", "done", new[] { "create-spec", "create-dev-plan", "implement-dev-plan" }, true)]
    public async Task GetStatusAsync_AnyState_WritesNothingAndDoesNotReadGitUser(string profile, string phase,
        string[] completedSteps, bool planApproved)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase, profile: profile,
            completedSteps: completedSteps, planApproved: planApproved);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root, FeatureBranch);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._))
            .Throws(() => new InvalidOperationException("status must not read the git user."));
        var sut = new StatusService(git, fileSystem);

        // Act
        var envelope = await sut.GetStatusAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Feature.Phase.Should().Be(phase);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-51")]
    public async Task GetStatusAsync_ValidFeature_ReturnsFeatureStepsNextAndSortedFiles()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, "spec", completedSteps: ["research"]);
        AddFeatureFile(fileSystem, "research.md");
        AddFeatureFile(fileSystem, "Z.md");
        AddFeatureFile(fileSystem, ".hidden");
        AddFeatureFile(fileSystem, "checks/definition-of-ready.md");
        FeatureFolders.WriteFeature(fileSystem, Root, "other-1");
        var sut = new StatusService(FakeGit.InWorkTree(Root, FeatureBranch), fileSystem);

        // Act
        var envelope = await sut.GetStatusAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Feature.Should().Be(new FeatureSummary(FeatureId, $"Title of {FeatureId}", "feature", "spec"));
        envelope.Data.ResolvedBy.Should().Be(ResolvedBy.Branch);
        envelope.Data.PlanApproved.Should().BeFalse();
        envelope.Data.Steps.Should().Equal(
            new StatusStep("research", "spec", "shade-kit-research", Done: true),
            new StatusStep("refine", "spec", "shade-kit-refine", Done: false),
            new StatusStep("create-spec", "spec", "shade-kit-spec", Done: false),
            new StatusStep("create-dev-plan", "implement", "shade-kit-plan", Done: false),
            new StatusStep("implement-dev-plan", "implement", "shade-kit-implement", Done: false));
        envelope.Data.Next.Should().Equal(
            new NextSkill("shade-kit-refine", NextSkillKinds.Step, "refine", Recommended: true),
            new NextSkill("shade-kit-research", NextSkillKinds.Step, "research", Recommended: false));
        envelope.Data.Files.Should().Equal(
            $"{FeatureFolder}/.hidden",
            $"{FeatureFolder}/Z.md",
            $"{FeatureFolder}/checks/definition-of-ready.md",
            $"{FeatureFolder}/feature.json",
            $"{FeatureFolder}/request.md",
            $"{FeatureFolder}/research.md");
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:NFR-1")]
    public async Task GetStatusAsync_NestedFiles_ReturnsRepositoryRelativeSlashPaths()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, "spec");
        AddFeatureFile(fileSystem, "checks/nested/definition-of-done.md");
        var sut = new StatusService(FakeGit.InWorkTree(Root, FeatureBranch), fileSystem);

        // Act
        var envelope = await sut.GetStatusAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Files.Should().Equal(
            $"{FeatureFolder}/checks/nested/definition-of-done.md",
            $"{FeatureFolder}/feature.json",
            $"{FeatureFolder}/request.md");
        envelope.Data.Files.Should().AllSatisfy(path =>
        {
            path.Should().NotContain("\\");
            path.Should().NotStartWith("/");
            path.Should().NotContain(Root);
            Path.IsPathRooted(path).Should().BeFalse();
        });
    }

    [Theory]
    [InlineData("{ broken", ShadeKitCodes.PointerInvalid)]
    [InlineData("""{ "schemaVersion": 1, "id": "gh-999-missing" }""", ShadeKitCodes.StalePointer)]
    public async Task GetStatusAsync_NoBranchFeatureAndUnusablePointer_FailsWithNoCurrentFeatureAndPointerWarning(
        string pointerContent, string expectedWarningCode)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, "spec");
        FeatureFolders.WritePointer(fileSystem, Root, pointerContent);
        var sut = new StatusService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.GetStatusAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NoCurrentFeature);
        envelope.Warnings.Select(warning => warning.Code).Should().Equal(expectedWarningCode);
    }

    [Fact]
    public async Task GetStatusAsync_PointerFeature_ReturnsResolvedByPointer()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, "spec");
        FeatureFolders.WritePointer(fileSystem, Root, $$"""{ "schemaVersion": 1, "id": "{{FeatureId}}" }""");
        var sut = new StatusService(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var envelope = await sut.GetStatusAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.ResolvedBy.Should().Be(ResolvedBy.Pointer);
        envelope.Data.Feature.Id.Should().Be(FeatureId);
    }

    [Fact]
    public async Task GetStatusAsync_FeatureFolderNotListable_ReturnsIoError()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, FeatureId, "spec");
        var directory = A.Fake<IDirectory>(options => options.Wrapping(mockFileSystem.Directory));
        A.CallTo(() => directory.EnumerateFiles(FullPath(FeatureFolder)))
            .Throws(new UnauthorizedAccessException("Access denied."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.Directory).Returns(directory);
        var sut = new StatusService(FakeGit.InWorkTree(Root, FeatureBranch), fileSystem);

        // Act
        var envelope = await sut.GetStatusAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError, $"Access denied. ({FeatureFolder})"));
    }

    [Fact]
    public async Task GetStatusAsync_GitMissing_ReturnsGitNotFound()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, "spec");
        var git = FakeGit.InWorkTree(Root);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._))
            .Throws(() => new GitNotFoundException("git cannot be started"));
        var sut = new StatusService(git, fileSystem);

        // Act
        var envelope = await sut.GetStatusAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
    }

    [Fact]
    public async Task GetStatusAsync_NullStartDirectory_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new StatusService(FakeGit.InWorkTree(Root, FeatureBranch), CreateInitializedRoot());

        // Act
        var act = () => sut.GetStatusAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    private static MockFileSystem CreateInitializedRoot()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ \"schemaVersion\": 1 }\n"));

        return fileSystem;
    }

    private static void AddFeatureFile(MockFileSystem fileSystem, string relativePath)
    {
        fileSystem.AddFile(FullPath($"{FeatureFolder}/{relativePath}"), new MockFileData("content\n"));
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
