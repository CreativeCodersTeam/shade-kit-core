using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.Output;
using Spectre.Console.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Output;

public class ConsoleConfirmationPromptTests
{
    private const string Question = "Drop the feature 'a-1' (\"Fix [x]\")?";

    [Theory]
    [Trait("Requirement", "cli-feature-drop:FR-5")]
    [InlineData("y", true)]
    [InlineData("n", false)]
    [InlineData("", false)]
    public async Task ConfirmAsync_Answer_ReturnsAnswer(string answer, bool expected)
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue).Interactive();
        console.Input.PushTextWithEnter(answer);
        var sut = new ConsoleConfirmationPrompt(console);

        // Act
        var confirmed = await sut.ConfirmAsync(Question, TestContext.Current.CancellationToken);

        // Assert
        confirmed.Should().Be(expected);
        console.Output.Should().Contain(Question, "square brackets in a title are printed as they are");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-5")]
    public async Task ConfirmAsync_NoTerminal_ReturnsFalseWithoutOutput()
    {
        // Arrange
        using var console = new TestConsole().Width(int.MaxValue);
        console.Profile.Capabilities.Interactive = false;
        console.Input.PushTextWithEnter("y");
        var sut = new ConsoleConfirmationPrompt(console);

        // Act
        var confirmed = await sut.ConfirmAsync(Question, TestContext.Current.CancellationToken);

        // Assert
        confirmed.Should().BeFalse();
        console.Output.Should().BeEmpty();
    }

    [Fact]
    public async Task ConfirmAsync_NullQuestion_ThrowsArgumentNullException()
    {
        // Arrange
        using var console = new TestConsole();
        var sut = new ConsoleConfirmationPrompt(console);

        // Act
        var act = () => sut.ConfirmAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("question");
    }
}
