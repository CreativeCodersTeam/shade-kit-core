using System.Text;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Workflow;

public class PhaseEnterTests
{
    private const string FeatureId = "a-1";

    private const string FeatureFile = $".shadekit/features/{FeatureId}/feature.json";

    // The default clock of InProcessWorkflow: 2026-12-02 10:00 in UTC+01:00.
    private const string ExpectedAt = "2026-12-02T10:00:00+01:00";

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-1")]
    public async Task EnterSpec_FromNewWithGitUser_SetsPhaseAndAppendsEnterEntry()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "new");

        // Act
        var envelope = await InProcessWorkflow.EnterPhaseAsync(new PhaseEnterRequest(repository.Root, "spec"));

        // Assert
        var expectedEntry = HistoryEntry("enter", "new", "spec", WithGitUser());
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Success);
        envelope.Data.Should().NotBeNull();
        envelope.Data.Id.Should().Be(FeatureId);
        envelope.Data.Phase.Should().Be("spec");
        envelope.Data.History.Should().ContainSingle();
        AssertJsonEqual(envelope.Data.History[0], expectedEntry);

        var feature = await ReadFeatureAsync(repository);
        feature["phase"]!.GetValue<string>().Should().Be("spec");
        AssertJsonEqual(LastHistoryEntry(feature), expectedEntry);
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:AC-2")]
    [InlineData("spec", "spec")]
    [InlineData("spec", "done")]
    [InlineData("done", "spec")]
    [InlineData("done", "implement")]
    [InlineData("done", "done")]
    public async Task Enter_NotNextPhase_FailsWithPhaseTransitionInvalidAndLeavesFileUnchanged(string currentPhase,
        string targetPhase)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(currentPhase,
            completedSteps: currentPhase == "done" ? ["create-spec", "create-dev-plan", "implement-dev-plan"] : null,
            planApproved: currentPhase == "done");
        var before = await repository.ReadBytesAsync(FeatureFile);

        // Act
        var envelope = await InProcessWorkflow.EnterPhaseAsync(new PhaseEnterRequest(repository.Root, targetPhase));

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.PhaseTransitionInvalid);
        envelope.Error.Message.Should().Contain($"phase '{currentPhase}'");
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Failure);
        (await repository.ReadBytesAsync(FeatureFile)).Should().Equal(before);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-7")]
    public async Task EnterImplement_WithAndWithoutCreateSpec_FailsOrAppendsApproveEntry()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "spec", completedSteps: []);
        var beforeWithoutCreateSpec = await repository.ReadBytesAsync(FeatureFile);

        // Act
        var withoutCreateSpec =
            await InProcessWorkflow.EnterPhaseAsync(new PhaseEnterRequest(repository.Root, "implement"));
        var afterWithoutCreateSpec = await repository.ReadBytesAsync(FeatureFile);
        await FeatureFixtures.WriteFeatureAsync(repository, FeatureId, phase: "spec", completedSteps: ["create-spec"]);
        var withCreateSpec =
            await InProcessWorkflow.EnterPhaseAsync(new PhaseEnterRequest(repository.Root, "implement"));

        // Assert
        withoutCreateSpec.Ok.Should().BeFalse();
        withoutCreateSpec.Data.Should().BeNull();
        withoutCreateSpec.Error.Should().NotBeNull();
        withoutCreateSpec.Error.Code.Should().Be(ShadeKitCodes.StepRequired);
        withoutCreateSpec.Error.Message.Should().Contain("'create-spec'");
        ShadeKitExitCodes.For(withoutCreateSpec.Error).Should().Be(ShadeKitExitCodes.Failure);
        afterWithoutCreateSpec.Should().Equal(beforeWithoutCreateSpec);

        var expectedEntry = HistoryEntry("approve", "spec", "implement", WithGitUser());
        withCreateSpec.Ok.Should().BeTrue();
        withCreateSpec.Error.Should().BeNull();
        withCreateSpec.Warnings.Should().BeEmpty();
        withCreateSpec.Data.Should().NotBeNull();
        withCreateSpec.Data.Phase.Should().Be("implement");
        withCreateSpec.Data.CompletedSteps.Should().Equal("create-spec");
        withCreateSpec.Data.History.Should().ContainSingle();
        AssertJsonEqual(withCreateSpec.Data.History[0], expectedEntry);

        var feature = await ReadFeatureAsync(repository);
        feature["phase"]!.GetValue<string>().Should().Be("implement");
        feature["history"]!.AsArray().Should().ContainSingle();
        AssertJsonEqual(LastHistoryEntry(feature), expectedEntry);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-12")]
    public async Task EnterDone_ImplementDevPlanDone_SetsDoneAndAppendsApproveEntry()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "implement",
            completedSteps: ["create-spec", "create-dev-plan", "implement-dev-plan"], planApproved: true);

        // Act
        var envelope = await InProcessWorkflow.EnterPhaseAsync(new PhaseEnterRequest(repository.Root, "done"));

        // Assert
        var expectedEntry = HistoryEntry("approve", "implement", "done", WithGitUser());
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Phase.Should().Be("done");
        envelope.Data.CompletedSteps.Should().Equal("create-spec", "create-dev-plan", "implement-dev-plan");
        envelope.Data.PlanApproved.Should().BeTrue();
        envelope.Data.History.Should().ContainSingle();
        AssertJsonEqual(envelope.Data.History[0], expectedEntry);

        var feature = await ReadFeatureAsync(repository);
        feature["phase"]!.GetValue<string>().Should().Be("done");
        AssertJsonEqual(LastHistoryEntry(feature), expectedEntry);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-13")]
    public async Task EnterSpec_UserEmailMissing_WritesByNullAndWarnsGitUserMissing()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "new");
        // An empty local value hides any global user.email and counts as missing.
        await repository.RunGitAsync("config", "--local", "user.email", "");

        // Act
        var envelope = await InProcessWorkflow.EnterPhaseAsync(new PhaseEnterRequest(repository.Root, "spec"));

        // Assert
        var expectedEntry = HistoryEntry("enter", "new", "spec", by: null);
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.GitUserMissing);
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Success);
        envelope.Data.Should().NotBeNull();
        envelope.Data.Phase.Should().Be("spec");
        envelope.Data.History.Should().ContainSingle();
        AssertJsonEqual(envelope.Data.History[0], expectedEntry);

        var feature = await ReadFeatureAsync(repository);
        feature["phase"]!.GetValue<string>().Should().Be("spec");
        var entry = LastHistoryEntry(feature);
        entry.ContainsKey("by").Should().BeTrue();
        entry["by"].Should().BeNull();
        AssertJsonEqual(entry, expectedEntry);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-15")]
    public async Task EnterSpec_UnknownField_KeepsFieldPositionAndFileFormat()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase: "new");
        await repository.WriteAsync(FeatureFile, Utf8WithoutBom($$"""
            {
              "schemaVersion": 1,
              "id": "{{FeatureId}}",
              "title": "Title of {{FeatureId}}",
              "x-team": "a",
              "profile": "feature",
              "source": {
                "kind": "text",
                "value": null
              },
              "createdAt": "2026-11-29T14:15:00+01:00",
              "createdBy": {
                "name": "{{FeatureFixtures.UserName}}",
                "email": "{{FeatureFixtures.UserEmail}}"
              },
              "phase": "new",
              "completedSteps": [],
              "planApproved": false,
              "history": []
            }

            """));

        // Act
        var envelope = await InProcessWorkflow.EnterPhaseAsync(new PhaseEnterRequest(repository.Root, "spec"));

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();

        var bytes = await repository.ReadBytesAsync(FeatureFile);
        bytes.Take(3).Should().NotEqual(new byte[] { 0xEF, 0xBB, 0xBF });
        Encoding.UTF8.GetString(bytes).Should().Be($$"""
            {
              "schemaVersion": 1,
              "id": "{{FeatureId}}",
              "title": "Title of {{FeatureId}}",
              "x-team": "a",
              "profile": "feature",
              "source": {
                "kind": "text",
                "value": null
              },
              "createdAt": "2026-11-29T14:15:00+01:00",
              "createdBy": {
                "name": "{{FeatureFixtures.UserName}}",
                "email": "{{FeatureFixtures.UserEmail}}"
              },
              "phase": "spec",
              "completedSteps": [],
              "planApproved": false,
              "history": [
                {
                  "at": "{{ExpectedAt}}",
                  "by": {
                    "name": "{{FeatureFixtures.UserName}}",
                    "email": "{{FeatureFixtures.UserEmail}}"
                  },
                  "action": "enter",
                  "from": "new",
                  "to": "spec"
                }
              ]
            }

            """);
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

    private static JsonObject WithGitUser()
    {
        return new JsonObject { ["name"] = FeatureFixtures.UserName, ["email"] = FeatureFixtures.UserEmail };
    }

    private static JsonObject HistoryEntry(string action, string from, string to, JsonObject? by)
    {
        return new JsonObject
        {
            ["at"] = ExpectedAt,
            ["by"] = by,
            ["action"] = action,
            ["from"] = from,
            ["to"] = to
        };
    }

    private static async Task<JsonObject> ReadFeatureAsync(TempGitRepository repository)
    {
        return JsonNode.Parse(await repository.ReadBytesAsync(FeatureFile))!.AsObject();
    }

    private static JsonObject LastHistoryEntry(JsonObject feature)
    {
        return feature["history"]!.AsArray()[^1]!.AsObject();
    }

    private static void AssertJsonEqual(JsonObject actual, JsonObject expected)
    {
        // Comparing the JSON text as SHADE Kit writes it also checks the order of the properties; a typed value such
        // as the DateTimeOffset of "at" is compared as the text it is written as.
        ShadeKitJson.Serialize(actual).Should().Be(ShadeKitJson.Serialize(expected));
    }

    private static byte[] Utf8WithoutBom(string text)
    {
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);
    }
}
