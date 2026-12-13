using System.Text.RegularExpressions;
using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public partial class SkillCliCallsTests
{
    private const string StatusSkillName = "shade-kit-status";

    // The commands that read the workflow state and write nothing (spec skill-status FR-3).
    private static readonly string[] ReadingCommands = ["version", "status", "feature list"];

    private const string ResearchSkillName = "shade-kit-research";

    // The reading commands plus the two writing calls of the Research step (spec skill-research FR-3).
    private static readonly string[] ResearchCommands =
        ["version", "status", "feature list", "phase enter spec", "step done research"];

    [Fact]
    [Trait("Requirement", "skill-status:FR-3")]
    public void CliCalls_StatusSkill_CallOnlyReadingCommands()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(StatusSkillName);

        // Act
        var commands = RepositorySkills.ExtractCliCalls(content).Select(RepositorySkills.GetCliCommand).ToList();

        // Assert
        commands.Should().NotBeEmpty("the CLI calls table must list the calls of the skill");
        commands.Should().OnlyContain(command => ReadingCommands.Contains(command),
            "shade-kit-status moves no phase and writes nothing");
    }

    [Fact]
    [Trait("Requirement", "skill-status:FR-3")]
    public void CliCalls_StatusSkill_NameStatusCommand()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(StatusSkillName);

        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().Contain("shade-kit status --json");
    }

    [Fact]
    [Trait("Requirement", "skill-new:FR-2")]
    public void CliCalls_NewSkill_ListActiveFeatures()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-new");

        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().Contain("shade-kit feature list --active --json",
            "shade-kit-new warns about the other active features before it creates one");
    }

    [Fact]
    [Trait("Requirement", "skill-research:FR-3")]
    public void CliCalls_ResearchSkill_CallOnlyStatusPhaseEnterSpecAndStepDoneResearch()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(ResearchSkillName);

        // Act
        var commands = RepositorySkills.ExtractCliCalls(content).Select(RepositorySkills.GetCliCommand).ToList();

        // Assert
        commands.Should().NotBeEmpty("the CLI calls table must list the calls of the skill");
        commands.Should().OnlyContain(command => ResearchCommands.Contains(command),
            "shade-kit-research changes the workflow state only by entering spec and recording the research step");
    }

    [Fact]
    [Trait("Requirement", "skill-research:FR-3")]
    public void CliCalls_ResearchSkill_NamePhaseEnterSpecAndStepDoneResearch()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(ResearchSkillName);

        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().Contain("shade-kit phase enter spec --json");
        calls.Should().Contain("shade-kit step done research --json");
        calls.Should().NotContain("shade-kit feature current --json",
            "status --json resolves the current feature itself (spec skill-research FR-3)");
    }

    [Fact]
    [Trait("Requirement", "skill-research:FR-3")]
    public void CliCalls_ResearchSkill_TextAndTableNameTheSameCommands()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(ResearchSkillName);
        var table = RepositorySkills.ExtractSection(content, "CLI calls");
        table.Should().NotBeNullOrEmpty("the skill has a CLI calls section");
        var text = content.Replace(table, string.Empty, StringComparison.Ordinal);

        // Act
        var tableCommands = RepositorySkills.ExtractCliCalls(content).Select(RepositorySkills.GetCliCommand)
            .Distinct().ToList();
        var textCommands = JsonCallRegex().Matches(text)
            .Select(match => RepositorySkills.GetCliCommand(match.Groups["call"].Value))
            .Distinct().ToList();

        // Assert
        textCommands.Should().BeEquivalentTo(tableCommands,
            "every --json call the steps make is in the CLI calls table, and every call in the table is made in the steps");
    }

    // A code span with a shade-kit call that the agent makes itself: it carries --json.
    [GeneratedRegex("`(?<call>shade-kit [^`]*--json[^`]*)`")]
    private static partial Regex JsonCallRegex();
}
