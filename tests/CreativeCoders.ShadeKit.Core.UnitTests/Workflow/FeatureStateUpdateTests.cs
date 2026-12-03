using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class FeatureStateUpdateTests
{
    private const string Id = "20261202-1000-csv-export";

    private const string ExistingEntry =
        """{"at":"2026-12-02T10:00:00+01:00","by":null,"action":"enter","from":"new","to":"spec"}""";

    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-10")]
    public void Apply_NewState_ChangesOnlyStateFieldsAndKeepsOthersInOrder()
    {
        // Arrange
        var content = JsonNode.Parse(
            $$"""
              {"schemaVersion":1,"id":"{{Id}}","title":"CSV export","x-team":{"name":"core"},"profile":"feature",
              "phase":"spec","createdAt":"2026-12-02T09:00:00+01:00","source":{"kind":"text","value":null},
              "completedSteps":["research"],"planApproved":false,"history":[{{ExistingEntry}}],"x-last":[1,2]}
              """)!.AsObject();
        var newState = new FeatureState(Id, "feature", "implement", ["research", "create-spec"], PlanApproved: true);
        var firstEntry = new JsonObject { ["action"] = "step", ["step"] = "create-spec" };
        var secondEntry = new JsonObject { ["action"] = "approve", ["from"] = "spec", ["to"] = "implement" };

        // Act
        FeatureStateUpdate.Apply(content, newState, [firstEntry, secondEntry]);

        // Assert
        content.ToJsonString().Should().Be(Compact(
            $$"""
              {"schemaVersion":1,"id":"{{Id}}","title":"CSV export","x-team":{"name":"core"},"profile":"feature",
              "phase":"implement","createdAt":"2026-12-02T09:00:00+01:00","source":{"kind":"text","value":null},
              "completedSteps":["research","create-spec"],"planApproved":true,
              "history":[{{ExistingEntry}},{"action":"step","step":"create-spec"},
              {"action":"approve","from":"spec","to":"implement"}],"x-last":[1,2]}
              """));
    }

    [Fact]
    public void Apply_StepsRemovedAndNoEntries_ReplacesCompletedStepsAndKeepsHistory()
    {
        // Arrange
        var content = JsonNode.Parse(
            $$"""
              {"phase":"implement","completedSteps":["create-dev-plan","implement-dev-plan"],"planApproved":true,
              "history":[{{ExistingEntry}}]}
              """)!.AsObject();
        var newState = new FeatureState(Id, "feature", "implement", ["create-dev-plan"], PlanApproved: false);

        // Act
        FeatureStateUpdate.Apply(content, newState, []);

        // Assert
        content.ToJsonString().Should().Be(Compact(
            $$"""
              {"phase":"implement","completedSteps":["create-dev-plan"],"planApproved":false,
              "history":[{{ExistingEntry}}]}
              """));
    }

    [Theory]
    [InlineData("""{"phase":"spec","completedSteps":[],"planApproved":false}""")]
    [InlineData("""{"phase":"spec","completedSteps":[],"planApproved":false,"history":null}""")]
    [InlineData("""{"phase":"spec","completedSteps":[],"planApproved":false,"history":{}}""")]
    public void Apply_HistoryMissingOrNotAnArray_ThrowsAndLeavesContentUnchanged(string json)
    {
        // Arrange
        var content = JsonNode.Parse(json)!.AsObject();
        var newState = new FeatureState(Id, "feature", "implement", ["research"], PlanApproved: true);

        // Act
        var act = () => FeatureStateUpdate.Apply(content, newState, [new JsonObject { ["action"] = "step" }]);

        // Assert
        act.Should().Throw<InvalidOperationException>();
        content.ToJsonString().Should().Be(Compact(json));
    }

    private static string Compact(string json)
    {
        return JsonNode.Parse(json)!.ToJsonString();
    }
}
