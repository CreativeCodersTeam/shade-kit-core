using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class FeatureStateReaderTests
{
    private const string FeatureId = "2026-11-29-001-login";

    public static TheoryData<string, string?, string, string> InvalidStates { get; } = new()
    {
        { """{"profile":"quick"}""", null, "profile", "is not one of 'feature', 'bugfix'" },
        { """{"profile":"Feature"}""", null, "profile", "is not one of 'feature', 'bugfix'" },
        { """{"phase":"review"}""", null, "phase", "is not one of 'new', 'spec', 'implement', 'done'" },
        { """{"phase":""}""", null, "phase", "is not one of 'new', 'spec', 'implement', 'done'" },
        { """{"completedSteps":[{}]}""", null, "completedSteps", "has an entry that is not a string" },
        { """{"completedSteps":[true]}""", null, "completedSteps", "has an entry that is not a string" },
        { """{"planApproved":[]}""", null, "planApproved", "is not a boolean" },
        { """{"history":null}""", null, "history", "is not an array" },
        { """{"history":"[]"}""", null, "history", "is not an array" },
        { """{"phase":"review","completedSteps":"x"}""", null, "phase", "is not one of 'new', 'spec', 'implement', 'done'" },
        { "{}", "completedSteps", "completedSteps", "is missing" },
        { """{"completedSteps":"research"}""", null, "completedSteps", "is not an array" },
        { """{"completedSteps":null}""", null, "completedSteps", "is not an array" },
        { """{"completedSteps":["research",1]}""", null, "completedSteps", "has an entry that is not a string" },
        { """{"completedSteps":[null]}""", null, "completedSteps", "has an entry that is not a string" },
        { """{"completedSteps":["publish"]}""", null, "completedSteps", "has the entry 'publish', which is not a step ID" },
        { """{"completedSteps":["Research"]}""", null, "completedSteps", "has the entry 'Research', which is not a step ID" },
        {
            """{"profile":"bugfix","completedSteps":["diagnose-bug","refine"]}""", null, "completedSteps",
            "has the entry 'refine', which is not a step of the profile 'bugfix'"
        },
        {
            """{"completedSteps":["diagnose-bug"]}""", null, "completedSteps",
            "has the entry 'diagnose-bug', which is not a step of the profile 'feature'"
        },
        { """{"planApproved":"yes"}""", null, "planApproved", "is not a boolean" },
        { """{"planApproved":"true"}""", null, "planApproved", "is not a boolean" },
        { """{"planApproved":null}""", null, "planApproved", "is not a boolean" },
        { "{}", "planApproved", "planApproved", "is missing" },
        { """{"history":{}}""", null, "history", "is not an array" },
        { "{}", "history", "history", "is missing" },
        { """{"phase":"review","planApproved":"yes"}""", null, "phase", "is not one of 'new', 'spec', 'implement', 'done'" },
        { """{"profile":"quick","phase":"review","history":{}}""", null, "profile", "is not one of 'feature', 'bugfix'" },
        { """{"profile":"quick","completedSteps":["refine"]}""", null, "profile", "is not one of 'feature', 'bugfix'" },
        { """{"completedSteps":"x","planApproved":"yes","history":{}}""", null, "completedSteps", "is not an array" },
        { """{"planApproved":1,"history":{}}""", null, "planApproved", "is not a boolean" }
    };

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-5")]
    [MemberData(nameof(InvalidStates))]
    public void Read_InvalidStateField_ReturnsFeatureInvalidNamingFirstBrokenField(string overrides,
        string? removedField, string expectedField, string expectedReason)
    {
        // Arrange
        var feature = CreateFeature(overrides, removedField);

        // Act
        var result = FeatureStateReader.Read(feature);

        // Assert
        result.State.Should().BeNull();
        result.Error.Should().Be(new ShadeKitError(ShadeKitCodes.FeatureInvalid,
            $"The feature '{FeatureId}' is not in a valid state: the field '{expectedField}' {expectedReason}."));
    }

    public static TheoryData<string, string, string, string[], bool> ValidStates { get; } = new()
    {
        {
            """
            {
              "phase": "implement",
              "completedSteps": ["research", "refine", "create-spec"],
              "planApproved": true,
              "history": [1, "text", null, { "unknown": [] }]
            }
            """,
            "feature", "implement", ["research", "refine", "create-spec"], true
        },
        { """{"phase":"new","completedSteps":[],"history":[]}""", "feature", "new", [], false },
        {
            """
            {
              "profile": "bugfix",
              "phase": "done",
              "completedSteps": ["diagnose-bug", "create-spec", "create-dev-plan", "implement-dev-plan"],
              "planApproved": false,
              "history": [{ "from": "implement", "to": "done" }]
            }
            """,
            "bugfix", "done", ["diagnose-bug", "create-spec", "create-dev-plan", "implement-dev-plan"], false
        }
    };

    [Theory]
    [MemberData(nameof(ValidStates))]
    public void Read_ValidState_ReturnsStateAndIgnoresHistoryEntries(string overrides, string expectedProfile,
        string expectedPhase, string[] expectedSteps, bool expectedPlanApproved)
    {
        // Arrange
        var feature = CreateFeature(overrides, null);

        // Act
        var result = FeatureStateReader.Read(feature);

        // Assert
        result.Error.Should().BeNull();
        result.State.Should().NotBeNull();
        var state = result.State;
        state.Id.Should().Be(FeatureId);
        state.Profile.Should().Be(expectedProfile);
        state.Phase.Should().Be(expectedPhase);
        state.CompletedSteps.Should().Equal(expectedSteps);
        state.PlanApproved.Should().Be(expectedPlanApproved);
        WorkflowDefinition.StepIds.Should().AllSatisfy(step =>
            state.IsDone(step).Should().Be(expectedSteps.Contains(step)));
        state.IsDone("Create-Spec").Should().BeFalse();
    }

    private static StoredFeature CreateFeature(string overrides, string? removedField)
    {
        var content = JsonNode.Parse(
            $$"""
            {
              "schemaVersion": 1,
              "id": "{{FeatureId}}",
              "title": "Login",
              "profile": "feature",
              "source": { "kind": "text", "value": null },
              "createdAt": "2026-11-29T14:15:00+01:00",
              "createdBy": { "name": "Ada", "email": "ada@example.com" },
              "phase": "spec",
              "completedSteps": ["research"],
              "planApproved": false,
              "history": [],
              "custom": "kept"
            }
            """)!.AsObject();

        foreach (var (name, value) in JsonNode.Parse(overrides)!.AsObject())
        {
            content[name] = value?.DeepClone();
        }

        if (removedField is not null)
        {
            content.Remove(removedField);
        }

        var createdAt = content["createdAt"]!.GetValue<string>();

        return new StoredFeature(
            FeatureId,
            content["title"]!.GetValue<string>(),
            content["profile"]!.GetValue<string>(),
            content["phase"]!.GetValue<string>(),
            createdAt,
            DateTimeOffset.Parse(createdAt, System.Globalization.CultureInfo.InvariantCulture),
            new FeatureSourceRecord("text", null),
            content);
    }
}
