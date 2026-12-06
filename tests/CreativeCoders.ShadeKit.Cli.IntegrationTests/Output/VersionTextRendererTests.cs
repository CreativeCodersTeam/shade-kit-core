using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Versions;
using Spectre.Console.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Output;

public class VersionTextRendererTests
{
    [Fact]
    [Trait("Requirement", "cli-version-command:FR-5")]
    public void Render_SuccessEnvelope_WritesVersionAndContractLines()
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue);
        var envelope = Envelope<VersionData>.Success(new VersionData("1.2.0-beta.1", 1), []);

        // Act
        VersionTextRenderer.Render(envelope, console);

        // Assert
        Lines(console).Should().Equal("shade-kit 1.2.0-beta.1", "CLI contract 1");
    }

    [Fact]
    [Trait("Requirement", "cli-version-command:FR-5")]
    public void Render_VersionWithSquareBrackets_WritesVersionVerbatim()
    {
        // Arrange
        // Square brackets are Spectre markup; the version must be printed as it is.
        using var console = new TestConsole().Width(int.MaxValue);
        var envelope = Envelope<VersionData>.Success(new VersionData("1.0.0-[x]", 1), []);

        // Act
        VersionTextRenderer.Render(envelope, console);

        // Assert
        Lines(console).Should().Equal("shade-kit 1.0.0-[x]", "CLI contract 1");
    }

    [Fact]
    public void Render_NullEnvelope_ThrowsArgumentNullException()
    {
        // Arrange
        using var console = new TestConsole();

        // Act
        var act = () => VersionTextRenderer.Render(null!, console);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("envelope");
        console.Output.Should().BeEmpty();
    }

    [Fact]
    public void Render_NullConsole_ThrowsArgumentNullException()
    {
        // Arrange
        var envelope = Envelope<VersionData>.Success(new VersionData("1.2.0", 1), []);

        // Act
        var act = () => VersionTextRenderer.Render(envelope, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("console");
    }

    private static IEnumerable<string> Lines(TestConsole console)
    {
        return console.Output.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0);
    }
}
