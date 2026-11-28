using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.AgentFiles;

namespace CreativeCoders.ShadeKit.Core.UnitTests.AgentFiles;

public class LineEndingsTests
{
    [Theory]
    [Trait("Requirement", "FR-27")]
    [InlineData("a\r\nb\r\n", LineEnding.CrLf)]
    [InlineData("a\r\nb", LineEnding.CrLf)]
    [InlineData("a\nb\n", LineEnding.Lf)]
    [InlineData("a\r\nb\n", LineEnding.Lf)]
    [InlineData("a\nb\r\n", LineEnding.Lf)]
    [InlineData("no line break", LineEnding.Lf)]
    [InlineData("", LineEnding.Lf)]
    [InlineData("\r\n", LineEnding.CrLf)]
    [InlineData("\n", LineEnding.Lf)]
    [InlineData("\nA\r\nB\r\n", LineEnding.Lf)]
    [InlineData("a\rb\r\nc", LineEnding.CrLf)]
    public void Detect_Content_ReturnsCrLfOnlyWhenEveryBreakIsCrLf(string content, LineEnding expected)
    {
        // Arrange — the content is given by the theory data

        // Act
        var lineEnding = LineEndings.Detect(content);

        // Assert
        lineEnding.Should().Be(expected);
    }

    [Fact]
    public void Detect_LoneCarriageReturnOnly_ReturnsLf()
    {
        // Arrange
        const string content = "a\rb";

        // Act
        var lineEnding = LineEndings.Detect(content);

        // Assert
        lineEnding.Should().Be(LineEnding.Lf);
    }

    [Theory]
    [InlineData("a\nb\n", LineEnding.Lf, "a\nb\n")]
    [InlineData("a\nb\n", LineEnding.CrLf, "a\r\nb\r\n")]
    [InlineData("\n\n", LineEnding.CrLf, "\r\n\r\n")]
    [InlineData("no line break", LineEnding.CrLf, "no line break")]
    [InlineData("", LineEnding.CrLf, "")]
    public void Convert_LfText_UsesRequestedLineEnding(string lfText, LineEnding lineEnding, string expected)
    {
        // Arrange — the text and the line ending are given by the theory data

        // Act
        var converted = LineEndings.Convert(lfText, lineEnding);

        // Assert
        converted.Should().Be(expected);
    }

    [Fact]
    public void Detect_NullContent_ThrowsArgumentNullException()
    {
        // Arrange
        string? content = null;

        // Act
        var act = () => LineEndings.Detect(content!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("content");
    }

    [Fact]
    public void Convert_NullText_ThrowsArgumentNullException()
    {
        // Arrange
        string? lfText = null;

        // Act
        var act = () => LineEndings.Convert(lfText!, LineEnding.CrLf);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("lfText");
    }

    [Fact]
    public void Convert_UndefinedLineEnding_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        const LineEnding lineEnding = (LineEnding)42;

        // Act
        var act = () => LineEndings.Convert("a\n", lineEnding);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("lineEnding");
    }
}
