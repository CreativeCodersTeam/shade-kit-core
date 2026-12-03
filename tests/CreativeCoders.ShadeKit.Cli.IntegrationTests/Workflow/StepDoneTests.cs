using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;
using Microsoft.Extensions.Time.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Workflow;

public class StepDoneTests
{
    private const string FeatureId = "a-1";

    private const string FeatureFolder = $".shadekit/features/{FeatureId}";

    private const string FeatureFile = $"{FeatureFolder}/feature.json";

    // The default clock of InProcessWorkflow: 2026-12-02 10:00 in UTC+01:00.
    private const string ExpectedAt = "2026-12-02T10:00:00+01:00";

    [Theory]
    [Trait("Requirement", "cli-phase-commands:AC-4")]
    [InlineData("bugfix", "spec", "research")]
    [InlineData("feature", "new", "create-spec")]
    [InlineData("bugfix", "new", "create-spec")]
    public async Task StepDone_StepNotOfPhaseOrProfile_FailsWithStepNotAllowed(string profile, string phase,
        string step)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase, profile: profile);
        // The artifacts of both steps are present, so only the step check can refuse the call.
        await repository.WriteAsync($"{FeatureFolder}/research.md", "Research\n");
        await repository.WriteAsync($"{FeatureFolder}/spec.md", "Spec\n");
        var before = await repository.ReadBytesAsync(FeatureFile);

        // Act
        var envelope = await InProcessWorkflow.StepDoneAsync(new StepDoneRequest(repository.Root, step));

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.StepNotAllowed);
        envelope.Error.Message.Should().Be($"The feature '{FeatureId}' is in phase '{phase}' with profile " +
                                           $"'{profile}'; the step '{step}' is not a step of this phase.");
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Failure);
        (await repository.ReadBytesAsync(FeatureFile)).Should().Equal(before);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-5")]
    public async Task StepDoneResearch_MissingEmptyOrPresentArtifact_FailsOrRecordsStep()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "spec");
        var request = new StepDoneRequest(repository.Root, "research");
        var before = await repository.ReadBytesAsync(FeatureFile);

        // Act
        var missing = await InProcessWorkflow.StepDoneAsync(request);
        var afterMissing = await repository.ReadBytesAsync(FeatureFile);
        await repository.WriteAsync($"{FeatureFolder}/research.md", Array.Empty<byte>());
        var empty = await InProcessWorkflow.StepDoneAsync(request);
        var afterEmpty = await repository.ReadBytesAsync(FeatureFile);
        await repository.WriteAsync($"{FeatureFolder}/research.md", "Research\n");
        var present = await InProcessWorkflow.StepDoneAsync(request);

        // Assert
        var expectedMessage = $"The step 'research' needs the artifact '{FeatureFolder}/research.md', which is " +
                              "missing or empty.";

        foreach (var failed in new[] { missing, empty })
        {
            failed.Ok.Should().BeFalse();
            failed.Data.Should().BeNull();
            failed.Error.Should().NotBeNull();
            failed.Error.Code.Should().Be(ShadeKitCodes.ArtifactMissing);
            failed.Error.Message.Should().Be(expectedMessage);
            ShadeKitExitCodes.For(failed.Error).Should().Be(ShadeKitExitCodes.Failure);
        }

        afterMissing.Should().Equal(before);
        afterEmpty.Should().Equal(before);

        var expectedEntry = StepEntry("research");
        present.Ok.Should().BeTrue();
        present.Error.Should().BeNull();
        present.Warnings.Should().BeEmpty();
        ShadeKitExitCodes.For(present.Error).Should().Be(ShadeKitExitCodes.Success);
        present.Data.Should().NotBeNull();
        present.Data.Id.Should().Be(FeatureId);
        present.Data.Phase.Should().Be("spec");
        present.Data.CompletedSteps.Should().Equal("research");
        present.Data.PlanApproved.Should().BeFalse();
        present.Data.History.Should().ContainSingle();
        AssertJsonEqual(present.Data.History[0], expectedEntry);

        var feature = await ReadFeatureAsync(repository);
        feature["phase"]!.GetValue<string>().Should().Be("spec");
        CompletedSteps(feature).Should().Equal("research");
        var history = feature["history"]!.AsArray();
        history.Should().ContainSingle();
        AssertJsonEqual(history[0]!.AsObject(), expectedEntry);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-6")]
    public async Task StepDoneRefine_Again_KeepsStepsAndAppendsSecondEntry()
    {
        // Arrange
        // refine is done and is followed by research, so appending it again would change the order.
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "spec",
            completedSteps: ["refine", "research"]);
        var request = new StepDoneRequest(repository.Root, "refine");

        // Act
        var first = await InProcessWorkflow.StepDoneAsync(request);
        var second = await InProcessWorkflow.StepDoneAsync(request);

        // Assert
        var expectedEntry = StepEntry("refine");

        foreach (var envelope in new[] { first, second })
        {
            envelope.Ok.Should().BeTrue();
            envelope.Error.Should().BeNull();
            envelope.Warnings.Should().BeEmpty();
            envelope.Data.Should().NotBeNull();
            envelope.Data.CompletedSteps.Should().Equal("refine", "research");
            envelope.Data.History.Should().ContainSingle();
            AssertJsonEqual(envelope.Data.History[0], expectedEntry);
        }

        var feature = await ReadFeatureAsync(repository);
        feature["phase"]!.GetValue<string>().Should().Be("spec");
        CompletedSteps(feature).Should().Equal("refine", "research");
        var history = feature["history"]!.AsArray();
        history.Should().HaveCount(2);
        AssertJsonEqual(history[0]!.AsObject(), expectedEntry);
        AssertJsonEqual(history[1]!.AsObject(), expectedEntry);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-9")]
    public async Task StepDoneImplementDevPlan_PlanNotApproved_FailsEvenWithVerification()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "implement",
            completedSteps: ["create-spec", "create-dev-plan"], planApproved: false);
        await repository.WriteAsync($"{FeatureFolder}/plan.md", "Plan\n");
        await repository.WriteAsync($"{FeatureFolder}/verification.md", "Verification\n");
        var before = await repository.ReadBytesAsync(FeatureFile);

        // Act
        var envelope =
            await InProcessWorkflow.StepDoneAsync(new StepDoneRequest(repository.Root, "implement-dev-plan"));

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.PlanNotApproved);
        envelope.Error.Message.Should().Contain("'implement-dev-plan'").And.Contain($"'{FeatureId}'");
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Failure);
        (await repository.ReadBytesAsync(FeatureFile)).Should().Equal(before);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-10")]
    public async Task StepDoneCreateDevPlan_AfterApprovalAndImplementation_ResetsAndBlocksDone()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "implement",
            completedSteps: ["create-spec", "create-dev-plan", "implement-dev-plan"], planApproved: true);
        await repository.WriteAsync($"{FeatureFolder}/plan.md", "Plan\n");
        await repository.WriteAsync($"{FeatureFolder}/verification.md", "Verification\n");
        // The clock moves one second on every reading, so entries that read it twice would get different times.
        var time = CreateAdvancingTime();

        // Act
        var envelope =
            await InProcessWorkflow.StepDoneAsync(new StepDoneRequest(repository.Root, "create-dev-plan"), time);
        var afterReset = await repository.ReadBytesAsync(FeatureFile);
        var enterDone = await InProcessWorkflow.EnterPhaseAsync(new PhaseEnterRequest(repository.Root, "done"));

        // Assert
        var expectedStepEntry = StepEntry("create-dev-plan");
        var expectedResetEntry = new JsonObject
        {
            ["at"] = ExpectedAt,
            ["by"] = WithGitUser(),
            ["action"] = "reset-plan-approval",
            ["removedSteps"] = new JsonArray("implement-dev-plan")
        };

        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Success);
        envelope.Warnings.Should().ContainSingle();
        envelope.Warnings[0].Code.Should().Be(ShadeKitCodes.PlanApprovalReset);
        envelope.Warnings[0].Message.Should().Contain("'implement-dev-plan'");
        envelope.Data.Should().NotBeNull();
        envelope.Data.Phase.Should().Be("implement");
        envelope.Data.CompletedSteps.Should().Equal("create-spec", "create-dev-plan");
        envelope.Data.PlanApproved.Should().BeFalse();
        envelope.Data.History.Should().HaveCount(2);
        AssertJsonEqual(envelope.Data.History[0], expectedStepEntry);
        AssertJsonEqual(envelope.Data.History[1], expectedResetEntry);

        var feature = JsonNode.Parse(afterReset)!.AsObject();
        feature["phase"]!.GetValue<string>().Should().Be("implement");
        CompletedSteps(feature).Should().Equal("create-spec", "create-dev-plan");
        feature["planApproved"]!.GetValue<bool>().Should().BeFalse();
        var history = feature["history"]!.AsArray();
        history.Should().HaveCount(2);
        AssertJsonEqual(history[0]!.AsObject(), expectedStepEntry);
        AssertJsonEqual(history[1]!.AsObject(), expectedResetEntry);

        enterDone.Ok.Should().BeFalse();
        enterDone.Data.Should().BeNull();
        enterDone.Error.Should().NotBeNull();
        enterDone.Error.Code.Should().Be(ShadeKitCodes.StepRequired);
        enterDone.Error.Message.Should().Contain("'implement-dev-plan'");
        ShadeKitExitCodes.For(enterDone.Error).Should().Be(ShadeKitExitCodes.Failure);
        (await repository.ReadBytesAsync(FeatureFile)).Should().Equal(afterReset);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-11")]
    public async Task StepDoneCreateDevPlan_FirstTime_AppendsOnlyStepEntryWithoutWarning()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "implement",
            completedSteps: ["create-spec"], planApproved: false);
        await repository.WriteAsync($"{FeatureFolder}/plan.md", "Plan\n");

        // Act
        var envelope =
            await InProcessWorkflow.StepDoneAsync(new StepDoneRequest(repository.Root, "create-dev-plan"));

        // Assert
        var expectedEntry = StepEntry("create-dev-plan");
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Success);
        envelope.Data.Should().NotBeNull();
        envelope.Data.Phase.Should().Be("implement");
        envelope.Data.CompletedSteps.Should().Equal("create-spec", "create-dev-plan");
        envelope.Data.PlanApproved.Should().BeFalse();
        envelope.Data.History.Should().ContainSingle();
        AssertJsonEqual(envelope.Data.History[0], expectedEntry);

        var feature = await ReadFeatureAsync(repository);
        CompletedSteps(feature).Should().Equal("create-spec", "create-dev-plan");
        feature["planApproved"]!.GetValue<bool>().Should().BeFalse();
        var history = feature["history"]!.AsArray();
        history.Should().ContainSingle();
        AssertJsonEqual(history[0]!.AsObject(), expectedEntry);
    }

    private static async Task<TempGitRepository> CreateRepositoryWithCurrentFeatureAsync(string phase,
        string profile = "feature", IReadOnlyList<string>? completedSteps = null, bool planApproved = false)
    {
        var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        try
        {
            await FeatureFixtures.WriteFeatureAsync(repository, FeatureId, phase, profile: profile,
                completedSteps: completedSteps, planApproved: planApproved);
            await FeatureFixtures.WritePointerAsync(repository,
                $$"""{ "schemaVersion": 1, "id": "{{FeatureId}}" }""");

            return repository;
        }
        catch
        {
            repository.Dispose();
            throw;
        }
    }

    private static FakeTimeProvider CreateAdvancingTime()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero))
        {
            AutoAdvanceAmount = TimeSpan.FromSeconds(1)
        };
        time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("ShadeKit+01:00", TimeSpan.FromHours(1),
            "UTC+01:00", "UTC+01:00"));

        return time;
    }

    private static JsonObject WithGitUser()
    {
        return new JsonObject { ["name"] = FeatureFixtures.UserName, ["email"] = FeatureFixtures.UserEmail };
    }

    private static JsonObject StepEntry(string step)
    {
        return new JsonObject
        {
            ["at"] = ExpectedAt,
            ["by"] = WithGitUser(),
            ["action"] = "step",
            ["step"] = step
        };
    }

    private static async Task<JsonObject> ReadFeatureAsync(TempGitRepository repository)
    {
        return JsonNode.Parse(await repository.ReadBytesAsync(FeatureFile))!.AsObject();
    }

    private static IEnumerable<string> CompletedSteps(JsonObject feature)
    {
        return feature["completedSteps"]!.AsArray().Select(step => step!.GetValue<string>());
    }

    private static void AssertJsonEqual(JsonObject actual, JsonObject expected)
    {
        // Comparing the JSON text as SHADE Kit writes it also checks the order of the properties; a typed value such
        // as the DateTimeOffset of "at" is compared as the text it is written as.
        ShadeKitJson.Serialize(actual).Should().Be(ShadeKitJson.Serialize(expected));
    }
}
