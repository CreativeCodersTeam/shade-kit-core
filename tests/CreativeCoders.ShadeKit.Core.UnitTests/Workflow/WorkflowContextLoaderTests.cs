using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using CreativeCoders.ShadeKit.Core.Workflow;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class WorkflowContextLoaderTests
{
    private const string NoCurrentFeatureMessage =
        "There is no current feature: the current branch and .shadekit/features/current-feature.json name no valid " +
        "feature. Switch to the branch of a feature, or select a feature with 'shade-kit feature set <id>'.";

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src");

    private static readonly string ShadeKitDirectory = MockUnixSupport.Path(@"C:\repo\.shadekit");

    private static readonly string ConfigFile = MockUnixSupport.Path(@"C:\repo\.shadekit\config.json");

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-1")]
    [InlineData("bare", ShadeKitCodes.BareRepo)]
    [InlineData("inside-git-dir", ShadeKitCodes.InsideGitDir)]
    [InlineData("no-repository", ShadeKitCodes.NotAGitRepo)]
    [InlineData("git-missing", ShadeKitCodes.GitNotFound)]
    public async Task LoadAsync_RepositoryCheckFails_ReturnsLocatorError(string scenario, string expectedCode)
    {
        // Arrange
        var git = scenario switch
        {
            "bare" => FakeGit.Create(isBare: true, isInsideGitDir: true, workingTreeRoot: null),
            "inside-git-dir" => FakeGit.Create(isBare: false, isInsideGitDir: true, workingTreeRoot: null),
            "no-repository" => FakeGit.Create(isBare: false, isInsideGitDir: false, workingTreeRoot: null),
            _ => FakeGit.Missing()
        };
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var argumentChecks = 0;
        var sut = new WorkflowContextLoader(git, fileSystem);

        // Act
        var result = await sut.LoadAsync(StartDirectory, () =>
        {
            argumentChecks++;

            return null;
        }, TestContext.Current.CancellationToken);

        // Assert
        result.Context.Should().BeNull();
        result.Warnings.Should().BeEmpty();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(expectedCode);
        result.Error.Message.Should().Contain(StartDirectory);
        argumentChecks.Should().Be(0);
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-2")]
    [InlineData("no-shadekit-directory", ShadeKitCodes.NotInitialized)]
    [InlineData("no-config-file", ShadeKitCodes.NotInitialized)]
    [InlineData("config-is-directory", ShadeKitCodes.NotInitialized)]
    [InlineData("shadekit-is-file", ShadeKitCodes.NotInitialized)]
    [InlineData("invalid-config", null)]
    public async Task LoadAsync_ShadeKitFolderOrConfigMissing_ReturnsNotInitialized(string scenario,
        string? expectedCode)
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        switch (scenario)
        {
            case "no-config-file":
                fileSystem.AddDirectory(ShadeKitDirectory);
                break;
            case "config-is-directory":
                fileSystem.AddDirectory(ConfigFile);
                break;
            case "shadekit-is-file":
                fileSystem.AddFile(ShadeKitDirectory, new MockFileData("not a directory"));
                break;
            case "invalid-config":
                // Only the existence of config.json is checked, not its content.
                fileSystem.AddFile(ConfigFile, new MockFileData("{ not json"));
                FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
                break;
        }

        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new WorkflowContextLoader(FakeGit.InWorkTree(Root, "feature/a-1"), fileSystem);

        // Act
        var result = await sut.LoadAsync(StartDirectory, () => null, TestContext.Current.CancellationToken);

        // Assert
        result.Error?.Code.Should().Be(expectedCode);
        (result.Error is null).Should().Be(expectedCode is null);
        (result.Context is null).Should().Be(expectedCode is not null);
        result.Context?.Feature.Id.Should().Be("a-1");
        result.Warnings.Should().BeEmpty();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-3")]
    public async Task LoadAsync_NoCurrentFeature_FailsWithNoCurrentFeatureAndPassesPointerWarning()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", phase: "spec", completedSteps: ["research"]);
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2", profile: "bugfix", planApproved: true);
        var onMain = new WorkflowContextLoader(FakeGit.InWorkTree(Root, "main"), fileSystem);
        var onBranch = new WorkflowContextLoader(FakeGit.InWorkTree(Root, "feature/a-1"), fileSystem);

        // Act
        var noPointer = await onMain.LoadAsync(StartDirectory, () => null, TestContext.Current.CancellationToken);
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "gh-999-missing" }""");
        var stalePointer = await onMain.LoadAsync(StartDirectory, () => null, TestContext.Current.CancellationToken);
        FeatureFolders.WritePointer(fileSystem, Root, "{ broken");
        var invalidPointer =
            await onMain.LoadAsync(StartDirectory, () => null, TestContext.Current.CancellationToken);
        var byBranch = await onBranch.LoadAsync(StartDirectory, () => null, TestContext.Current.CancellationToken);
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "b-2" }""");
        var byPointer = await onMain.LoadAsync(StartDirectory, () => null, TestContext.Current.CancellationToken);

        // Assert
        noPointer.Context.Should().BeNull();
        noPointer.Error.Should().Be(new ShadeKitError(ShadeKitCodes.NoCurrentFeature, NoCurrentFeatureMessage));
        noPointer.Warnings.Should().BeEmpty();

        stalePointer.Context.Should().BeNull();
        stalePointer.Error.Should().Be(new ShadeKitError(ShadeKitCodes.NoCurrentFeature, NoCurrentFeatureMessage));
        stalePointer.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.StalePointer);

        invalidPointer.Context.Should().BeNull();
        invalidPointer.Error.Should().Be(new ShadeKitError(ShadeKitCodes.NoCurrentFeature, NoCurrentFeatureMessage));
        invalidPointer.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.PointerInvalid);

        byBranch.Error.Should().BeNull();
        byBranch.Warnings.Should().BeEmpty();
        byBranch.Context.Should().NotBeNull();
        byBranch.Context.ResolvedBy.Should().Be(ResolvedBy.Branch);
        byBranch.Context.Repository.Root.Should().Be(Root);
        byBranch.Context.Feature.Id.Should().Be("a-1");
        byBranch.Context.State.Should().BeEquivalentTo(new FeatureState("a-1", "feature", "spec", ["research"],
            PlanApproved: false));
        byBranch.Context.Warnings.Should().BeEmpty();

        byPointer.Error.Should().BeNull();
        byPointer.Context.Should().NotBeNull();
        byPointer.Context.ResolvedBy.Should().Be(ResolvedBy.Pointer);
        byPointer.Context.State.Should().BeEquivalentTo(new FeatureState("b-2", "bugfix", "new", [],
            PlanApproved: true));
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-5")]
    [InlineData("epic", "research", "the field 'profile' is not one of 'feature', 'bugfix'")]
    [InlineData("feature", "publish", "the field 'completedSteps' has the entry 'publish', which is not a step ID")]
    [InlineData("feature", "diagnose-bug",
        "the field 'completedSteps' has the entry 'diagnose-bug', which is not a step of the profile 'feature'")]
    public async Task LoadAsync_InvalidState_FailsWithFeatureInvalid(string profile, string completedStep,
        string expectedProblem)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", phase: "spec", profile: profile,
            completedSteps: [completedStep]);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new WorkflowContextLoader(FakeGit.InWorkTree(Root, "feature/a-1"), fileSystem);

        // Act
        var result = await sut.LoadAsync(StartDirectory, () => null, TestContext.Current.CancellationToken);

        // Assert
        result.Context.Should().BeNull();
        result.Warnings.Should().BeEmpty();
        result.Error.Should().Be(new ShadeKitError(ShadeKitCodes.FeatureInvalid,
            $"The feature 'a-1' is not in a valid state: {expectedProblem}."));
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task LoadAsync_InvalidStateAfterPointerResolution_FailsWithFeatureInvalid()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", phase: "spec", completedSteps: ["publish"]);
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "a-1" }""");
        var sut = new WorkflowContextLoader(FakeGit.InWorkTree(Root, "main"), fileSystem);

        // Act
        var result = await sut.LoadAsync(StartDirectory, () => null, TestContext.Current.CancellationToken);

        // Assert
        result.Context.Should().BeNull();
        result.Warnings.Should().BeEmpty();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(ShadeKitCodes.FeatureInvalid);
    }

    [Fact]
    public async Task LoadAsync_ArgumentCheckFails_ReportsItAfterLocateAndBeforeResolution()
    {
        // Arrange
        var argumentError = new ShadeKitError(ShadeKitCodes.UsageError, "The step 'x' is not a step ID.");
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "gh-999-missing" }""");
        var git = FakeGit.InWorkTree(Root, "main");
        var notInitialized = new MockFileSystem();
        notInitialized.AddDirectory(StartDirectory);
        var sut = new WorkflowContextLoader(git, fileSystem);
        var notInitializedSut = new WorkflowContextLoader(FakeGit.InWorkTree(Root, "main"), notInitialized);

        // Act
        var result = await sut.LoadAsync(StartDirectory, () => argumentError, TestContext.Current.CancellationToken);
        var beforeArgumentCheck = await notInitializedSut.LoadAsync(StartDirectory, () => argumentError,
            TestContext.Current.CancellationToken);

        // Assert
        result.Context.Should().BeNull();
        result.Error.Should().Be(argumentError);
        result.Warnings.Should().BeEmpty();
        A.CallTo(() => git.GetWorkingTreeRootAsync(StartDirectory, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();

        beforeArgumentCheck.Context.Should().BeNull();
        beforeArgumentCheck.Error.Should().NotBeNull();
        beforeArgumentCheck.Error.Code.Should().Be(ShadeKitCodes.NotInitialized);
    }

    [Fact]
    public async Task LoadAsync_GitMissingWhileReadingBranch_ThrowsGitNotFoundException()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        var git = FakeGit.InWorkTree(Root);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._))
            .Throws(new GitNotFoundException("git cannot be started"));
        var sut = new WorkflowContextLoader(git, fileSystem);

        // Act
        var act = () => sut.LoadAsync(StartDirectory, () => null, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<GitNotFoundException>();
    }

    [Fact]
    public async Task LoadAsync_FeatureJsonNotReadable_ThrowsFileOperationExceptionNamingPath()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, "a-1");
        var featureJson = MockUnixSupport.Path(@"C:\repo\.shadekit\features\a-1\feature.json");
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(featureJson))
            .Throws(new IOException("Disk failure."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new WorkflowContextLoader(FakeGit.InWorkTree(Root, "feature/a-1"), fileSystem);

        // Act
        var act = () => sut.LoadAsync(StartDirectory, () => null, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<FileOperationException>())
            .Which.RelativePath.Should().Be(".shadekit/features/a-1/feature.json");
    }

    [Fact]
    public async Task LoadAsync_ValidFeature_PassesCancellationTokenAndChecksArgumentsOnce()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var git = FakeGit.InWorkTree(Root, "feature/a-1");
        var argumentChecks = 0;
        using var cancellation = new CancellationTokenSource();
        var sut = new WorkflowContextLoader(git, fileSystem);

        // Act
        var result = await sut.LoadAsync(StartDirectory, () =>
        {
            argumentChecks++;

            return null;
        }, cancellation.Token);

        // Assert
        result.Context.Should().NotBeNull();
        argumentChecks.Should().Be(1);
        A.CallTo(() => git.GetWorkingTreeRootAsync(StartDirectory, cancellation.Token)).MustHaveHappenedOnceExactly();
        A.CallTo(() => git.GetCurrentBranchAsync(Root, cancellation.Token)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task LoadAsync_NullArguments_ThrowArgumentNullException()
    {
        // Arrange
        var git = A.Fake<IGitClient>();
        var sut = new WorkflowContextLoader(git, CreateInitializedRoot());

        // Act
        var nullStartDirectory = () => sut.LoadAsync(null!, () => null, TestContext.Current.CancellationToken);
        var nullArgumentCheck = () => sut.LoadAsync(StartDirectory, null!, TestContext.Current.CancellationToken);

        // Assert
        await nullStartDirectory.Should().ThrowAsync<ArgumentNullException>();
        await nullArgumentCheck.Should().ThrowAsync<ArgumentNullException>();
        A.CallTo(git).MustNotHaveHappened();
    }

    private static MockFileSystem CreateInitializedRoot()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        fileSystem.AddFile(ConfigFile, new MockFileData("""{ "schemaVersion": 1 }"""));

        return fileSystem;
    }
}
