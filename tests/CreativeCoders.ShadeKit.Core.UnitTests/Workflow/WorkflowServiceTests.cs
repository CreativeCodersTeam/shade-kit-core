using System.IO.Abstractions.TestingHelpers;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using CreativeCoders.ShadeKit.Core.Workflow;
using FakeItEasy;
using Microsoft.Extensions.Time.Testing;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class WorkflowServiceTests
{
    private const string FeatureId = "20261129-1415-csv-export";

    private const string FeatureBranch = "feature/" + FeatureId;

    private const string ExpectedAt = "2026-12-02T10:00:00+01:00";

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src");

    private static readonly string ConfigFile = MockUnixSupport.Path(@"C:\repo\.shadekit\config.json");

    private static readonly string FeatureFile =
        MockUnixSupport.Path(@"C:\repo\.shadekit\features\20261129-1415-csv-export\feature.json");

    private static readonly TimeZoneInfo PlusOneHour =
        TimeZoneInfo.CreateCustomTimeZone("ShadeKit+01:00", TimeSpan.FromHours(1), "UTC+01:00", "UTC+01:00");

    private static readonly GitUser JaneDoe = new GitUser("Jane Doe", "jane@example.com");

    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-12")]
    public async Task EnterPhaseAsync_Success_WritesAtAsLocalTimeWithOffsetInWholeSeconds()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId);
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 9, 0, 0, 789, TimeSpan.Zero));
        time.SetLocalTimeZone(PlusOneHour);
        var sut = new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch, JaneDoe), fileSystem, time);

        // Act
        var envelope = await sut.EnterPhaseAsync(new PhaseEnterRequest(StartDirectory, "spec"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        var history = ReadFeature(fileSystem)["history"]!.AsArray();
        history.Should().ContainSingle();
        history[0]!["at"]!.GetValue<string>().Should().Be(ExpectedAt);
        (await fileSystem.File.ReadAllTextAsync(FeatureFile, TestContext.Current.CancellationToken)).Should()
            .Contain($"\"at\": \"{ExpectedAt}\"");
        envelope.Data!.History.Should().ContainSingle();
        ShadeKitJson.Serialize(envelope.Data.History[0]).Should().Contain($"\"at\": \"{ExpectedAt}\"");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-13")]
    [InlineData(null, "jane@example.com", false)]
    [InlineData("Jane Doe", null, false)]
    [InlineData(null, null, false)]
    [InlineData("Jane Doe", "jane@example.com", true)]
    public async Task EnterPhaseAsync_GitUserIncomplete_WritesByNullAndWarnsGitUserMissing(string? name,
        string? email, bool isComplete)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId);
        var git = FakeGit.InWorkTree(Root, FeatureBranch, new GitUser(name, email));
        var sut = new WorkflowService(git, fileSystem, CreateTime());

        // Act
        var envelope = await sut.EnterPhaseAsync(new PhaseEnterRequest(StartDirectory, "spec"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        var writtenEntry = ReadFeature(fileSystem)["history"]!.AsArray().Single()!;
        var returnedEntry = envelope.Data!.History.Single();
        ReadFeature(fileSystem)["phase"]!.GetValue<string>().Should().Be("spec");

        if (isComplete)
        {
            var expectedBy = new JsonObject { ["name"] = "Jane Doe", ["email"] = "jane@example.com" };
            JsonNode.DeepEquals(writtenEntry["by"], expectedBy).Should().BeTrue();
            JsonNode.DeepEquals(returnedEntry["by"], expectedBy).Should().BeTrue();
            envelope.Warnings.Should().BeEmpty();
        }
        else
        {
            writtenEntry.AsObject().ContainsKey("by").Should().BeTrue();
            writtenEntry["by"].Should().BeNull();
            returnedEntry.ContainsKey("by").Should().BeTrue();
            returnedEntry["by"].Should().BeNull();
            envelope.Warnings.Should().ContainSingle();
            envelope.Warnings[0].Code.Should().Be(ShadeKitCodes.GitUserMissing);
            envelope.Warnings[0].Message.Should().Be(
                "The git user of the repository is incomplete, so the history is written with \"by\": null: set " +
                "user.name and user.email with 'git config user.name <name>' and 'git config user.email <email>'.");
            envelope.Warnings[0].Message.Should().NotContain(Root);
        }
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-40")]
    [InlineData("new")]
    [InlineData("foo")]
    [InlineData("")]
    [InlineData("Spec")]
    public async Task EnterPhaseAsync_PhaseNotEnterable_FailsWithUsageErrorAfterRepositoryChecks(string phase)
    {
        // Arrange
        var expectedError = new ShadeKitError(ShadeKitCodes.UsageError,
            $"The phase '{phase}' is not valid: use spec, implement, or done.");
        var withFeature = CreateInitializedRoot();
        FeatureFolders.WriteFeature(withFeature, Root, FeatureId);
        var withFeatureBefore = FileSystemSnapshot.Capture(withFeature);
        var withoutFeature = CreateInitializedRoot();
        var notInitialized = new MockFileSystem();
        notInitialized.AddDirectory(StartDirectory);
        var request = new PhaseEnterRequest(StartDirectory, phase);
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var onFeature = await new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch), withFeature,
            CreateTime()).EnterPhaseAsync(request, cancellationToken);
        var noCurrentFeature = await new WorkflowService(FakeGit.InWorkTree(Root, "main"), withoutFeature,
            CreateTime()).EnterPhaseAsync(request, cancellationToken);
        var outsideRepository = await new WorkflowService(
            FakeGit.Create(isBare: false, isInsideGitDir: false, workingTreeRoot: null), withFeature,
            CreateTime()).EnterPhaseAsync(request, cancellationToken);
        var uninitialized = await new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch), notInitialized,
            CreateTime()).EnterPhaseAsync(request, cancellationToken);

        // Assert
        onFeature.Ok.Should().BeFalse();
        onFeature.Data.Should().BeNull();
        onFeature.Error.Should().Be(expectedError);
        onFeature.Warnings.Should().BeEmpty();
        FileSystemSnapshot.Capture(withFeature).Should().BeEquivalentTo(withFeatureBefore);

        noCurrentFeature.Error.Should().Be(expectedError);
        noCurrentFeature.Warnings.Should().BeEmpty();

        outsideRepository.Error.Should().NotBeNull();
        outsideRepository.Error.Code.Should().Be(ShadeKitCodes.NotAGitRepo);

        uninitialized.Error.Should().NotBeNull();
        uninitialized.Error.Code.Should().Be(ShadeKitCodes.NotInitialized);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-60")]
    public async Task EnterPhaseAsync_Success_ReturnsNewStateAndOnlyThisCallsEntries()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase: "spec",
            completedSteps: ["research", "create-spec"]);
        var earlierEntry = new JsonObject
        {
            ["at"] = "2026-11-30T08:00:00+01:00",
            ["by"] = null,
            ["action"] = "enter",
            ["from"] = "new",
            ["to"] = "spec"
        };
        AppendHistory(fileSystem, earlierEntry);
        var sut = new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch, JaneDoe), fileSystem, CreateTime());

        // Act
        var envelope = await sut.EnterPhaseAsync(new PhaseEnterRequest(StartDirectory, "implement"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        var data = envelope.Data!;
        data.Id.Should().Be(FeatureId);
        data.Phase.Should().Be("implement");
        data.CompletedSteps.Should().Equal("research", "create-spec");
        data.PlanApproved.Should().BeFalse();
        var expectedEntry = new JsonObject
        {
            ["at"] = ExpectedAt,
            ["by"] = new JsonObject { ["name"] = "Jane Doe", ["email"] = "jane@example.com" },
            ["action"] = "approve",
            ["from"] = "spec",
            ["to"] = "implement"
        };
        data.History.Should().ContainSingle();
        JsonNode.DeepEquals(JsonNode.Parse(ShadeKitJson.Serialize(data.History[0])), expectedEntry).Should()
            .BeTrue();

        var written = ReadFeature(fileSystem);
        written["phase"]!.GetValue<string>().Should().Be("implement");
        var history = written["history"]!.AsArray();
        history.Should().HaveCount(2);
        JsonNode.DeepEquals(history[0], earlierEntry).Should().BeTrue();
        JsonNode.DeepEquals(history[1], expectedEntry).Should().BeTrue();
    }

    [Fact]
    public async Task EnterPhaseAsync_RuleRefusesCall_FailsWithRuleErrorAndWritesNothing()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase: "spec", completedSteps: ["research"]);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root, FeatureBranch, JaneDoe);
        var sut = new WorkflowService(git, fileSystem, CreateTime());

        // Act
        var notNext = await sut.EnterPhaseAsync(new PhaseEnterRequest(StartDirectory, "done"),
            TestContext.Current.CancellationToken);
        var stepMissing = await sut.EnterPhaseAsync(new PhaseEnterRequest(StartDirectory, "implement"),
            TestContext.Current.CancellationToken);

        // Assert
        notNext.Ok.Should().BeFalse();
        notNext.Error.Should().NotBeNull();
        notNext.Error.Code.Should().Be(ShadeKitCodes.PhaseTransitionInvalid);
        notNext.Warnings.Should().BeEmpty();
        stepMissing.Error.Should().NotBeNull();
        stepMissing.Error.Code.Should().Be(ShadeKitCodes.StepRequired);
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task EnterPhaseAsync_NoCurrentFeatureWithStalePointer_FailsAndPassesResolutionWarning()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WritePointer(fileSystem, Root, """{ "schemaVersion": 1, "id": "gh-999-missing" }""");
        var sut = new WorkflowService(FakeGit.InWorkTree(Root, "main"), fileSystem, CreateTime());

        // Act
        var envelope = await sut.EnterPhaseAsync(new PhaseEnterRequest(StartDirectory, "spec"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.NoCurrentFeature);
        envelope.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.StalePointer);
    }

    [Fact]
    public async Task EnterPhaseAsync_GitMissingWhileReadingUser_FailsWithGitNotFoundAndWritesNothing()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root, FeatureBranch);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._))
            .Throws(new GitNotFoundException("git cannot be started"));
        var sut = new WorkflowService(git, fileSystem, CreateTime());

        // Act
        var envelope = await sut.EnterPhaseAsync(new PhaseEnterRequest(StartDirectory, "spec"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task EnterPhaseAsync_FeatureJsonWriteFails_FailsWithIoErrorNamingPath()
    {
        // Arrange
        var mockFileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(mockFileSystem, Root, FeatureId);
        var fileSystem = FaultyFileSystem.FailOnWriteTo(mockFileSystem, FeatureFile);
        var sut = new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch), fileSystem, CreateTime());

        // Act
        var envelope = await sut.EnterPhaseAsync(new PhaseEnterRequest(StartDirectory, "spec"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.IoError);
        envelope.Error.Message.Should().Contain($".shadekit/features/{FeatureId}/feature.json");
        envelope.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task EnterPhaseAsync_ValidRequest_ReadsGitUserOfRepositoryRootWithCancellationToken()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId);
        var git = FakeGit.InWorkTree(Root, FeatureBranch);
        using var cancellation = new CancellationTokenSource();
        var sut = new WorkflowService(git, fileSystem, CreateTime());

        // Act
        await sut.EnterPhaseAsync(new PhaseEnterRequest(StartDirectory, "spec"), cancellation.Token);

        // Assert
        A.CallTo(() => git.GetUserAsync(Root, cancellation.Token)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task EnterPhaseAsync_NullRequest_ThrowsArgumentNullException()
    {
        // Arrange
        var git = A.Fake<IGitClient>();
        var sut = new WorkflowService(git, CreateInitializedRoot(), CreateTime());

        // Act
        var nullRequest = () => sut.EnterPhaseAsync(null!, TestContext.Current.CancellationToken);
        var nullStartDirectory = () => sut.EnterPhaseAsync(new PhaseEnterRequest(null!, "spec"),
            TestContext.Current.CancellationToken);

        // Assert
        await nullRequest.Should().ThrowAsync<ArgumentNullException>();
        await nullStartDirectory.Should().ThrowAsync<ArgumentNullException>();
        A.CallTo(git).MustNotHaveHappened();
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-12")]
    public async Task StepDoneAsync_ResetsApproval_WritesBothEntriesWithSameAt()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase: "implement",
            completedSteps: ["research", "create-spec", "create-dev-plan", "implement-dev-plan"], planApproved: true);
        WriteArtifact(fileSystem, "plan.md", "# Plan\n");
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 9, 0, 0, 789, TimeSpan.Zero))
        {
            // Every reading moves the clock, so entries that read it on their own get different times.
            AutoAdvanceAmount = TimeSpan.FromSeconds(1)
        };
        time.SetLocalTimeZone(PlusOneHour);
        var sut = new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch, JaneDoe), fileSystem, time);

        // Act
        var envelope = await sut.StepDoneAsync(new StepDoneRequest(StartDirectory, "create-dev-plan"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.PlanApprovalReset);
        var expectedBy = new JsonObject { ["name"] = "Jane Doe", ["email"] = "jane@example.com" };
        var expectedStepEntry = new JsonObject
        {
            ["at"] = ExpectedAt,
            ["by"] = expectedBy.DeepClone(),
            ["action"] = "step",
            ["step"] = "create-dev-plan"
        };
        var expectedResetEntry = new JsonObject
        {
            ["at"] = ExpectedAt,
            ["by"] = expectedBy.DeepClone(),
            ["action"] = "reset-plan-approval",
            ["removedSteps"] = new JsonArray("implement-dev-plan")
        };

        var written = ReadFeature(fileSystem);
        written["planApproved"]!.GetValue<bool>().Should().BeFalse();
        written["completedSteps"]!.AsArray().Select(step => step!.GetValue<string>()).Should()
            .Equal("research", "create-spec", "create-dev-plan");
        var history = written["history"]!.AsArray();
        history.Should().HaveCount(2);
        JsonNode.DeepEquals(history[0], expectedStepEntry).Should().BeTrue();
        JsonNode.DeepEquals(history[1], expectedResetEntry).Should().BeTrue();

        var data = envelope.Data!;
        data.Id.Should().Be(FeatureId);
        data.Phase.Should().Be("implement");
        data.CompletedSteps.Should().Equal("research", "create-spec", "create-dev-plan");
        data.PlanApproved.Should().BeFalse();
        data.History.Should().HaveCount(2);
        JsonNode.DeepEquals(JsonNode.Parse(ShadeKitJson.Serialize(data.History[0])), expectedStepEntry).Should()
            .BeTrue();
        JsonNode.DeepEquals(JsonNode.Parse(ShadeKitJson.Serialize(data.History[1])), expectedResetEntry).Should()
            .BeTrue();
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-14")]
    public async Task WritingCommands_PreconditionFails_LeaveFilesUnchanged()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase: "implement",
            completedSteps: ["research", "create-spec", "create-dev-plan"]);
        WriteArtifact(fileSystem, "plan.md", "");
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root, FeatureBranch, JaneDoe);
        var sut = new WorkflowService(git, fileSystem, CreateTime());
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var stepDone = await sut.StepDoneAsync(new StepDoneRequest(StartDirectory, "create-dev-plan"),
            cancellationToken);
        var approvePlan = await sut.ApprovePlanAsync(StartDirectory, cancellationToken);
        var enterPhase = await sut.EnterPhaseAsync(new PhaseEnterRequest(StartDirectory, "done"), cancellationToken);

        // Assert
        var expectedArtifactMessage =
            $"needs the artifact '.shadekit/features/{FeatureId}/plan.md', which is missing or empty.";
        stepDone.Ok.Should().BeFalse();
        stepDone.Data.Should().BeNull();
        stepDone.Error.Should().NotBeNull();
        stepDone.Error.Code.Should().Be(ShadeKitCodes.ArtifactMissing);
        stepDone.Error.Message.Should().EndWith(expectedArtifactMessage);
        stepDone.Warnings.Should().BeEmpty();

        approvePlan.Ok.Should().BeFalse();
        approvePlan.Data.Should().BeNull();
        approvePlan.Error.Should().NotBeNull();
        approvePlan.Error.Code.Should().Be(ShadeKitCodes.ArtifactMissing);
        approvePlan.Error.Message.Should().EndWith(expectedArtifactMessage);
        approvePlan.Warnings.Should().BeEmpty();

        enterPhase.Ok.Should().BeFalse();
        enterPhase.Data.Should().BeNull();
        enterPhase.Error.Should().NotBeNull();
        enterPhase.Error.Code.Should().Be(ShadeKitCodes.StepRequired);
        enterPhase.Warnings.Should().BeEmpty();

        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-20")]
    [InlineData("foo")]
    [InlineData("")]
    [InlineData("Research")]
    public async Task StepDoneAsync_UnknownStep_FailsWithUsageErrorAfterRepositoryChecks(string step)
    {
        // Arrange
        var expectedError = new ShadeKitError(ShadeKitCodes.UsageError,
            $"The step '{step}' is not valid: use research, refine, diagnose-bug, create-spec, create-dev-plan, " +
            "or implement-dev-plan.");
        var withFeature = CreateInitializedRoot();
        FeatureFolders.WriteFeature(withFeature, Root, FeatureId);
        var withFeatureBefore = FileSystemSnapshot.Capture(withFeature);
        var withoutFeature = CreateInitializedRoot();
        var notInitialized = new MockFileSystem();
        notInitialized.AddDirectory(StartDirectory);
        var request = new StepDoneRequest(StartDirectory, step);
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var onFeature = await new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch), withFeature,
            CreateTime()).StepDoneAsync(request, cancellationToken);
        var noCurrentFeature = await new WorkflowService(FakeGit.InWorkTree(Root, "main"), withoutFeature,
            CreateTime()).StepDoneAsync(request, cancellationToken);
        var outsideRepository = await new WorkflowService(
            FakeGit.Create(isBare: false, isInsideGitDir: false, workingTreeRoot: null), withFeature,
            CreateTime()).StepDoneAsync(request, cancellationToken);
        var uninitialized = await new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch), notInitialized,
            CreateTime()).StepDoneAsync(request, cancellationToken);

        // Assert
        onFeature.Ok.Should().BeFalse();
        onFeature.Data.Should().BeNull();
        onFeature.Error.Should().Be(expectedError);
        onFeature.Warnings.Should().BeEmpty();
        FileSystemSnapshot.Capture(withFeature).Should().BeEquivalentTo(withFeatureBefore);

        noCurrentFeature.Error.Should().Be(expectedError);
        noCurrentFeature.Warnings.Should().BeEmpty();

        outsideRepository.Error.Should().NotBeNull();
        outsideRepository.Error.Code.Should().Be(ShadeKitCodes.NotAGitRepo);

        uninitialized.Error.Should().NotBeNull();
        uninitialized.Error.Code.Should().Be(ShadeKitCodes.NotInitialized);
    }

    [Fact]
    public async Task StepDoneAsync_StepAllowedWithoutReset_WritesOneStepEntryAndNoWarning()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase: "spec");
        WriteArtifact(fileSystem, "research.md", "#");
        var sut = new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch, JaneDoe), fileSystem, CreateTime());

        // Act
        var envelope = await sut.StepDoneAsync(new StepDoneRequest(StartDirectory, "research"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        var expectedEntry = new JsonObject
        {
            ["at"] = ExpectedAt,
            ["by"] = new JsonObject { ["name"] = "Jane Doe", ["email"] = "jane@example.com" },
            ["action"] = "step",
            ["step"] = "research"
        };
        var written = ReadFeature(fileSystem);
        written["completedSteps"]!.AsArray().Select(step => step!.GetValue<string>()).Should().Equal("research");
        written["planApproved"]!.GetValue<bool>().Should().BeFalse();
        JsonNode.DeepEquals(written["history"], new JsonArray(expectedEntry.DeepClone())).Should().BeTrue();
        var data = envelope.Data!;
        data.Phase.Should().Be("spec");
        data.CompletedSteps.Should().Equal("research");
        data.PlanApproved.Should().BeFalse();
        data.History.Should().ContainSingle();
        JsonNode.DeepEquals(JsonNode.Parse(ShadeKitJson.Serialize(data.History[0])), expectedEntry).Should()
            .BeTrue();
    }

    [Fact]
    public async Task ApprovePlanAsync_PlanPresent_ApprovesAndWritesOneApprovePlanEntry()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase: "implement",
            completedSteps: ["research", "create-spec", "create-dev-plan"]);
        WriteArtifact(fileSystem, "plan.md", "# Plan\n");
        var sut = new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch, JaneDoe), fileSystem, CreateTime());

        // Act
        var envelope = await sut.ApprovePlanAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        var expectedEntry = new JsonObject
        {
            ["at"] = ExpectedAt,
            ["by"] = new JsonObject { ["name"] = "Jane Doe", ["email"] = "jane@example.com" },
            ["action"] = "approve-plan"
        };
        var written = ReadFeature(fileSystem);
        written["planApproved"]!.GetValue<bool>().Should().BeTrue();
        written["phase"]!.GetValue<string>().Should().Be("implement");
        JsonNode.DeepEquals(written["history"], new JsonArray(expectedEntry.DeepClone())).Should().BeTrue();
        var data = envelope.Data!;
        data.PlanApproved.Should().BeTrue();
        data.CompletedSteps.Should().Equal("research", "create-spec", "create-dev-plan");
        data.History.Should().ContainSingle();
        JsonNode.DeepEquals(JsonNode.Parse(ShadeKitJson.Serialize(data.History[0])), expectedEntry).Should()
            .BeTrue();
    }

    [Fact]
    public async Task WritingCommands_ArtifactFileMissing_FailWithArtifactMissingAndWriteNothing()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase: "implement",
            completedSteps: ["research", "create-spec", "create-dev-plan"]);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch, JaneDoe), fileSystem, CreateTime());
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var stepDone = await sut.StepDoneAsync(new StepDoneRequest(StartDirectory, "create-dev-plan"),
            cancellationToken);
        var approvePlan = await sut.ApprovePlanAsync(StartDirectory, cancellationToken);

        // Assert
        stepDone.Error.Should().NotBeNull();
        stepDone.Error.Code.Should().Be(ShadeKitCodes.ArtifactMissing);
        approvePlan.Error.Should().NotBeNull();
        approvePlan.Error.Code.Should().Be(ShadeKitCodes.ArtifactMissing);
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task StepDoneAsync_ArtifactLinkLeadsOutsideRoot_FailsWithIoErrorAndWritesNothing()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase: "spec");
        var outsideFile = MockUnixSupport.Path(@"C:\outside\research.md");
        fileSystem.AddFile(outsideFile, new MockFileData("# Research\n"));
        fileSystem.File.CreateSymbolicLink(
            MockUnixSupport.Path($@"C:\repo\.shadekit\features\{FeatureId}\research.md"), outsideFile);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root, FeatureBranch, JaneDoe);
        var sut = new WorkflowService(git, fileSystem, CreateTime());

        // Act
        var envelope = await sut.StepDoneAsync(new StepDoneRequest(StartDirectory, "research"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.IoError);
        envelope.Error.Message.Should().EndWith($"(.shadekit/features/{FeatureId}/research.md)");
        envelope.Warnings.Should().BeEmpty();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task StepDoneAsync_GitMissingWhileReadingUser_FailsWithGitNotFoundAndWritesNothing()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase: "spec");
        WriteArtifact(fileSystem, "research.md", "# Research\n");
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root, FeatureBranch);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._))
            .Throws(new GitNotFoundException("git cannot be started"));
        var sut = new WorkflowService(git, fileSystem, CreateTime());

        // Act
        var envelope = await sut.StepDoneAsync(new StepDoneRequest(StartDirectory, "research"),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
        envelope.Warnings.Should().BeEmpty();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task ApprovePlanAsync_GitMissingWhileReadingUser_FailsWithGitNotFoundAndWritesNothing()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, FeatureId, phase: "implement",
            completedSteps: ["research", "create-spec", "create-dev-plan"]);
        WriteArtifact(fileSystem, "plan.md", "# Plan\n");
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root, FeatureBranch);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._))
            .Throws(new GitNotFoundException("git cannot be started"));
        var sut = new WorkflowService(git, fileSystem, CreateTime());

        // Act
        var envelope = await sut.ApprovePlanAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
        envelope.Warnings.Should().BeEmpty();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task StepDoneAndApprovePlan_NullArguments_ThrowArgumentNullException()
    {
        // Arrange
        var git = A.Fake<IGitClient>();
        var sut = new WorkflowService(git, CreateInitializedRoot(), CreateTime());
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var nullRequest = () => sut.StepDoneAsync(null!, cancellationToken);
        var nullStartDirectory = () => sut.StepDoneAsync(new StepDoneRequest(null!, "research"), cancellationToken);
        var nullApproveStartDirectory = () => sut.ApprovePlanAsync(null!, cancellationToken);

        // Assert
        await nullRequest.Should().ThrowAsync<ArgumentNullException>();
        await nullStartDirectory.Should().ThrowAsync<ArgumentNullException>();
        await nullApproveStartDirectory.Should().ThrowAsync<ArgumentNullException>();
        A.CallTo(git).MustNotHaveHappened();
    }

    private static void WriteArtifact(MockFileSystem fileSystem, string fileName, string content)
    {
        fileSystem.AddFile(MockUnixSupport.Path($@"C:\repo\.shadekit\features\{FeatureId}\{fileName}"),
            new MockFileData(content));
    }

    private static MockFileSystem CreateInitializedRoot()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        fileSystem.AddFile(ConfigFile, new MockFileData("""{ "schemaVersion": 1 }"""));

        return fileSystem;
    }

    private static FakeTimeProvider CreateTime()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero));
        time.SetLocalTimeZone(PlusOneHour);

        return time;
    }

    private static JsonObject ReadFeature(MockFileSystem fileSystem)
    {
        return JsonNode.Parse(fileSystem.File.ReadAllText(FeatureFile))!.AsObject();
    }

    private static void AppendHistory(MockFileSystem fileSystem, JsonObject entry)
    {
        var document = ReadFeature(fileSystem);
        document["history"]!.AsArray().Add(entry.DeepClone());
        FeatureFolders.WriteRaw(fileSystem, Root, FeatureId, ShadeKitJson.Serialize(document));
    }
}
