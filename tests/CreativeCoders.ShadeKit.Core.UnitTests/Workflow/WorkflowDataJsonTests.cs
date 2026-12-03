using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class WorkflowDataJsonTests
{
    private const string ExpectedStepDoneResetJson = """
                                                     {
                                                       "id": "20261129-1415-csv-export",
                                                       "phase": "implement",
                                                       "completedSteps": [
                                                         "research",
                                                         "refine",
                                                         "create-spec",
                                                         "create-dev-plan"
                                                       ],
                                                       "planApproved": false,
                                                       "history": [
                                                         {
                                                           "at": "2026-12-02T10:00:00+01:00",
                                                           "by": {
                                                             "name": "Jane Doe",
                                                             "email": "jane@example.com"
                                                           },
                                                           "action": "step",
                                                           "step": "create-dev-plan"
                                                         },
                                                         {
                                                           "at": "2026-12-02T10:00:00+01:00",
                                                           "by": {
                                                             "name": "Jane Doe",
                                                             "email": "jane@example.com"
                                                           },
                                                           "action": "reset-plan-approval",
                                                           "removedSteps": [
                                                             "implement-dev-plan"
                                                           ]
                                                         }
                                                       ]
                                                     }

                                                     """;

    // spec §6.4, "status".
    private const string SpecifiedStatusJson = """
                                               {
                                                 "feature": { "id": "20261129-1415-csv-export", "title": "CSV export", "profile": "feature", "phase": "spec" },
                                                 "resolvedBy": "branch",
                                                 "planApproved": false,
                                                 "steps": [
                                                   { "step": "research", "phase": "spec", "skill": "shade-kit-research", "done": true },
                                                   { "step": "refine", "phase": "spec", "skill": "shade-kit-refine", "done": false },
                                                   { "step": "create-spec", "phase": "spec", "skill": "shade-kit-spec", "done": false },
                                                   { "step": "create-dev-plan", "phase": "implement", "skill": "shade-kit-plan", "done": false },
                                                   { "step": "implement-dev-plan", "phase": "implement", "skill": "shade-kit-implement", "done": false }
                                                 ],
                                                 "next": [
                                                   { "skill": "shade-kit-refine", "kind": "step", "step": "refine", "recommended": true },
                                                   { "skill": "shade-kit-research", "kind": "step", "step": "research", "recommended": false }
                                                 ],
                                                 "files": [
                                                   ".shadekit/features/20261129-1415-csv-export/feature.json",
                                                   ".shadekit/features/20261129-1415-csv-export/request.md",
                                                   ".shadekit/features/20261129-1415-csv-export/research.md"
                                                 ]
                                               }
                                               """;

    private const string ExpectedPlanApprovalNextJson = """
                                                        {
                                                          "skill": "shade-kit-plan",
                                                          "kind": "plan-approval",
                                                          "step": null,
                                                          "recommended": true
                                                        }

                                                        """;

    [Fact]
    [Trait("Requirement", "cli-phase-commands:IF-3")]
    public void Serialize_WorkflowStateData_MatchesSpecifiedShape()
    {
        // Arrange
        var at = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.FromHours(1));
        var by = new FeatureActor("Jane Doe", "jane@example.com");
        var data = new WorkflowStateData(
            "20261129-1415-csv-export",
            "implement",
            ["research", "refine", "create-spec", "create-dev-plan"],
            PlanApproved: false,
            [
                new HistoryEntry(HistoryEntry.ActionStep, Step: "create-dev-plan").ToJson(at, by),
                new HistoryEntry(HistoryEntry.ActionResetPlanApproval, RemovedSteps: ["implement-dev-plan"])
                    .ToJson(at, by)
            ]);

        // Act
        var json = ShadeKitJson.Serialize(data);

        // Assert
        json.Should().Be(ExpectedStepDoneResetJson);
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:IF-4")]
    public void Serialize_StatusData_MatchesSpecifiedShape()
    {
        // Arrange
        const string folder = ".shadekit/features/20261129-1415-csv-export";
        var data = new StatusData(
            new FeatureSummary("20261129-1415-csv-export", "CSV export", "feature", "spec"),
            ResolvedBy.Branch,
            PlanApproved: false,
            [
                new StatusStep("research", "spec", "shade-kit-research", Done: true),
                new StatusStep("refine", "spec", "shade-kit-refine", Done: false),
                new StatusStep("create-spec", "spec", "shade-kit-spec", Done: false),
                new StatusStep("create-dev-plan", "implement", "shade-kit-plan", Done: false),
                new StatusStep("implement-dev-plan", "implement", "shade-kit-implement", Done: false)
            ],
            [
                new NextSkill("shade-kit-refine", NextSkillKinds.Step, "refine", Recommended: true),
                new NextSkill("shade-kit-research", NextSkillKinds.Step, "research", Recommended: false)
            ],
            [$"{folder}/feature.json", $"{folder}/request.md", $"{folder}/research.md"]);
        var planApprovalData = data with
        {
            Next = [new NextSkill("shade-kit-plan", NextSkillKinds.PlanApproval, null, Recommended: true)]
        };

        // Act
        var json = ShadeKitJson.Serialize(data);
        var planApprovalJson = ShadeKitJson.Serialize(planApprovalData);

        // Assert
        // The specified example is compact; written the way SHADE Kit writes JSON, it also fixes the property order.
        json.Should().Be(ShadeKitJson.Serialize(JsonNode.Parse(SpecifiedStatusJson)));
        var planApprovalNext = JsonNode.Parse(planApprovalJson)!["next"]!.AsArray();
        planApprovalNext.Should().ContainSingle();
        ShadeKitJson.Serialize(planApprovalNext[0]).Should().Be(ExpectedPlanApprovalNextJson);
    }
}
