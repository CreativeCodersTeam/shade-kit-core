using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Workflow;

public class PlanApproveTests
{
    private const string FeatureId = "a-1";

    private const string FeatureFolder = $".shadekit/features/{FeatureId}";

    private const string FeatureFile = $"{FeatureFolder}/feature.json";

    // The default clock of InProcessWorkflow: 2026-12-02 10:00 in UTC+01:00.
    private const string ExpectedAt = "2026-12-02T10:00:00+01:00";

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-8")]
    public async Task PlanApprove_EachPrecondition_FailsWithCodeOrApprovesAgain()
    {
        // Arrange
        // plan.md is present from the start, so the phase check and the step check are the only reasons to refuse.
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "spec",
            completedSteps: ["create-spec"]);
        await repository.WriteAsync($"{FeatureFolder}/plan.md", "Plan\n");

        // Act
        var inSpec = await ApproveAndCompareAsync(repository);

        await FeatureFixtures.WriteFeatureAsync(repository, FeatureId, phase: "implement",
            completedSteps: ["create-spec"]);
        var withoutCreateDevPlan = await ApproveAndCompareAsync(repository);

        await FeatureFixtures.WriteFeatureAsync(repository, FeatureId, phase: "implement",
            completedSteps: ["create-spec", "create-dev-plan"]);
        File.Delete(repository.PathOf($"{FeatureFolder}/plan.md"));
        var planMissing = await ApproveAndCompareAsync(repository);

        await repository.WriteAsync($"{FeatureFolder}/plan.md", Array.Empty<byte>());
        var planEmpty = await ApproveAndCompareAsync(repository);

        await repository.WriteAsync($"{FeatureFolder}/plan.md", "Plan\n");
        var first = await InProcessWorkflow.ApprovePlanAsync(repository.Root);
        var afterFirst = await ReadFeatureAsync(repository);
        var second = await InProcessWorkflow.ApprovePlanAsync(repository.Root);

        // Assert
        AssertRefused(inSpec, ShadeKitCodes.WrongPhase,
            $"Approving the development plan needs phase 'implement'; the feature '{FeatureId}' is in phase 'spec'.");
        AssertRefused(withoutCreateDevPlan, ShadeKitCodes.StepRequired,
            "Approving the development plan needs the step 'create-dev-plan', which is not completed for the " +
            $"feature '{FeatureId}'.");

        var artifactMissingMessage =
            $"Approving the development plan needs the artifact '{FeatureFolder}/plan.md', which is missing or empty.";
        AssertRefused(planMissing, ShadeKitCodes.ArtifactMissing, artifactMissingMessage);
        AssertRefused(planEmpty, ShadeKitCodes.ArtifactMissing, artifactMissingMessage);

        var expectedEntry = new JsonObject
        {
            ["at"] = ExpectedAt,
            ["by"] = new JsonObject { ["name"] = FeatureFixtures.UserName, ["email"] = FeatureFixtures.UserEmail },
            ["action"] = "approve-plan"
        };

        foreach (var envelope in new[] { first, second })
        {
            envelope.Ok.Should().BeTrue();
            envelope.Error.Should().BeNull();
            envelope.Warnings.Should().BeEmpty();
            ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Success);
            envelope.Data.Should().NotBeNull();
            envelope.Data.Id.Should().Be(FeatureId);
            envelope.Data.Phase.Should().Be("implement");
            envelope.Data.CompletedSteps.Should().Equal("create-spec", "create-dev-plan");
            envelope.Data.PlanApproved.Should().BeTrue();
            envelope.Data.History.Should().ContainSingle();
            AssertJsonEqual(envelope.Data.History[0], expectedEntry);
        }

        afterFirst["planApproved"]!.GetValue<bool>().Should().BeTrue();
        afterFirst["history"]!.AsArray().Should().ContainSingle();

        var feature = await ReadFeatureAsync(repository);
        feature["phase"]!.GetValue<string>().Should().Be("implement");
        feature["planApproved"]!.GetValue<bool>().Should().BeTrue();
        feature["completedSteps"]!.AsArray().Select(step => step!.GetValue<string>()).Should()
            .Equal("create-spec", "create-dev-plan");
        var history = feature["history"]!.AsArray();
        history.Should().HaveCount(2);
        AssertJsonEqual(history[0]!.AsObject(), expectedEntry);
        AssertJsonEqual(history[1]!.AsObject(), expectedEntry);
    }

    private static async Task<(Envelope<WorkflowStateData> Envelope, bool FileUnchanged)> ApproveAndCompareAsync(
        TempGitRepository repository)
    {
        var before = await repository.ReadBytesAsync(FeatureFile);
        var envelope = await InProcessWorkflow.ApprovePlanAsync(repository.Root);
        var after = await repository.ReadBytesAsync(FeatureFile);

        return (envelope, after.AsSpan().SequenceEqual(before));
    }

    private static void AssertRefused((Envelope<WorkflowStateData> Envelope, bool FileUnchanged) result, string code,
        string message)
    {
        var (envelope, fileUnchanged) = result;
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(code);
        envelope.Error.Message.Should().Be(message);
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Failure);
        fileUnchanged.Should().BeTrue("a refused call must leave feature.json unchanged");
    }

    private static async Task<TempGitRepository> CreateRepositoryWithCurrentFeatureAsync(string phase,
        IReadOnlyList<string>? completedSteps = null, bool planApproved = false)
    {
        var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        try
        {
            await FeatureFixtures.WriteFeatureAsync(repository, FeatureId, phase, completedSteps: completedSteps,
                planApproved: planApproved);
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

    private static async Task<JsonObject> ReadFeatureAsync(TempGitRepository repository)
    {
        return JsonNode.Parse(await repository.ReadBytesAsync(FeatureFile))!.AsObject();
    }

    private static void AssertJsonEqual(JsonObject actual, JsonObject expected)
    {
        // Comparing the JSON text as SHADE Kit writes it also checks the order of the properties; a typed value such
        // as the DateTimeOffset of "at" is compared as the text it is written as.
        ShadeKitJson.Serialize(actual).Should().Be(ShadeKitJson.Serialize(expected));
    }
}
