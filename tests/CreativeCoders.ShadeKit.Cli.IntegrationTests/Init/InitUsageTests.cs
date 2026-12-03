using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

public class InitUsageTests
{
    private const string Created = "created";

    // FR-7 paths in their order, then the agent files (spec cli-init-command §6.5, decision P-1).
    private static readonly string[] FreshRepositoryEntryPaths =
    [
        ".shadekit/config.json",
        ".shadekit/.gitignore",
        ".shadekit/templates/spec.md",
        ".shadekit/templates/research.md",
        ".shadekit/templates/diagnosis.md",
        ".shadekit/templates/plan.md",
        ".shadekit/templates/review.md",
        ".shadekit/templates/verification.md",
        ".shadekit/templates/report.md",
        ".shadekit/templates/discussion.md",
        ".shadekit/templates/checks/definition-of-ready.md",
        ".shadekit/templates/checks/definition-of-done.md",
        ".shadekit/features/.gitkeep",
        ".shadekit/discussions/.gitkeep",
        "AGENTS.md",
        "CLAUDE.md"
    ];

    [Fact]
    [Trait("Requirement", "AC-14")]
    public async Task Init_JsonFreshRepositoryAndUnknownOption_WritesSuccessEnvelopeThenUsageError()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();

        // Act
        var success = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");
        var unknownOption = await ShadeKitProcess.RunAsync(repository.Root, "init", "--bogus", "--json");

        // Assert
        success.ExitCode.Should().Be(ShadeKitExitCodes.Success, success.StandardOutput + success.StandardError);
        using (var envelope = JsonDocument.Parse(success.StandardOutput))
        {
            var root = envelope.RootElement;
            root.GetProperty("ok").GetBoolean().Should().BeTrue();
            root.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
            root.GetProperty("warnings").GetArrayLength().Should().Be(0);
            root.GetProperty("data").GetProperty("entries").EnumerateArray()
                .Select(entry => (entry.GetProperty("path").GetString(), entry.GetProperty("result").GetString()))
                .Should().Equal(FreshRepositoryEntryPaths.Select(path => ((string?)path, (string?)Created)));
        }

        unknownOption.ExitCode.Should().Be(ShadeKitExitCodes.Usage,
            unknownOption.StandardOutput + unknownOption.StandardError);
        unknownOption.ErrorCode().Should().Be(ShadeKitCodes.UsageError);
    }

    [Fact]
    [Trait("Requirement", "AC-22")]
    public async Task Init_UnknownOptionOrCommand_ExitsWithTwo()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();

        // Act
        var json = await ShadeKitProcess.RunAsync(repository.Root, "init", "--bogus", "--json");
        var text = await ShadeKitProcess.RunAsync(repository.Root, "init", "--bogus");
        var unknownCommand = await ShadeKitProcess.RunAsync(repository.Root, "inti");

        // Assert
        json.ExitCode.Should().Be(ShadeKitExitCodes.Usage, json.StandardOutput + json.StandardError);
        using (var envelope = JsonDocument.Parse(json.StandardOutput))
        {
            envelope.RootElement.GetProperty("ok").GetBoolean().Should().BeFalse();
            envelope.RootElement.GetProperty("error").GetProperty("code").GetString()
                .Should().Be(ShadeKitCodes.UsageError);
        }

        text.ExitCode.Should().Be(ShadeKitExitCodes.Usage, text.StandardOutput + text.StandardError);
        text.StandardOutput.Should().BeEmpty();
        text.StandardError.Should().NotBeNullOrWhiteSpace();

        unknownCommand.ExitCode.Should().Be(ShadeKitExitCodes.Usage,
            unknownCommand.StandardOutput + unknownCommand.StandardError);

        Directory.EnumerateFileSystemEntries(repository.Root).Select(Path.GetFileName).Should().Equal(".git");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-4")]
    public async Task Init_JsonBeforeStrayArgument_ExitsWithUsageErrorEnvelope()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json", "extra");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Usage, result.StandardOutput + result.StandardError);
        using (var envelope = JsonDocument.Parse(result.StandardOutput))
        {
            var root = envelope.RootElement;
            root.GetProperty("ok").GetBoolean().Should().BeFalse();
            root.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
            root.GetProperty("error").GetProperty("code").GetString().Should().Be(ShadeKitCodes.UsageError);
        }

        Directory.EnumerateFileSystemEntries(repository.Root).Select(Path.GetFileName).Should().Equal(".git");
    }
}
