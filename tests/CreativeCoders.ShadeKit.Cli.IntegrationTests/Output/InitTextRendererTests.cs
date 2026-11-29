using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Output;

public class InitTextRendererTests
{
    private const string Root = "/repos/my [team] repo";

    public static TheoryData<Envelope<InitData>, string[]> Envelopes => new TheoryData<Envelope<InitData>, string[]>
    {
        {
            Envelope<InitData>.Success(
                new InitData(Root,
                [
                    new InitEntry(".shadekit/config.json", EntryResult.Created),
                    new InitEntry(".shadekit/templates/[draft].md", EntryResult.Skipped),
                    new InitEntry("AGENTS.md", EntryResult.Updated),
                    new InitEntry("CLAUDE.md", EntryResult.Unchanged)
                ]),
                [new ShadeKitWarning(ShadeKitCodes.ManagedSectionMalformed, "AGENTS.md has [one] begin marker.")]),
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
            Envelope<InitData>.Success(new InitData(Root, Entries: []), warnings: []),
            [$"Repository root: {Root}"]
        },
        {
            Envelope<InitData>.Failure(
                new ShadeKitError(ShadeKitCodes.NotAGitRepo, "'/tmp/[x]' is not inside a git working tree."),
                warnings: []),
            ["Error not-a-git-repo: '/tmp/[x]' is not inside a git working tree."]
        }
    };

    [Theory]
    [Trait("Requirement", "FR-21")]
    [MemberData(nameof(Envelopes))]
    public void Render_Envelope_PrintsRootEntriesWarningsAndErrors(Envelope<InitData> envelope,
        string[] expectedLines)
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue);

        // Act
        InitTextRenderer.Render(envelope, console);

        // Assert
        console.Output.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0)
            .Should().Equal(expectedLines);
    }
}
