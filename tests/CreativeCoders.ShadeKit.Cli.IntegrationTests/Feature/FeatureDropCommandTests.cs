using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.Feature.Drop;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using FakeItEasy;
using Spectre.Console.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Feature;

// Checks the request that the command builds from its options. A child process cannot show it, because its redirected
// streams already keep the prompt from asking.
public class FeatureDropCommandTests
{
    [Theory]
    [Trait("Requirement", "cli-feature-drop:FR-4")]
    [Trait("Requirement", "cli-feature-drop:FR-5")]
    [InlineData(false, false, false, true)]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, true, true)]
    [InlineData(true, true, true, false)]
    public async Task ExecuteAsync_Options_AllowsPromptOnlyWithoutJsonAndConfirmsOnlyWithYes(bool yes, bool json,
        bool expectedConfirmed, bool expectedAllowPrompt)
    {
        // Arrange
        FeatureDropRequest? request = null;
        var service = A.Fake<IFeatureDropService>();
        A.CallTo(() => service.DropAsync(A<FeatureDropRequest>._, A<CancellationToken>._))
            .Invokes((FeatureDropRequest passed, CancellationToken _) => request = passed)
            .Returns(Envelope<FeatureDropData>.Failure(
                new ShadeKitError(ShadeKitCodes.ConfirmationRequired, "x"), []));
        using var console = new TestConsole();
        var sut = new FeatureDropCommand(service, A.Fake<IJsonOutput>(), console);

        // Act
        var result = await sut.ExecuteAsync(new FeatureDropOptions { Id = "a-1", Yes = yes, Json = json });

        // Assert
        request.Should().Be(new FeatureDropRequest(Environment.CurrentDirectory, "a-1", expectedConfirmed,
            expectedAllowPrompt));
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
    }
}
