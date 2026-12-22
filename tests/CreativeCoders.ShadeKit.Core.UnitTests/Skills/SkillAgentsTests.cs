using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class SkillAgentsTests
{
    [Theory]
    [InlineData("claude", new[] { "claude" })]
    [InlineData("copilot", new[] { "copilot" })]
    [InlineData("codex", new[] { "codex" })]
    [InlineData("antigravity", new[] { "antigravity" })]
    [InlineData("copilot,claude", new[] { "claude", "copilot" })]
    [InlineData("copilot,codex,claude,antigravity", new[] { "antigravity", "claude", "codex", "copilot" })]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    public void Parse_KnownAgents_ReturnsAgentsInOrdinalOrder(string agents, string[] expected)
    {
        // Arrange — the value is given by the theory data

        // Act
        var result = SkillAgents.Parse(agents);

        // Assert
        result.Error.Should().BeNull();
        result.Agents.Should().Equal(expected);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    public void Parse_AgentNamedTwice_ReturnsAgentOnce()
    {
        // Arrange
        const string agents = "claude,codex,claude";

        // Act
        var result = SkillAgents.Parse(agents);

        // Assert
        result.Error.Should().BeNull();
        result.Agents.Should().Equal("claude", "codex");
    }

    [Theory]
    [InlineData("", "''")]
    [InlineData(",", "''")]
    [InlineData("claude,", "''")]
    [InlineData(",claude", "''")]
    [InlineData("claude,,codex", "''")]
    [InlineData(" claude", "' claude'")]
    [InlineData("claude, codex", "' codex'")]
    [InlineData("Claude", "'Claude'")]
    [InlineData("cursor", "'cursor'")]
    [InlineData("claude;codex", "'claude;codex'")]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    public void Parse_UnknownEntry_ReturnsUsageErrorNamingEntry(string agents, string expectedEntry)
    {
        // Arrange — the value is given by the theory data

        // Act
        var result = SkillAgents.Parse(agents);

        // Assert
        result.Agents.Should().BeNull();
        result.Error!.Code.Should().Be(ShadeKitCodes.UsageError);
        result.Error.Message.Should().Be(
            $"--agent '{agents}' names the unknown agent {expectedEntry}; use antigravity, claude, codex, or copilot.");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    public void Parse_NoValue_ReturnsUsageError()
    {
        // Arrange
        const string? agents = null;

        // Act
        var result = SkillAgents.Parse(agents);

        // Assert
        result.Agents.Should().BeNull();
        result.Error!.Code.Should().Be(ShadeKitCodes.UsageError);
        result.Error.Message.Should().Contain("--agent").And.Contain("antigravity, claude, codex, or copilot");
    }
}
