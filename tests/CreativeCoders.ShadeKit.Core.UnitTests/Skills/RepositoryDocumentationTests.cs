using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class RepositoryDocumentationTests
{
    [Fact]
    [Trait("Requirement", "skill-status:FR-12")]
    public void Readme_WorkflowSection_NamesStatusSkill()
    {
        // Arrange
        var readme = RepositorySkills.ReadRepositoryFile("README.md");

        // Act
        var workflowSection = RepositorySkills.ExtractSection(readme, "Workflow") ?? string.Empty;

        // Assert
        workflowSection.Should().Contain("`/shade-kit-status`");
    }
}
