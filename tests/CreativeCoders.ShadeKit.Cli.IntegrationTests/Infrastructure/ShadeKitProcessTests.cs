using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

public class ShadeKitProcessTests
{
    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-28")]
    [InlineData("install", "--agent", "claude")]
    [InlineData("update")]
    [InlineData("--json", "uninstall", "--agent", "claude")]
    public async Task RunAsync_CommandThatWritesToUserFolder_ThrowsArgumentException(params string[] args)
    {
        // Arrange
        using var directory = TempDirectory.Create();

        // Act
        var act = () => ShadeKitProcess.RunAsync(directory.Path, args);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>().WithParameterName(nameof(args));
    }
}
