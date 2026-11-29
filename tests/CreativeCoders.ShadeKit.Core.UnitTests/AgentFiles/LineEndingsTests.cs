using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.AgentFiles;

namespace CreativeCoders.ShadeKit.Core.UnitTests.AgentFiles;

public class LineEndingsTests
{
    [Theory]
    [Trait("Requirement", "FR-27")]
    [InlineData("a\r\nb\r\n", "\r\n")]
    [InlineData("a\r\nb", "\r\n")]
    [InlineData("a\nb\n", "\n")]
    [InlineData("a\r\nb\n", "\n")]
    [InlineData("a\nb\r\n", "\n")]
    [InlineData("no line break", "\n")]
    [InlineData("", "\n")]
    [InlineData("\r\n", "\r\n")]
    [InlineData("\n", "\n")]
    [InlineData("\nA\r\nB\r\n", "\n")]
    [InlineData("a\rb\r\nc", "\r\n")]
    public void DetectLineBreak_Content_ReturnsCrLfOnlyWhenEveryBreakIsCrLf(string content, string expected)
    {
        // Arrange — the content is given by the theory data

        // Act
        var lineBreak = LineEndings.DetectLineBreak(content);

        // Assert
        lineBreak.Should().Be(expected);
    }

    [Fact]
    public void DetectLineBreak_LoneCarriageReturnOnly_ReturnsLf()
    {
        // Arrange
        const string content = "a\rb";

        // Act
        var lineBreak = LineEndings.DetectLineBreak(content);

        // Assert
        lineBreak.Should().Be("\n");
    }

    [Fact]
    public void DetectLineBreak_NullContent_ThrowsArgumentNullException()
    {
        // Arrange
        string? content = null;

        // Act
        var act = () => LineEndings.DetectLineBreak(content!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("content");
    }
}
