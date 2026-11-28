using System.Reflection;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Output;

public class ShadeKitCodesTests
{
    [Theory]
    [Trait("Requirement", "IF-6")]
    [InlineData(ShadeKitCodes.NotAGitRepo, "not-a-git-repo", ShadeKitExitCodes.Failure, 1)]
    [InlineData(ShadeKitCodes.BareRepo, "bare-repo", ShadeKitExitCodes.Failure, 1)]
    [InlineData(ShadeKitCodes.InsideGitDir, "inside-git-dir", ShadeKitExitCodes.Failure, 1)]
    [InlineData(ShadeKitCodes.GitNotFound, "git-not-found", ShadeKitExitCodes.Failure, 1)]
    [InlineData(ShadeKitCodes.IoError, "io-error", ShadeKitExitCodes.Failure, 1)]
    [InlineData(ShadeKitCodes.UsageError, "usage-error", ShadeKitExitCodes.Usage, 2)]
    [InlineData(ShadeKitCodes.ManagedSectionMalformed, "managed-section-malformed", ShadeKitExitCodes.Success, 0)]
    public void Codes_CodeTable_MatchSpecifiedValues(string code, string expectedCode, int exitCode,
        int expectedExitCode)
    {
        // Arrange — the code table row is given by the theory data

        // Act — the constants are compile-time values; nothing to execute

        // Assert
        code.Should().Be(expectedCode);
        exitCode.Should().Be(expectedExitCode);
    }

    [Fact]
    public void Codes_AllConstants_AreExactlyTheSpecifiedCodeTable()
    {
        // Arrange
        string[] specifiedCodes =
        [
            "not-a-git-repo", "bare-repo", "inside-git-dir", "git-not-found", "io-error", "usage-error",
            "managed-section-malformed"
        ];

        // Act
        var declaredCodes = typeof(ShadeKitCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string?)field.GetRawConstantValue())
            .ToArray();

        // Assert
        declaredCodes.Should().BeEquivalentTo(specifiedCodes);
    }
}
