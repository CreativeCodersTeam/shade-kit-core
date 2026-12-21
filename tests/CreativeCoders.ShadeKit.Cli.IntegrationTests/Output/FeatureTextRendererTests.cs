using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;
using Spectre.Console.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Output;

public class FeatureTextRendererTests
{
    private const string NewId = "20261129-1415-export-beta-as-csv";

    private const string NewFolder = ".shadekit/features/" + NewId;

    // Square brackets are Spectre markup; every title, path, and message below must be printed as it is.
    private const string BracketTitle = "Export [beta] as CSV";

    private const string PointerFile = ".shadekit/features/current-feature.json";

    private const string FullFeatureJson = """
                                           {
                                             "schemaVersion": 1,
                                             "id": "gh-142-login-sso",
                                             "title": "Login with [SSO]",
                                             "profile": "feature",
                                             "source": { "kind": "issue", "value": "https://github.com/acme/shop/issues/142" },
                                             "createdAt": "2026-11-29T14:15:00+01:00",
                                             "createdBy": { "name": "Jane [JD] Doe", "email": "jane@example.com" },
                                             "phase": "spec",
                                             "completedSteps": ["research", "refine"],
                                             "planApproved": true,
                                             "history": []
                                           }
                                           """;

    // Only the fields that make a feature valid; the optional fields have unexpected shapes and are left out.
    private const string MinimalFeatureJson = """
                                              {
                                                "schemaVersion": 1,
                                                "id": "a-1",
                                                "title": "Title of a-1",
                                                "profile": "bugfix",
                                                "createdAt": "2026-11-29T14:15:00+01:00",
                                                "phase": "new",
                                                "source": "text",
                                                "createdBy": null,
                                                "completedSteps": "research",
                                                "planApproved": "no"
                                              }
                                              """;

    private static readonly ShadeKitWarning BracketWarning =
        new ShadeKitWarning(ShadeKitCodes.PointerInvalid, "The pointer [x] is not valid.");

    public static TheoryData<string, Action<IAnsiConsole>, string[]> Envelopes =>
        new TheoryData<string, Action<IAnsiConsole>, string[]>
        {
            {
                "new, success with warning",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureNewData>.Success(
                        new FeatureNewData(NewId, BracketTitle, "feature", FeatureSourceKind.Text, NewFolder,
                            [$"{NewFolder}/request.md", $"{NewFolder}/feature.json"], $"feature/{NewId}",
                            new CurrentFeatureRef(NewId, ResolvedBy.Pointer)),
                        [BracketWarning]),
                    console),
                [
                    $"ID: {NewId}",
                    $"Title: {BracketTitle}",
                    "Profile: feature",
                    $"Folder: {NewFolder}",
                    $"Suggested branch: feature/{NewId}",
                    "Warning pointer-invalid: The pointer [x] is not valid."
                ]
            },
            {
                "new, failure",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureNewData>.Failure(
                        new ShadeKitError(ShadeKitCodes.FeatureExists, "The feature '[x]' already exists."), []),
                    console),
                ["Error feature-exists: The feature '[x]' already exists."]
            },
            {
                "current, resolved by branch",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureCurrentData>.Success(
                        new FeatureCurrentData(new FeatureSummary("a-1", BracketTitle, "bugfix", "spec"),
                            ResolvedBy.Branch),
                        []),
                    console),
                [
                    "ID: a-1",
                    $"Title: {BracketTitle}",
                    "Profile: bugfix",
                    "Phase: spec",
                    "Resolved by: branch"
                ]
            },
            {
                "current, resolved by pointer, brackets in every field",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureCurrentData>.Success(
                        new FeatureCurrentData(new FeatureSummary("[i]", "[t]", "[p]", "[ph]"), ResolvedBy.Pointer),
                        []),
                    console),
                [
                    "ID: [i]",
                    "Title: [t]",
                    "Profile: [p]",
                    "Phase: [ph]",
                    "Resolved by: pointer"
                ]
            },
            {
                "current, none",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureCurrentData>.Success(new FeatureCurrentData(null, ResolvedBy.None),
                        [BracketWarning]),
                    console),
                [
                    "No current feature.",
                    "Resolved by: none",
                    "Warning pointer-invalid: The pointer [x] is not valid."
                ]
            },
            {
                "current, failure",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureCurrentData>.Failure(
                        new ShadeKitError(ShadeKitCodes.NotInitialized, "'/repo [1]' is not initialised."), []),
                    console),
                ["Error not-initialized: '/repo [1]' is not initialised."]
            },
            {
                "set, success",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureSetData>.Success(new FeatureSetData("a-1", PointerFile), [BracketWarning]),
                    console),
                [
                    "Current feature: a-1",
                    $"Pointer: {PointerFile}",
                    "Warning pointer-invalid: The pointer [x] is not valid."
                ]
            },
            {
                "set, failure",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureSetData>.Failure(
                        new ShadeKitError(ShadeKitCodes.FeatureNotFound, "The feature 'x' does not exist."), []),
                    console),
                ["Error feature-not-found: The feature 'x' does not exist."]
            },
            {
                "list, current marked",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureListData>.Success(
                        new FeatureListData(
                        [
                            new FeatureListItem("a-1", BracketTitle, "feature", "new", "2026-11-29T14:15:00+01:00",
                                IsCurrent: false),
                            new FeatureListItem("b-2", "Fix login", "bugfix", "spec", "2026-11-29T15:00:00+01:00",
                                IsCurrent: true)
                        ]),
                        [BracketWarning]),
                    console),
                [
                    "┌───┬─────┬──────────────────────┬─────────┬───────┬───────────────────────────┐",
                    "│   │ ID  │ Title                │ Profile │ Phase │ Created                   │",
                    "├───┼─────┼──────────────────────┼─────────┼───────┼───────────────────────────┤",
                    "│   │ a-1 │ Export [beta] as CSV │ feature │ new   │ 2026-11-29T14:15:00+01:00 │",
                    "│ * │ b-2 │ Fix login            │ bugfix  │ spec  │ 2026-11-29T15:00:00+01:00 │",
                    "└───┴─────┴──────────────────────┴─────────┴───────┴───────────────────────────┘",
                    "Warning pointer-invalid: The pointer [x] is not valid."
                ]
            },
            {
                "list, brackets in every column",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureListData>.Success(
                        new FeatureListData([new FeatureListItem("[i]", "[t]", "[p]", "[ph]", "[c]", IsCurrent: true)]),
                        []),
                    console),
                [
                    "┌───┬─────┬───────┬─────────┬───────┬─────────┐",
                    "│   │ ID  │ Title │ Profile │ Phase │ Created │",
                    "├───┼─────┼───────┼─────────┼───────┼─────────┤",
                    "│ * │ [i] │ [t]   │ [p]     │ [ph]  │ [c]     │",
                    "└───┴─────┴───────┴─────────┴───────┴─────────┘"
                ]
            },
            {
                "list, empty with warning",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureListData>.Success(new FeatureListData([]), [BracketWarning]),
                    console),
                [
                    "No features.",
                    "Warning pointer-invalid: The pointer [x] is not valid."
                ]
            },
            {
                "list, failure",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureListData>.Failure(
                        new ShadeKitError(ShadeKitCodes.UsageError, "Unknown phase '[foo]'."), []),
                    console),
                ["Error usage-error: Unknown phase '[foo]'."]
            },
            {
                "show, all main fields",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureShowData>.Success(
                        new FeatureShowData(ParseObject(FullFeatureJson),
                        [
                            ".shadekit/features/gh-142-login-sso/feature.json",
                            ".shadekit/features/gh-142-login-sso/notes [draft].md",
                            ".shadekit/features/gh-142-login-sso/request.md"
                        ]),
                        []),
                    console),
                [
                    "ID: gh-142-login-sso",
                    "Title: Login with [SSO]",
                    "Profile: feature",
                    "Phase: spec",
                    "Source: issue (https://github.com/acme/shop/issues/142)",
                    "Created: 2026-11-29T14:15:00+01:00",
                    "Created by: Jane [JD] Doe <jane@example.com>",
                    "Completed steps: research, refine",
                    "Plan approved: yes",
                    "Files:",
                    "  .shadekit/features/gh-142-login-sso/feature.json",
                    "  .shadekit/features/gh-142-login-sso/notes [draft].md",
                    "  .shadekit/features/gh-142-login-sso/request.md"
                ]
            },
            {
                "show, only required fields",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureShowData>.Success(
                        new FeatureShowData(ParseObject(MinimalFeatureJson), [".shadekit/features/a-1/feature.json"]),
                        []),
                    console),
                [
                    "ID: a-1",
                    "Title: Title of a-1",
                    "Profile: bugfix",
                    "Phase: new",
                    "Created: 2026-11-29T14:15:00+01:00",
                    "Files:",
                    "  .shadekit/features/a-1/feature.json"
                ]
            },
            {
                "show, text source and no completed steps",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureShowData>.Success(
                        new FeatureShowData(
                            ParseObject("""
                                        {
                                          "schemaVersion": 1, "id": "c-3", "title": "T", "profile": "feature",
                                          "phase": "new", "createdAt": "2026-11-29T14:15:00+01:00",
                                          "source": { "kind": "text", "value": null },
                                          "completedSteps": [], "planApproved": false
                                        }
                                        """),
                            [".shadekit/features/c-3/feature.json"]),
                        []),
                    console),
                [
                    "ID: c-3",
                    "Title: T",
                    "Profile: feature",
                    "Phase: new",
                    "Source: text",
                    "Created: 2026-11-29T14:15:00+01:00",
                    "Completed steps: none",
                    "Plan approved: no",
                    "Files:",
                    "  .shadekit/features/c-3/feature.json"
                ]
            },
            {
                "show, optional objects without required parts, no files, warning",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureShowData>.Success(
                        new FeatureShowData(
                            ParseObject("""
                                        {
                                          "schemaVersion": 1, "id": "d-4", "title": "T", "profile": "feature",
                                          "phase": "new", "createdAt": "2026-11-29T14:15:00+01:00",
                                          "source": { "value": "x" },
                                          "createdBy": { "name": "Jane Doe" },
                                          "completedSteps": ["research", null],
                                          "planApproved": null
                                        }
                                        """),
                            []),
                        [BracketWarning]),
                    console),
                [
                    "ID: d-4",
                    "Title: T",
                    "Profile: feature",
                    "Phase: new",
                    "Created: 2026-11-29T14:15:00+01:00",
                    "Files:",
                    "Warning pointer-invalid: The pointer [x] is not valid."
                ]
            },
            {
                "show, optional values that are not strings",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureShowData>.Success(
                        new FeatureShowData(
                            ParseObject("""
                                        {
                                          "schemaVersion": 1, "id": "e-5", "title": "T", "profile": "feature",
                                          "phase": "new", "createdAt": "2026-11-29T14:15:00+01:00",
                                          "source": { "kind": "issue", "value": 142 },
                                          "createdBy": { "name": "Jane Doe", "email": 5 },
                                          "completedSteps": ["research", 1]
                                        }
                                        """),
                            [".shadekit/features/e-5/feature.json"]),
                        []),
                    console),
                [
                    "ID: e-5",
                    "Title: T",
                    "Profile: feature",
                    "Phase: new",
                    "Source: issue",
                    "Created: 2026-11-29T14:15:00+01:00",
                    "Files:",
                    "  .shadekit/features/e-5/feature.json"
                ]
            },
            {
                "drop",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureDropData>.Success(
                        new FeatureDropData("a-1", "Fix [x]", "spec", ".shadekit/features/a-1",
                            [".shadekit/features/a-1/feature.json", ".shadekit/features/a-1/request.md"],
                            PointerRemoved: true),
                        [new ShadeKitWarning(ShadeKitCodes.CurrentFeatureDropped, "It was current.")]),
                    console),
                [
                    "Dropped feature: a-1",
                    "Title: Fix [x]",
                    "Phase: spec",
                    "Pointer removed: yes",
                    "Deleted files:",
                    "  .shadekit/features/a-1/feature.json",
                    "  .shadekit/features/a-1/request.md",
                    "Warning current-feature-dropped: It was current."
                ]
            },
            {
                "drop, no valid feature",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureDropData>.Success(
                        new FeatureDropData("a-1", Title: null, Phase: null, ".shadekit/features/a-1", [],
                            PointerRemoved: false), []),
                    console),
                ["Dropped feature: a-1", "Pointer removed: no", "Deleted files: none"]
            },
            {
                "show, failure",
                console => FeatureTextRenderer.Render(
                    Envelope<FeatureShowData>.Failure(
                        new ShadeKitError(ShadeKitCodes.NoCurrentFeature, "There is no current feature."),
                        [BracketWarning]),
                    console),
                [
                    "Warning pointer-invalid: The pointer [x] is not valid.",
                    "Error no-current-feature: There is no current feature."
                ]
            }
        };

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-5")]
    [MemberData(nameof(Envelopes))]
    public void Render_FeatureEnvelopes_PrintsSpecifiedLines(string scenario, Action<IAnsiConsole> render,
        string[] expectedLines)
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue).SupportsUnicode(true);

        // Act
        render(console);

        // Assert
        console.Output.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0)
            .Should().Equal(expectedLines, scenario);
    }

    public static TheoryData<string, Action<IAnsiConsole>> NullEnvelopes =>
        new TheoryData<string, Action<IAnsiConsole>>
        {
            { "new", console => FeatureTextRenderer.Render((Envelope<FeatureNewData>)null!, console) },
            { "current", console => FeatureTextRenderer.Render((Envelope<FeatureCurrentData>)null!, console) },
            { "set", console => FeatureTextRenderer.Render((Envelope<FeatureSetData>)null!, console) },
            { "list", console => FeatureTextRenderer.Render((Envelope<FeatureListData>)null!, console) },
            { "show", console => FeatureTextRenderer.Render((Envelope<FeatureShowData>)null!, console) },
            { "drop", console => FeatureTextRenderer.Render((Envelope<FeatureDropData>)null!, console) }
        };

    public static TheoryData<string, Action> NullConsoles => new TheoryData<string, Action>
    {
        {
            "new",
            () => FeatureTextRenderer.Render(
                Envelope<FeatureNewData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, "x"), []), null!)
        },
        {
            "current",
            () => FeatureTextRenderer.Render(
                Envelope<FeatureCurrentData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, "x"), []), null!)
        },
        {
            "set",
            () => FeatureTextRenderer.Render(
                Envelope<FeatureSetData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, "x"), []), null!)
        },
        {
            "list",
            () => FeatureTextRenderer.Render(
                Envelope<FeatureListData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, "x"), []), null!)
        },
        {
            "show",
            () => FeatureTextRenderer.Render(
                Envelope<FeatureShowData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, "x"), []), null!)
        },
        {
            "drop",
            () => FeatureTextRenderer.Render(
                Envelope<FeatureDropData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, "x"), []), null!)
        }
    };

    [Theory]
    [MemberData(nameof(NullEnvelopes))]
    public void Render_NullEnvelope_ThrowsArgumentNullException(string command, Action<IAnsiConsole> render)
    {
        // Arrange
        using var console = new TestConsole();

        // Act
        var act = () => render(console);

        // Assert
        act.Should().Throw<ArgumentNullException>(command).WithParameterName("envelope");
        console.Output.Should().BeEmpty(command);
    }

    [Theory]
    [MemberData(nameof(NullConsoles))]
    public void Render_NullConsole_ThrowsArgumentNullException(string command, Action render)
    {
        // Act
        var act = render;

        // Assert
        act.Should().Throw<ArgumentNullException>(command).WithParameterName("console");
    }

    private static JsonObject ParseObject(string json)
    {
        return JsonNode.Parse(json)!.AsObject();
    }
}
