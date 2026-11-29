using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

// These tests check what init does to files and links, so they run init in-process.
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
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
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
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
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
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Entries.TakeLast(2).Should().Equal(
            new InitEntry(AgentsMdPath, EntryResult.Updated),
            new InitEntry(ClaudeMdPath, EntryResult.Unchanged));
        new FileInfo(claudeMdFullPath).LinkTarget.Should().Be(AgentsMdPath);
    }
}
