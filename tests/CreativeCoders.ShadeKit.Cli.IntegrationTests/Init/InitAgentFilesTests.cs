using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.AgentFiles;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

// The tests that only check file content run init in-process; the others check the command-line contract.
public class InitAgentFilesTests
{
    private const string AgentsMdPath = "AGENTS.md";

    private const string ClaudeMdPath = "CLAUDE.md";

    private const string ConfigPath = ".shadekit/config.json";

    private const string ClaudeMdImport = "@AGENTS.md\n";

    private const string Created = "created";

    private static readonly DateTime FixedPastWriteTimeUtc = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Fact]
    [Trait("Requirement", "AC-2")]
    public async Task Init_Subdirectory_CreatesEverythingAtRepositoryRoot()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var subdirectory = Path.Combine(repository.Root, "src", "nested");
        Directory.CreateDirectory(subdirectory);

        // Act
        var result = await ShadeKitProcess.RunAsync(subdirectory, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        File.Exists(Path.Combine(repository.Root, ".shadekit", "config.json")).Should().BeTrue();
        File.Exists(Path.Combine(repository.Root, AgentsMdPath)).Should().BeTrue();
        File.Exists(Path.Combine(repository.Root, ClaudeMdPath)).Should().BeTrue();
        Directory.EnumerateFileSystemEntries(subdirectory).Should().BeEmpty();

        using var document = JsonDocument.Parse(result.StandardOutput);
        document.RootElement.GetProperty("data").GetProperty("root").GetString().Should().Be(repository.Root);
        result.Entries().Should().Contain(
            KeyValuePair.Create(ConfigPath, Created),
            KeyValuePair.Create(AgentsMdPath, Created),
            KeyValuePair.Create(ClaudeMdPath, Created));
    }

    [Fact]
    [Trait("Requirement", "AC-9")]
    public async Task Init_NoAgentFiles_CreatesAgentsSectionAndClaudeImport()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();

        // Act
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();

        var agentsMd = await repository.ReadBytesAsync(AgentsMdPath);
        agentsMd.Should().Equal(Utf8(ManagedSection.Text + "\n"));
        Encoding.UTF8.GetString(agentsMd).Should().NotContainEquivalentOf("commit");
        (await repository.ReadBytesAsync(ClaudeMdPath)).Should().Equal(Utf8(ClaudeMdImport));

        envelope.Data!.Entries.TakeLast(2).Should().Equal(
            new InitEntry(AgentsMdPath, EntryResult.Created),
            new InitEntry(ClaudeMdPath, EntryResult.Created));
        envelope.Warnings.Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "AC-10")]
    public async Task Init_AgentFilesWithoutMarkers_AppendsSectionToBoth()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var agentsMdContent = Utf8("# Agents\n\nOwn agent rules: äöü.\n");
        var claudeMdContent = Utf8("# Claude\n\nOwn notes, see AGENTS.md.\n");
        await repository.WriteAsync(AgentsMdPath, agentsMdContent);
        await repository.WriteAsync(ClaudeMdPath, claudeMdContent);

        // Act
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();
        byte[] separatedSection = [.. Utf8("\n"), .. Utf8(ManagedSection.Text + "\n")];
        (await repository.ReadBytesAsync(AgentsMdPath)).Should().Equal([.. agentsMdContent, .. separatedSection]);
        (await repository.ReadBytesAsync(ClaudeMdPath)).Should().Equal([.. claudeMdContent, .. separatedSection]);

        envelope.Data!.Entries.TakeLast(2).Should().Equal(
            new InitEntry(AgentsMdPath, EntryResult.Updated),
            new InitEntry(ClaudeMdPath, EntryResult.Updated));
        envelope.Warnings.Should().BeEmpty();
    }

    [Theory]
    [Trait("Requirement", "AC-11")]
    [InlineData("# Claude\n\n  @AGENTS.md  \n")]
    [InlineData(ClaudeMdImport)] // the CLAUDE.md that a first init creates (AC-9)
    public async Task Init_ClaudeMdImportsAgents_LeavesClaudeMdUnchanged(string existingContent)
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        await repository.WriteAsync(ClaudeMdPath, existingContent);
        var contentBefore = await repository.ReadBytesAsync(ClaudeMdPath);
        File.SetLastWriteTimeUtc(repository.PathOf(ClaudeMdPath), FixedPastWriteTimeUtc);

        // Act
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();
        (await repository.ReadBytesAsync(ClaudeMdPath)).Should().Equal(contentBefore);
        File.GetLastWriteTimeUtc(repository.PathOf(ClaudeMdPath)).Should().Be(FixedPastWriteTimeUtc);

        var entries = envelope.Data!.Entries;
        entries.Select(entry => entry.Path).TakeLast(2).Should().Equal(AgentsMdPath, ClaudeMdPath);
        entries[^1].Result.Should().Be(EntryResult.Skipped);
        envelope.Warnings.Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task Init_BothAgentFilesMalformed_WarnsForAgentsMdThenClaudeMd()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var malformedContent = Utf8("# Project\n\n" + ManagedSection.BeginMarker + "\n");
        await repository.WriteAsync(AgentsMdPath, malformedContent);
        await repository.WriteAsync(ClaudeMdPath, malformedContent);

        // Act
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();
        (await repository.ReadBytesAsync(AgentsMdPath)).Should().Equal(malformedContent);
        (await repository.ReadBytesAsync(ClaudeMdPath)).Should().Equal(malformedContent);

        envelope.Data!.Entries.TakeLast(2).Should().Equal(
            new InitEntry(AgentsMdPath, EntryResult.Skipped),
            new InitEntry(ClaudeMdPath, EntryResult.Skipped));

        var warnings = envelope.Warnings;
        warnings.Select(warning => warning.Code)
            .Should().Equal(ShadeKitCodes.ManagedSectionMalformed, ShadeKitCodes.ManagedSectionMalformed);
        warnings[0].Message.Should().StartWith(AgentsMdPath);
        warnings[1].Message.Should().StartWith(ClaudeMdPath);
    }

    [Fact]
    [Trait("Requirement", "FR-22")]
    [Trait("Requirement", "FR-23")]
    [Trait("Requirement", "FR-24")]
    public async Task Init_AgentsMdInvalidUtf8_PrintsOneIoErrorEnvelopeAndLeavesFileUntouched()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        byte[] agentsMdContent = [.. Utf8("# Agents "), 0xFF, .. Utf8("\n")];
        await repository.WriteAsync(AgentsMdPath, agentsMdContent);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure, result.StandardOutput + result.StandardError);
        result.StandardOutput.Should().StartWith("{").And.EndWith("}\n");
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.GetProperty("ok").GetBoolean().Should().BeFalse();
        envelope.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
        var error = envelope.GetProperty("error");
        error.GetProperty("code").GetString().Should().Be(ShadeKitCodes.IoError);
        error.GetProperty("message").GetString().Should().Be(
            $"{AgentsMdPath} is not valid UTF-8, so its managed section cannot be updated. ({AgentsMdPath})");
        (await repository.ReadBytesAsync(AgentsMdPath)).Should().Equal(agentsMdContent);
        File.Exists(repository.PathOf(ClaudeMdPath)).Should().BeFalse();
    }

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);
}
