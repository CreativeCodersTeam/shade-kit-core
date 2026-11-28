using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

public class InitRepositoryLinkTests
{
    private const string AgentsMdPath = "AGENTS.md";

    private const string ClaudeMdPath = "CLAUDE.md";

    [Fact]
    [Trait("Requirement", "NFR-7")]
    [Trait("Requirement", "FR-24")]
    public async Task Init_AgentsMdLinkToOutsideRoot_FailsWithIoErrorAndLeavesTargetUntouched()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        using var outside = TempDirectory.Create();
        var outsideFile = Path.Combine(outside.Path, "outside.txt");
        var outsideContent = "outside\n"u8.ToArray();
        await File.WriteAllBytesAsync(outsideFile, outsideContent, TestContext.Current.CancellationToken);
        File.CreateSymbolicLink(Path.Combine(repository.Root, AgentsMdPath),
            Path.GetRelativePath(repository.Root, outsideFile));

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure, result.StandardOutput + result.StandardError);
        ReadError(result).Should().Be((ShadeKitCodes.IoError,
            $"'{AgentsMdPath}' is a link to a path outside the repository root. ({AgentsMdPath})"));
        (await File.ReadAllBytesAsync(outsideFile, TestContext.Current.CancellationToken))
            .Should().Equal(outsideContent);
        File.Exists(Path.Combine(repository.Root, ClaudeMdPath)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    [Trait("Requirement", "FR-24")]
    public async Task Init_ShadeKitDirectoryLinkToOutsideRoot_FailsWithIoErrorAndCreatesNothingOutside()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        using var outside = TempDirectory.Create();
        Directory.CreateSymbolicLink(Path.Combine(repository.Root, ".shadekit"), outside.Path);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure, result.StandardOutput + result.StandardError);
        ReadError(result).Should().Be((ShadeKitCodes.IoError,
            "'.shadekit' is a link to a path outside the repository root. (.shadekit/config.json)"));
        Directory.EnumerateFileSystemEntries(outside.Path).Should().BeEmpty();
        File.Exists(Path.Combine(repository.Root, AgentsMdPath)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public async Task Init_ClaudeMdLinkToAgentsMdInsideRoot_UpdatesAgentsMdAndReportsClaudeMdUnchanged()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var agentsMdFullPath = Path.Combine(repository.Root, AgentsMdPath);
        var claudeMdFullPath = Path.Combine(repository.Root, ClaudeMdPath);
        await File.WriteAllBytesAsync(agentsMdFullPath, "# Project\n"u8.ToArray(),
            TestContext.Current.CancellationToken);
        File.CreateSymbolicLink(claudeMdFullPath, AgentsMdPath);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        ReadEntries(result).TakeLast(2).Should().Equal(
            KeyValuePair.Create(AgentsMdPath, "updated"),
            KeyValuePair.Create(ClaudeMdPath, "unchanged"));
        new FileInfo(claudeMdFullPath).LinkTarget.Should().Be(AgentsMdPath);
    }

    private static (string Code, string Message) ReadError(ProcessResult result)
    {
        using var document = JsonDocument.Parse(result.StandardOutput);
        var error = document.RootElement.GetProperty("error");

        return (error.GetProperty("code").GetString() ?? string.Empty,
            error.GetProperty("message").GetString() ?? string.Empty);
    }

    // The entries in the order of data.entries, as pairs of path and result.
    private static List<KeyValuePair<string, string>> ReadEntries(ProcessResult result)
    {
        using var document = JsonDocument.Parse(result.StandardOutput);

        return document.RootElement.GetProperty("data").GetProperty("entries").EnumerateArray()
            .Select(entry => KeyValuePair.Create(
                entry.GetProperty("path").GetString() ?? string.Empty,
                entry.GetProperty("result").GetString() ?? string.Empty))
            .ToList();
    }
}
