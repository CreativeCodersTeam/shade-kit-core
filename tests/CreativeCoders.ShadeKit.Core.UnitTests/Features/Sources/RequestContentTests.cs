using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features.Sources;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features.Sources;

public class RequestContentTests
{
    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-11")]
    [InlineData("Login", "Login\n")]
    [InlineData("Login\n", "Login\n")]
    [InlineData("Export customers as CSV\nwith all fields", "Export customers as CSV\nwith all fields\n")]
    [InlineData("first\r\nsecond", "first\r\nsecond\n")]
    [InlineData("first\r\nsecond\r\n", "first\r\nsecond\r\n")]
    [InlineData("first\rsecond\r", "first\rsecond\r")]
    [InlineData("  padded text \t", "  padded text \t\n")]
    [InlineData("\n\nblank lines first", "\n\nblank lines first\n")]
    [InlineData("Grüße 😀", "Grüße 😀\n")]
    [InlineData("", "\n")]
    public void FromText_Text_KeepsTextAndEndsWithLineBreak(string text, string expected)
    {
        // Act
        var content = RequestContent.FromText(text);

        // Assert
        content.Should().Equal(Encoding.UTF8.GetBytes(expected));
    }

    [Fact]
    public void FromText_Text_WritesNoByteOrderMark()
    {
        // Act
        var content = RequestContent.FromText("Login");

        // Assert
        content.Should().StartWith(Encoding.UTF8.GetBytes("L"));
    }

    [Fact]
    public void FromText_UnpairedSurrogate_ThrowsEncoderFallbackException()
    {
        // Act
        var act = () => RequestContent.FromText("broken \uD800 text");

        // Assert
        act.Should().Throw<EncoderFallbackException>();
    }

    [Fact]
    public void FromText_Null_ThrowsArgumentNullException()
    {
        // Act
        var act = () => RequestContent.FromText(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }
}
