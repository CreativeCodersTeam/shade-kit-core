using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Skills;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class SkillPathComparerTests
{
    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Current_PathsThatDifferInCase_AreEqualOnlyOnWindows()
    {
        // Arrange
        var sut = SkillPathComparer.Current;

        // Act
        var areEqual = sut.Equals("/Users/me/Skills", "/users/me/skills");

        // Assert
        areEqual.Should().Be(OperatingSystem.IsWindows());
    }
}
