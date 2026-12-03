using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class HistoryEntryTests
{
    private const string JaneDoeJson = """{"name":"Jane Doe","email":"jane@example.com"}""";

    private const string At = "2026-12-02T10:00:00+01:00";

    private static readonly FeatureActor JaneDoe = new FeatureActor("Jane Doe", "jane@example.com");

    // 2026-12-02T10:00:00.1234567+01:00: milliseconds and sub-millisecond ticks that ToJson must cut off.
    private static readonly DateTimeOffset AtWithFraction =
        new DateTimeOffset(2026, 12, 2, 10, 0, 0, 123, TimeSpan.FromHours(1)).AddTicks(4567);

    public static TheoryData<string, string?, string?, string?, string[]?, bool, string> EntryShapes { get; } = new()
    {
        {
            "enter", "new", "spec", null, null, true,
            $$"""{"at":"{{At}}","by":{{JaneDoeJson}},"action":"enter","from":"new","to":"spec"}"""
        },
        {
            "step", null, null, "research", null, true,
            $$"""{"at":"{{At}}","by":{{JaneDoeJson}},"action":"step","step":"research"}"""
        },
        {
            "approve", "spec", "implement", null, null, true,
            $$"""{"at":"{{At}}","by":{{JaneDoeJson}},"action":"approve","from":"spec","to":"implement"}"""
        },
        {
            "approve-plan", null, null, null, null, true,
            $$"""{"at":"{{At}}","by":{{JaneDoeJson}},"action":"approve-plan"}"""
        },
        {
            "reset-plan-approval", null, null, null, ["implement-dev-plan"], false,
            $$"""{"at":"{{At}}","by":null,"action":"reset-plan-approval","removedSteps":["implement-dev-plan"]}"""
        },
        {
            "reset-plan-approval", null, null, null, [], true,
            $$"""{"at":"{{At}}","by":{{JaneDoeJson}},"action":"reset-plan-approval","removedSteps":[]}"""
        },
        {
            "enter", "new", "spec", null, null, false,
            $$"""{"at":"{{At}}","by":null,"action":"enter","from":"new","to":"spec"}"""
        }
    };

    [Theory]
    [Trait("Requirement", "cli-phase-commands:IF-2")]
    [MemberData(nameof(EntryShapes))]
    public void ToJson_EachAction_MatchesSpecifiedShape(string action, string? from, string? to, string? step,
        string[]? removedSteps, bool withActor, string expectedJson)
    {
        // Arrange
        var entry = new HistoryEntry(action, from, to, step, removedSteps);

        // Act
        var json = entry.ToJson(AtWithFraction, withActor ? JaneDoe : null);

        // Assert
        json.ToJsonString().Should().Be(expectedJson);
    }

    [Fact]
    public void ToJson_ActionConstants_HaveSpecifiedValues()
    {
        // Arrange
        string[] constants =
        [
            HistoryEntry.ActionEnter, HistoryEntry.ActionApprove, HistoryEntry.ActionStep,
            HistoryEntry.ActionApprovePlan, HistoryEntry.ActionResetPlanApproval
        ];

        // Act / Assert
        constants.Should().Equal("enter", "approve", "step", "approve-plan", "reset-plan-approval");
    }

    [Fact]
    public void ToJson_ResetWithoutRemovedSteps_WritesEmptyArray()
    {
        // Arrange
        var entry = new HistoryEntry(HistoryEntry.ActionResetPlanApproval);

        // Act
        var json = entry.ToJson(AtWithFraction, null);

        // Assert
        json.ToJsonString().Should()
            .Be($$"""{"at":"{{At}}","by":null,"action":"reset-plan-approval","removedSteps":[]}""");
    }

    [Theory]
    [InlineData("enter", "\"from\":\"new\",\"to\":\"spec\"")]
    [InlineData("approve", "\"from\":\"new\",\"to\":\"spec\"")]
    [InlineData("step", "\"step\":\"research\"")]
    [InlineData("approve-plan", "")]
    [InlineData("reset-plan-approval", "\"removedSteps\":[\"create-dev-plan\",\"implement-dev-plan\"]")]
    public void ToJson_FieldsOfOtherActions_WritesOnlyFieldsOfItsAction(string action, string expectedFields)
    {
        // Arrange
        var entry = new HistoryEntry(action, "new", "spec", "research", ["create-dev-plan", "implement-dev-plan"]);
        var fieldsJson = expectedFields.Length == 0 ? "" : "," + expectedFields;

        // Act
        var json = entry.ToJson(AtWithFraction, null);

        // Assert
        json.ToJsonString().Should().Be($$"""{"at":"{{At}}","by":null,"action":"{{action}}"{{fieldsJson}}}""");
    }

    [Fact]
    public void ToJson_CalledTwiceWithSameActor_ReturnsSeparateNodesThatFitInOneArray()
    {
        // Arrange
        var entry = new HistoryEntry(HistoryEntry.ActionResetPlanApproval, RemovedSteps: ["implement-dev-plan"]);
        var history = new JsonArray();

        // Act
        history.Add(entry.ToJson(AtWithFraction, JaneDoe));
        history.Add(entry.ToJson(AtWithFraction, JaneDoe));

        // Assert
        history.Should().HaveCount(2);
        history[0]!["by"].Should().NotBeSameAs(history[1]!["by"]);
    }

    [Fact]
    public void ToJson_UtcTime_WritesZeroOffset()
    {
        // Arrange
        var entry = new HistoryEntry(HistoryEntry.ActionApprovePlan);
        var at = new DateTimeOffset(2026, 12, 2, 9, 0, 0, 999, TimeSpan.Zero);

        // Act
        var json = entry.ToJson(at, null);

        // Assert
        json["at"]!.ToJsonString().Should().Be("\"2026-12-02T09:00:00+00:00\"");
    }

    [Fact]
    public void ToJson_UnknownAction_ThrowsInvalidOperationException()
    {
        // Arrange
        var entry = new HistoryEntry("publish");

        // Act
        var act = () => entry.ToJson(AtWithFraction, JaneDoe);

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("*'publish'*");
    }
}
