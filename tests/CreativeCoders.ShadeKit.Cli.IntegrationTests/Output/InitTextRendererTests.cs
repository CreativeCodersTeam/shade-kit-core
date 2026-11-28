using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Output;

public class InitTextRendererTests
{
    private const string Root = "/repos/my [team] repo";

    public static TheoryData<InitOutcome, string[]> Outcomes => new TheoryData<InitOutcome, string[]>
    {
        {
            new InitOutcome(
                new InitData(Root,
                [
                    new InitEntry(".shadekit/config.json", EntryResult.Created),
                    new InitEntry(".shadekit/templates/[draft].md", EntryResult.Skipped),
                    new InitEntry("AGENTS.md", EntryResult.Updated),
                    new InitEntry("CLAUDE.md", EntryResult.Unchanged)
                ]),
                [new ShadeKitWarning(ShadeKitCodes.ManagedSectionMalformed, "AGENTS.md has [one] begin marker.")],
                Error: null),
            [
                $"Repository root: {Root}",
                "  created    .shadekit/config.json",
                "  skipped    .shadekit/templates/[draft].md",
                "  updated    AGENTS.md",
                "  unchanged  CLAUDE.md",
                "Warning managed-section-malformed: AGENTS.md has [one] begin marker."
            ]
        },
        {
            new InitOutcome(new InitData(Root, Entries: []), Warnings: [], Error: null),
            [$"Repository root: {Root}"]
        },
        {
            new InitOutcome(Data: null, Warnings: [],
                new ShadeKitError(ShadeKitCodes.NotAGitRepo, "'/tmp/[x]' is not inside a git working tree.")),
            ["Error not-a-git-repo: '/tmp/[x]' is not inside a git working tree."]
        }
    };

    [Theory]
    [Trait("Requirement", "FR-21")]
    [MemberData(nameof(Outcomes))]
    public void Render_Outcome_PrintsRootEntriesWarningsAndErrors(InitOutcome outcome, string[] expectedLines)
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue);

        // Act
        InitTextRenderer.Render(outcome, console);

        // Assert
        console.Output.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0)
            .Should().Equal(expectedLines);
    }
}
