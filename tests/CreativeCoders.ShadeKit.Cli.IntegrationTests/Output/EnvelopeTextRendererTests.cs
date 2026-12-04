using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Versions;
using Spectre.Console;
using Spectre.Console.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Output;

public class EnvelopeTextRendererTests
{
    [Fact]
    public void Render_SuccessEnvelopeWithWarning_WritesDataBeforeWarning()
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue);
        var envelope = Envelope<VersionData>.Success(new VersionData("1.2.0", 1),
            [new ShadeKitWarning("some-warning", "Something to note.")]);

        // Act
        EnvelopeTextRenderer.Render(envelope, console, WriteVersion);

        // Assert
        Lines(console).Should().Equal("data 1.2.0", "Warning some-warning: Something to note.");
    }

    [Fact]
    public void Render_FailureEnvelope_SkipsDataAndWritesError()
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue);
        var envelope = Envelope<VersionData>.Failure(new ShadeKitError("some-error", "Something failed."), []);
        var renderDataCalled = false;

        // Act
        EnvelopeTextRenderer.Render(envelope, console, (_, _) => renderDataCalled = true);

        // Assert
        renderDataCalled.Should().BeFalse();
        Lines(console).Should().Equal("Error some-error: Something failed.");
    }

    [Fact]
    public void Render_NullRenderData_ThrowsArgumentNullException()
    {
        // Arrange
        using var console = new TestConsole();
        var envelope = Envelope<VersionData>.Success(new VersionData("1.2.0", 1), []);

        // Act
        var act = () => EnvelopeTextRenderer.Render(envelope, console, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("renderData");
        console.Output.Should().BeEmpty();
    }

    private static void WriteVersion(VersionData data, IAnsiConsole console)
    {
        console.WriteLine($"data {data.Version}");
    }

    private static IEnumerable<string> Lines(TestConsole console)
    {
        return console.Output.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0);
    }
}
