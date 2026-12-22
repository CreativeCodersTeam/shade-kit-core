using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Skills;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class SkillTargetsTests
{
    private static readonly string UserFolderPath = MockUnixSupport.Path(@"C:\Users\me");

    [Theory]
    [InlineData("claude", SkillTarget.Claude, @"C:\Users\me\.claude\skills")]
    [InlineData("copilot", SkillTarget.Agents, @"C:\Users\me\.agents\skills")]
    [InlineData("codex", SkillTarget.Agents, @"C:\Users\me\.agents\skills")]
    [InlineData("antigravity", SkillTarget.Gemini, @"C:\Users\me\.gemini\config\skills")]
    [Trait("Requirement", "cli-skill-install:FR-7")]
    public void ForAgent_ShippedTable_ReturnsTargetAndSkillsFolder(string agent, SkillTarget expectedTarget,
        string expectedFolder)
    {
        // Arrange
        var sut = SkillTargets.Shipped;

        // Act
        var row = sut.ForAgent(agent);

        // Assert
        row.Target.Should().Be(expectedTarget);
        row.GetSkillsFolder(UserFolderPath).Should().Be(MockUnixSupport.Path(expectedFolder));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-7")]
    public void Rows_ShippedTable_ServeEveryKnownAgentAndTargetOnce()
    {
        // Arrange
        var sut = SkillTargets.Shipped;

        // Act
        var rows = sut.Rows;

        // Assert
        rows.SelectMany(row => row.Agents).Should().BeEquivalentTo(SkillAgents.Known);
        rows.Select(row => row.Target).Should().BeEquivalentTo(Enum.GetValues<SkillTarget>());
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-7")]
    public void ForAgent_OtherTable_ReturnsFolderOfThatTable()
    {
        // Arrange
        var sut = new SkillTargets([new SkillTargetRow(SkillTarget.Agents, ".codex/skills", ["codex"])]);

        // Act
        var folder = sut.ForAgent("codex").GetSkillsFolder(UserFolderPath);

        // Assert
        folder.Should().Be(MockUnixSupport.Path(@"C:\Users\me\.codex\skills"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-7")]
    public void ForAgent_AgentNotInTable_ThrowsArgumentException()
    {
        // Arrange
        var sut = SkillTargets.Shipped;

        // Act
        var act = () => sut.ForAgent("Claude");

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("*'Claude'*");
    }
}
