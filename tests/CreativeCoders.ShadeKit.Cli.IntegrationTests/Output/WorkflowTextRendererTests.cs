using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;
using Spectre.Console;
using Spectre.Console.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Output;

public class WorkflowTextRendererTests
{
    private const string FeatureId = "20261129-1415-csv-export";

    private const string FeatureFolder = $".shadekit/features/{FeatureId}";

    // Square brackets are Spectre markup; every title, path, and message below must be printed as it is.
    private const string BracketTitle = "CSV [beta] export";

    private static readonly ShadeKitWarning BracketWarning =
        new ShadeKitWarning(ShadeKitCodes.PointerInvalid, "The pointer [x] is not valid.");

    private static readonly ShadeKitWarning ResetWarning =
        new ShadeKitWarning(ShadeKitCodes.PlanApprovalReset, "The approval of the plan was reset.");

    private static readonly ShadeKitError BracketError =
        new ShadeKitError(ShadeKitCodes.StepNotAllowed, "The step '[foo]' is not allowed.");

    // Envelopes without data, one per overload: only the warnings and the error are printed.
    public static TheoryData<string, Action<IAnsiConsole>> FailedEnvelopes =>
        new TheoryData<string, Action<IAnsiConsole>>
        {
            {
                "writing command",
                console => WorkflowTextRenderer.Render(
                    Envelope<WorkflowStateData>.Failure(BracketError, [BracketWarning]), console)
            },
            {
                "status",
                console => WorkflowTextRenderer.Render(
                    Envelope<StatusData>.Failure(BracketError, [BracketWarning]), console)
            }
        };

    public static TheoryData<string, Envelope<StatusData>, string[]> StatusEnvelopes =>
        new TheoryData<string, Envelope<StatusData>, string[]>
        {
            {
                "spec, research done, recommended skill first, warning",
                Envelope<StatusData>.Success(
                    new StatusData(new FeatureSummary(FeatureId, BracketTitle, "feature", "spec"),
                        ResolvedBy.Branch, PlanApproved: false,
                        [
                            new StatusStep("research", "spec", "shade-kit-research", Done: true),
                            new StatusStep("refine", "spec", "shade-kit-refine", Done: false),
                            new StatusStep("create-spec", "spec", "shade-kit-spec", Done: false),
                            new StatusStep("create-dev-plan", "implement", "shade-kit-plan", Done: false),
                            new StatusStep("implement-dev-plan", "implement", "shade-kit-implement",
                                Done: false)
                        ],
                        [
                            new NextSkill("shade-kit-refine", NextSkillKinds.Step, "refine", Recommended: true),
                            new NextSkill("shade-kit-research", NextSkillKinds.Step, "research",
                                Recommended: false)
                        ],
                        [
                            $"{FeatureFolder}/feature.json",
                            $"{FeatureFolder}/notes [draft].md",
                            $"{FeatureFolder}/request.md",
                            $"{FeatureFolder}/research.md"
                        ]),
                    [BracketWarning]),
                [
                    $"ID: {FeatureId}",
                    $"Title: {BracketTitle}",
                    "Profile: feature",
                    "Phase: spec",
                    "Resolved by: branch",
                    "Plan approved: no",
                    "┌───────────┬────────────────────┬──────┐",
                    "│ Phase     │ Step               │ Done │",
                    "├───────────┼────────────────────┼──────┤",
                    "│ spec      │ research           │ yes  │",
                    "│ spec      │ refine             │ no   │",
                    "│ spec      │ create-spec        │ no   │",
                    "│ implement │ create-dev-plan    │ no   │",
                    "│ implement │ implement-dev-plan │ no   │",
                    "└───────────┴────────────────────┴──────┘",
                    "Next skills:",
                    "  /shade-kit-refine (recommended)",
                    "  /shade-kit-research",
                    "Files:",
                    $"  {FeatureFolder}/feature.json",
                    $"  {FeatureFolder}/notes [draft].md",
                    $"  {FeatureFolder}/request.md",
                    $"  {FeatureFolder}/research.md",
                    "Warning pointer-invalid: The pointer [x] is not valid."
                ]
            },
            {
                "done, plan approved, no next skill",
                Envelope<StatusData>.Success(
                    new StatusData(new FeatureSummary("b-2", "[fix] login", "bugfix", "done"),
                        ResolvedBy.Pointer, PlanApproved: true,
                        [
                            new StatusStep("diagnose-bug", "spec", "shade-kit-diagnose-bug", Done: true),
                            new StatusStep("implement-dev-plan", "implement", "shade-kit-implement", Done: true)
                        ],
                        [],
                        [".shadekit/features/b-2/feature.json"]),
                    []),
                [
                    "ID: b-2",
                    "Title: [fix] login",
                    "Profile: bugfix",
                    "Phase: done",
                    "Resolved by: pointer",
                    "Plan approved: yes",
                    "┌───────────┬────────────────────┬──────┐",
                    "│ Phase     │ Step               │ Done │",
                    "├───────────┼────────────────────┼──────┤",
                    "│ spec      │ diagnose-bug       │ yes  │",
                    "│ implement │ implement-dev-plan │ yes  │",
                    "└───────────┴────────────────────┴──────┘",
                    "Next skills: none",
                    "Files:",
                    "  .shadekit/features/b-2/feature.json"
                ]
            }
        };

    public static TheoryData<string, Envelope<WorkflowStateData>, string[]> WorkflowStateEnvelopes =>
        new TheoryData<string, Envelope<WorkflowStateData>, string[]>
        {
            {
                "step",
                WorkflowState("spec", [Entry("step", ("step", "research"))], []),
                [$"Step research recorded for {FeatureId}."]
            },
            {
                "approve-plan",
                WorkflowState("implement", [Entry("approve-plan")], []),
                [$"Plan approved for {FeatureId}."]
            },
            {
                "enter",
                WorkflowState("spec", [Entry("enter", ("from", "new"), ("to", "spec"))], [BracketWarning]),
                [
                    $"Phase spec entered for {FeatureId}.",
                    "Warning pointer-invalid: The pointer [x] is not valid."
                ]
            },
            {
                "approve",
                WorkflowState("implement", [Entry("approve", ("from", "spec"), ("to", "implement"))], []),
                [$"Phase implement entered for {FeatureId}."]
            },
            {
                "step with plan approval reset, warning follows the line",
                WorkflowState("implement",
                [
                    Entry("step", ("step", "create-dev-plan")),
                    Entry("reset-plan-approval")
                ], [ResetWarning]),
                [
                    $"Step create-dev-plan recorded for {FeatureId}.",
                    "Warning plan-approval-reset: The approval of the plan was reset."
                ]
            }
        };

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-6")]
    [MemberData(nameof(FailedEnvelopes))]
    public void Render_WarningsAndError_PrintsThemLikeInit(string scenario, Action<IAnsiConsole> render)
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue).SupportsUnicode(true);
        using var initConsole = new TestConsole().Width(int.MaxValue).SupportsUnicode(true);
        InitTextRenderer.Render(Envelope<InitData>.Failure(BracketError, [BracketWarning]), initConsole);

        // Act
        render(console);

        // Assert
        Lines(console).Should().Equal(
            [
                "Warning pointer-invalid: The pointer [x] is not valid.",
                "Error step-not-allowed: The step '[foo]' is not allowed."
            ],
            scenario);
        console.Output.Should().Be(initConsole.Output, scenario);
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-54")]
    [MemberData(nameof(StatusEnvelopes))]
    public void Render_StatusData_PrintsFieldsStepTableNextSkillsAndFiles(string scenario,
        Envelope<StatusData> envelope, string[] expectedLines)
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue).SupportsUnicode(true);

        // Act
        WorkflowTextRenderer.Render(envelope, console);

        // Assert
        Lines(console).Should().Equal(expectedLines, scenario);
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-61")]
    [MemberData(nameof(WorkflowStateEnvelopes))]
    public void Render_WorkflowStateData_PrintsOneLineNamingWhatWasRecorded(string scenario,
        Envelope<WorkflowStateData> envelope, string[] expectedLines)
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue).SupportsUnicode(true);

        // Act
        WorkflowTextRenderer.Render(envelope, console);

        // Assert
        Lines(console).Should().Equal(expectedLines, scenario);
    }

    public static TheoryData<string, Action> NullArguments => new TheoryData<string, Action>
    {
        {
            "writing command, envelope",
            () => WorkflowTextRenderer.Render((Envelope<WorkflowStateData>)null!, new TestConsole())
        },
        {
            "writing command, console",
            () => WorkflowTextRenderer.Render(Envelope<WorkflowStateData>.Failure(BracketError, []), null!)
        },
        { "status, envelope", () => WorkflowTextRenderer.Render((Envelope<StatusData>)null!, new TestConsole()) },
        {
            "status, console",
            () => WorkflowTextRenderer.Render(Envelope<StatusData>.Failure(BracketError, []), null!)
        }
    };

    [Theory]
    [MemberData(nameof(NullArguments))]
    public void Render_NullArgument_ThrowsArgumentNullException(string scenario, Action render)
    {
        // Act
        var act = render;

        // Assert
        act.Should().Throw<ArgumentNullException>(scenario);
    }

    private static Envelope<WorkflowStateData> WorkflowState(string phase, IReadOnlyList<JsonObject> history,
        IReadOnlyList<ShadeKitWarning> warnings)
    {
        return Envelope<WorkflowStateData>.Success(
            new WorkflowStateData(FeatureId, phase, ["research"], PlanApproved: false, history), warnings);
    }

    // A history entry as the writing commands append it: at, by, action, then the fields of the action.
    private static JsonObject Entry(string action, params (string Name, string Value)[] fields)
    {
        var entry = new JsonObject
        {
            ["at"] = "2026-12-02T10:00:00+01:00",
            ["by"] = null,
            ["action"] = action
        };

        foreach (var (name, value) in fields)
        {
            entry[name] = value;
        }

        return entry;
    }

    private static List<string> Lines(TestConsole console)
    {
        return console.Output.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0).ToList();
    }
}
