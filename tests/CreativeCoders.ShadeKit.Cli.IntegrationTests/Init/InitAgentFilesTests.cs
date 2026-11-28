using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.AgentFiles;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

public class InitAgentFilesTests
{
    private const string AgentsMdPath = "AGENTS.md";

    private const string ClaudeMdPath = "CLAUDE.md";

    private const string ConfigPath = ".shadekit/config.json";

    private const string ClaudeMdImport = "@AGENTS.md\n";

    private const string Created = "created";

    private const string Skipped = "skipped";

    private const string Updated = "updated";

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
        ReadEntries(result).Should().Contain(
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
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);

        var agentsMd = await ReadFileAsync(repository, AgentsMdPath);
        agentsMd.Should().Equal(Utf8(ManagedSection.Text + "\n"));
        Encoding.UTF8.GetString(agentsMd).Should().NotContainEquivalentOf("commit");
        (await ReadFileAsync(repository, ClaudeMdPath)).Should().Equal(Utf8(ClaudeMdImport));

        ReadEntries(result).TakeLast(2).Should().Equal(
            KeyValuePair.Create(AgentsMdPath, Created),
            KeyValuePair.Create(ClaudeMdPath, Created));
        ReadWarningCodes(result).Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "AC-10")]
    public async Task Init_AgentFilesWithoutMarkers_AppendsSectionToBoth()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var agentsMdContent = Utf8("# Agents\n\nOwn agent rules: äöü.\n");
        var claudeMdContent = Utf8("# Claude\n\nOwn notes, see AGENTS.md.\n");
        await WriteFileAsync(repository, AgentsMdPath, agentsMdContent);
        await WriteFileAsync(repository, ClaudeMdPath, claudeMdContent);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        byte[] separatedSection = [.. Utf8("\n"), .. Utf8(ManagedSection.Text + "\n")];
        (await ReadFileAsync(repository, AgentsMdPath)).Should().Equal([.. agentsMdContent, .. separatedSection]);
        (await ReadFileAsync(repository, ClaudeMdPath)).Should().Equal([.. claudeMdContent, .. separatedSection]);

        ReadEntries(result).TakeLast(2).Should().Equal(
            KeyValuePair.Create(AgentsMdPath, Updated),
            KeyValuePair.Create(ClaudeMdPath, Updated));
        ReadWarningCodes(result).Should().BeEmpty();
    }

    [Theory]
    [Trait("Requirement", "AC-11")]
    [InlineData("# Claude\n\n  @AGENTS.md  \n")]
    [InlineData(null)]
    public async Task Init_ClaudeMdImportsAgents_LeavesClaudeMdUnchanged(string? existingContent)
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        if (existingContent is null)
        {
            // The CLAUDE.md that a first init creates (AC-9).
            var firstRun = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");
            firstRun.ExitCode.Should().Be(ShadeKitExitCodes.Success, firstRun.StandardOutput + firstRun.StandardError);
        }
        else
        {
            await WriteFileAsync(repository, ClaudeMdPath, Utf8(existingContent));
        }

        var contentBefore = await ReadFileAsync(repository, ClaudeMdPath);
        File.SetLastWriteTimeUtc(FullPath(repository, ClaudeMdPath), FixedPastWriteTimeUtc);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        (await ReadFileAsync(repository, ClaudeMdPath)).Should().Equal(contentBefore);
        File.GetLastWriteTimeUtc(FullPath(repository, ClaudeMdPath)).Should().Be(FixedPastWriteTimeUtc);

        var entries = ReadEntries(result);
        entries.Select(entry => entry.Key).TakeLast(2).Should().Equal(AgentsMdPath, ClaudeMdPath);
        entries[^1].Value.Should().Be(Skipped);
        ReadWarningCodes(result).Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task Init_BothAgentFilesMalformed_WarnsForAgentsMdThenClaudeMd()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var malformedContent = Utf8("# Project\n\n" + ManagedSection.BeginMarker + "\n");
        await WriteFileAsync(repository, AgentsMdPath, malformedContent);
        await WriteFileAsync(repository, ClaudeMdPath, malformedContent);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        (await ReadFileAsync(repository, AgentsMdPath)).Should().Equal(malformedContent);
        (await ReadFileAsync(repository, ClaudeMdPath)).Should().Equal(malformedContent);

        ReadEntries(result).TakeLast(2).Should().Equal(
            KeyValuePair.Create(AgentsMdPath, Skipped),
            KeyValuePair.Create(ClaudeMdPath, Skipped));

        using var document = JsonDocument.Parse(result.StandardOutput);
        var warnings = document.RootElement.GetProperty("warnings").EnumerateArray().ToArray();
        warnings.Select(warning => warning.GetProperty("code").GetString())
            .Should().Equal(ShadeKitCodes.ManagedSectionMalformed, ShadeKitCodes.ManagedSectionMalformed);
        warnings[0].GetProperty("message").GetString().Should().StartWith(AgentsMdPath);
        warnings[1].GetProperty("message").GetString().Should().StartWith(ClaudeMdPath);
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
        await WriteFileAsync(repository, AgentsMdPath, agentsMdContent);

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
        (await ReadFileAsync(repository, AgentsMdPath)).Should().Equal(agentsMdContent);
        File.Exists(FullPath(repository, ClaudeMdPath)).Should().BeFalse();
    }

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    private static string FullPath(TempGitRepository repository, string relativePath)
    {
        return Path.Combine(repository.Root, relativePath);
    }

    private static Task WriteFileAsync(TempGitRepository repository, string relativePath, byte[] content)
    {
        return File.WriteAllBytesAsync(FullPath(repository, relativePath), content,
            TestContext.Current.CancellationToken);
    }

    private static Task<byte[]> ReadFileAsync(TempGitRepository repository, string relativePath)
    {
        return File.ReadAllBytesAsync(FullPath(repository, relativePath), TestContext.Current.CancellationToken);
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

    private static string[] ReadWarningCodes(ProcessResult result)
    {
        using var document = JsonDocument.Parse(result.StandardOutput);

        return document.RootElement.GetProperty("warnings").EnumerateArray()
            .Select(warning => warning.GetProperty("code").GetString() ?? string.Empty)
            .ToArray();
    }
}
