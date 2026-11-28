using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.AgentFiles;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

public class InitAgentsMdTests
{
    private const string AgentsMdPath = "AGENTS.md";

    private const string ConfigPath = ".shadekit/config.json";

    private const string Created = "created";

    private const string Skipped = "skipped";

    private const string Updated = "updated";

    private const string Unchanged = "unchanged";

    private static readonly DateTime FixedPastWriteTimeUtc = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private static readonly string CrLfSection = ManagedSection.Text.Replace("\n", "\r\n", StringComparison.Ordinal);

    [Fact]
    [Trait("Requirement", "AC-12")]
    public async Task Init_CrLfAgentsMdWithOutdatedSection_ReplacesInCrLfThenReportsUnchanged()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        const string prefix = "# Project\r\n\r\nIntro text.\r\n\r\n";
        const string suffix = "\r\n\r\n## Own section\r\n\r\nKeep me.\r\n";
        var outdatedSection = ManagedSection.BeginMarker + "\r\n## Old section\r\n\r\nOutdated text.\r\n" +
                              ManagedSection.EndMarker;
        await WriteAgentsMdAsync(repository, prefix + outdatedSection + suffix);

        // Act
        var firstRun = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        firstRun.ExitCode.Should().Be(ShadeKitExitCodes.Success, firstRun.StandardOutput + firstRun.StandardError);
        var expectedBytes = Utf8(prefix + CrLfSection + suffix);
        (await ReadAgentsMdAsync(repository)).Should().Equal(expectedBytes);
        ReadEntryResults(firstRun).Should().Contain(AgentsMdPath, Updated);

        // Act
        File.SetLastWriteTimeUtc(AgentsMdFullPath(repository), FixedPastWriteTimeUtc);
        var secondRun = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        secondRun.ExitCode.Should().Be(ShadeKitExitCodes.Success, secondRun.StandardOutput + secondRun.StandardError);
        ReadEntryResults(secondRun).Should().Contain(AgentsMdPath, Unchanged);
        (await ReadAgentsMdAsync(repository)).Should().Equal(expectedBytes);
        File.GetLastWriteTimeUtc(AgentsMdFullPath(repository)).Should().Be(FixedPastWriteTimeUtc);
    }

    [Theory]
    [Trait("Requirement", "AC-13")]
    [InlineData("# Project\n\n<!-- shade-kit:begin -->\n## Section without end\n")]
    [InlineData(
        "# Project\n\n<!-- shade-kit:begin -->\nfirst\n<!-- shade-kit:end -->\n\n<!-- shade-kit:begin -->\nsecond\n<!-- shade-kit:end -->\n")]
    public async Task Init_MalformedMarkers_LeavesFileUntouchedAndWarns(string content)
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        await WriteAgentsMdAsync(repository, content);
        File.SetLastWriteTimeUtc(AgentsMdFullPath(repository), FixedPastWriteTimeUtc);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        (await ReadAgentsMdAsync(repository)).Should().Equal(Utf8(content));
        File.GetLastWriteTimeUtc(AgentsMdFullPath(repository)).Should().Be(FixedPastWriteTimeUtc);

        var warnings = ReadWarnings(result);
        warnings.Should().ContainSingle(warning => warning.Code == ShadeKitCodes.ManagedSectionMalformed)
            .Which.Message.Should().Contain(AgentsMdPath);

        var entryResults = ReadEntryResults(result);
        entryResults.Should().Contain(AgentsMdPath, Skipped);
        entryResults.Should().Contain(ConfigPath, Created);
        File.Exists(Path.Combine(repository.Root, ".shadekit", "config.json")).Should().BeTrue();
    }

    [Fact]
    [Trait("Requirement", "AC-20")]
    public async Task Init_CrLfAgentsMdWithoutFinalBreak_AppendsEverythingInCrLf()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        const string content = "# Project\r\n\r\nLast line without break.";
        await WriteAgentsMdAsync(repository, content);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        var bytes = await ReadAgentsMdAsync(repository);
        bytes.Should().Equal(Utf8(content + "\r\n" + "\r\n" + CrLfSection + "\r\n"));
        HasBareLineFeed(bytes).Should().BeFalse();
        ReadEntryResults(result).Should().Contain(AgentsMdPath, Updated);
    }

    [Theory]
    [Trait("Requirement", "AC-21")]
    [InlineData("# Project\r\n\r\nWindows line.\r\nUnix line.\n", "")]
    [InlineData("# Project", "\n")]
    public async Task Init_MixedOrNoLineBreaks_AppendsInLf(string content, string addedFinalBreak)
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        await WriteAgentsMdAsync(repository, content);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        var bytes = await ReadAgentsMdAsync(repository);
        bytes.Should().StartWith(Utf8(content));
        bytes.Should().Equal(Utf8(content + addedFinalBreak + "\n" + ManagedSection.Text + "\n"));
        ReadEntryResults(result).Should().Contain(AgentsMdPath, Updated);
    }

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    private static bool HasBareLineFeed(byte[] bytes)
    {
        return bytes.Where((value, index) => value == (byte)'\n' && (index == 0 || bytes[index - 1] != (byte)'\r'))
            .Any();
    }

    private static string AgentsMdFullPath(TempGitRepository repository)
    {
        return Path.Combine(repository.Root, AgentsMdPath);
    }

    private static Task WriteAgentsMdAsync(TempGitRepository repository, string content)
    {
        return File.WriteAllBytesAsync(AgentsMdFullPath(repository), Utf8(content),
            TestContext.Current.CancellationToken);
    }

    private static Task<byte[]> ReadAgentsMdAsync(TempGitRepository repository)
    {
        return File.ReadAllBytesAsync(AgentsMdFullPath(repository), TestContext.Current.CancellationToken);
    }

    private static Dictionary<string, string> ReadEntryResults(ProcessResult result)
    {
        using var document = JsonDocument.Parse(result.StandardOutput);

        return document.RootElement.GetProperty("data").GetProperty("entries").EnumerateArray()
            .ToDictionary(
                entry => entry.GetProperty("path").GetString() ?? string.Empty,
                entry => entry.GetProperty("result").GetString() ?? string.Empty,
                StringComparer.Ordinal);
    }

    private static ShadeKitWarning[] ReadWarnings(ProcessResult result)
    {
        using var document = JsonDocument.Parse(result.StandardOutput);

        return document.RootElement.GetProperty("warnings").EnumerateArray()
            .Select(warning => new ShadeKitWarning(
                warning.GetProperty("code").GetString() ?? string.Empty,
                warning.GetProperty("message").GetString() ?? string.Empty))
            .ToArray();
    }
}
