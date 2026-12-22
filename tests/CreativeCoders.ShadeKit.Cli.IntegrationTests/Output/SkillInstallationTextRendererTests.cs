using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using Spectre.Console.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Output;

public class SkillInstallationTextRendererTests
{
    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    public void Render_InstallationData_ListsEverySkill()
    {
        // Arrange
        var envelope = Success(
            new SkillDirectoryReport("/home/my [user]/.agents/skills", ["codex", "copilot"],
            [
                new SkillReport("shade-kit-a", SkillResult.Created),
                new SkillReport("shade-kit-[b]", SkillResult.Updated),
                new SkillReport("shade-kit-c", SkillResult.Unchanged),
                new SkillReport("shade-kit-d", SkillResult.Moved)
            ]),
            new SkillDirectoryReport("/home/my [user]/.claude/skills", ["claude"],
                [new SkillReport("shade-kit-a", SkillResult.Unchanged)]));

        // Act
        var lines = Render(envelope);

        // Assert
        lines.Should().Equal(
            "Skills folder: /home/my [user]/.agents/skills (codex, copilot)",
            "  created    shade-kit-a",
            "  updated    shade-kit-[b]",
            "  unchanged  shade-kit-c",
            "  moved      shade-kit-d",
            "Skills folder: /home/my [user]/.claude/skills (claude)",
            "  unchanged  shade-kit-a");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    public void Render_DirectoryWithoutAgents_SaysThatNoAgentIsLeft()
    {
        // Arrange
        var envelope = Success(new SkillDirectoryReport("/home/me/.agents/skills", [],
            [new SkillReport("shade-kit-a", SkillResult.Removed)]));

        // Act
        var lines = Render(envelope);

        // Assert
        lines.Should().Equal(
            "Skills folder: /home/me/.agents/skills (no agent left)",
            "  removed    shade-kit-a");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-12")]
    public void Render_NoDirectories_PrintsOnlyWarning()
    {
        // Arrange
        var envelope = Envelope<SkillInstallationData>.Success(new SkillInstallationData("1.2.0", []),
            [new ShadeKitWarning(ShadeKitCodes.NothingInstalled, "No skills are installed.")]);

        // Act
        var lines = Render(envelope);

        // Assert
        lines.Should().Equal("Warning nothing-installed: No skills are installed.");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void Render_Conflicts_PrintsEveryWarningThenError()
    {
        // Arrange
        var envelope = Envelope<SkillInstallationData>.Failure(
            new ShadeKitError(ShadeKitCodes.SkillConflict, "Nothing was changed: 2 [skill] folders."),
            [
                new ShadeKitWarning(ShadeKitCodes.SkillModified, "'/home/[me]/a' was changed."),
                new ShadeKitWarning(ShadeKitCodes.SkillNotManaged, "'/home/[me]/b' was not installed.")
            ]);

        // Act
        var lines = Render(envelope);

        // Assert
        lines.Should().Equal(
            "Warning skill-modified: '/home/[me]/a' was changed.",
            "Warning skill-not-managed: '/home/[me]/b' was not installed.",
            "Error skill-conflict: Nothing was changed: 2 [skill] folders.");
    }

    private static Envelope<SkillInstallationData> Success(params SkillDirectoryReport[] directories)
    {
        return Envelope<SkillInstallationData>.Success(new SkillInstallationData("1.2.0", directories), []);
    }

    private static List<string> Render(Envelope<SkillInstallationData> envelope)
    {
        using var console = new TestConsole().Width(int.MaxValue);

        SkillInstallationTextRenderer.Render(envelope, console);

        return console.Output.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0).ToList();
    }
}
