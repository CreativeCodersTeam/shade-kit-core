using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class SkillCliCallsTests
{
    private const string StatusSkillName = "shade-kit-status";

    // The commands that read the workflow state and write nothing (spec skill-status FR-3).
    private static readonly string[] ReadingCommands = ["version", "status", "feature list"];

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
}
