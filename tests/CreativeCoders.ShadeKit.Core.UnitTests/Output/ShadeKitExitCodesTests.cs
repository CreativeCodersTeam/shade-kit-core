using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Output;

public class ShadeKitExitCodesTests
{
    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-3")]
    [InlineData(null, 0)]
    [InlineData(ShadeKitCodes.UsageError, 2)]
    [InlineData(ShadeKitCodes.NotAGitRepo, 1)]
    [InlineData(ShadeKitCodes.IoError, 1)]
    [InlineData(ShadeKitCodes.NotInitialized, 1)]
    [InlineData(ShadeKitCodes.ConfigInvalid, 1)]
    [InlineData(ShadeKitCodes.FeatureInvalid, 1)]
    [InlineData("unknown-code", 1)]
    public void For_Error_ReturnsExitCodeOfErrorKind(string? errorCode, int expectedExitCode)
    {
        // Arrange
        var error = errorCode is null ? null : new ShadeKitError(errorCode, "message");

        // Act
        var exitCode = ShadeKitExitCodes.For(error);

        // Assert
        exitCode.Should().Be(expectedExitCode);
    }
}
