using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

public class InitCommandTests
{
    [Fact]
    [Trait("Requirement", "FR-22")]
    public async Task Init_JsonOutsideRepository_StdoutIsExactlyOneEnvelope()
    {
        // Arrange
        using var directory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunAsync(directory.Path, "init", "--json");

        // Assert
        result.StandardOutput.Should().StartWith("{").And.EndWith("}\n");
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.GetProperty("ok").GetBoolean().Should().BeFalse();
        envelope.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
        envelope.GetProperty("warnings").GetArrayLength().Should().Be(0);
        envelope.GetProperty("error").GetProperty("code").GetString().Should().Be(ShadeKitCodes.NotAGitRepo);
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
    }

    [Fact]
    [Trait("Requirement", "FR-22")]
    public async Task Init_JsonInsideRepository_StdoutIsExactlyOneSuccessEnvelope()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.StandardOutput.Should().StartWith("{").And.EndWith("}\n");
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.GetProperty("ok").GetBoolean().Should().BeTrue();
        envelope.GetProperty("data").GetProperty("root").GetString().Should().Be(repository.Root);
        envelope.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
        result.StandardError.Should().BeEmpty();
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success);
    }

    [Fact]
    [Trait("Requirement", "FR-21")]
    public async Task Init_TextOutsideRepository_PrintsErrorLineWithoutEnvelope()
    {
        // Arrange
        using var directory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunAsync(directory.Path, "init");

        // Assert
        result.StandardOutput.Should().Be(
            $"Error {ShadeKitCodes.NotAGitRepo}: '{directory.Path}' is not inside a git working tree."
            + Environment.NewLine);
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
    }

    [Fact]
    [Trait("Requirement", "FR-21")]
    public async Task Init_TextRedirectedOnGitHubActions_PrintsNoAnsiEscapeSequences()
    {
        // Arrange
        using var directory = TempDirectory.Create();
        var startInfo = ShadeKitProcess.CreateStartInfo(directory.Path, "init");
        startInfo.Environment["GITHUB_ACTIONS"] = "true";

        // Act
        var result = await ProcessRunner.RunAsync(startInfo);

        // Assert
        result.StandardOutput.Should().Be(
            $"Error {ShadeKitCodes.NotAGitRepo}: '{directory.Path}' is not inside a git working tree."
            + Environment.NewLine);
        result.StandardError.Should().NotContain("\u001b");
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
    }

    [Fact]
    [Trait("Requirement", "NFR-3")]
    public async Task Init_StdinClosed_CompletesWithoutWaitingForInput()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success);
        result.StandardOutput.Should().Contain(repository.Root);
        result.StandardError.Should().BeEmpty();
    }
}
