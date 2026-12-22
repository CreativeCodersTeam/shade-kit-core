using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Skills;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

// Only the rule is tested, so no test depends on the real user folder.
public class UserFolderTests
{
    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("relative/folder")]
    [Trait("Requirement", "cli-skill-install:FR-8")]
    public void ToUsablePath_NoUsableFolder_ReturnsNull(string reportedPath)
    {
        // Arrange — the reported path is given by the theory data

        // Act
        var path = UserFolder.ToUsablePath(reportedPath);

        // Assert
        path.Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-8")]
    public void ToUsablePath_AbsoluteFolder_ReturnsFolder()
    {
        // Arrange
        var reportedPath = MockUnixSupport.Path(@"C:\Users\me");

        // Act
        var path = UserFolder.ToUsablePath(reportedPath);

        // Assert
        path.Should().Be(reportedPath);
    }
}
