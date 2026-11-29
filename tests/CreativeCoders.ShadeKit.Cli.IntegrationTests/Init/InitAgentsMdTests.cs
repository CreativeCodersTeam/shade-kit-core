using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.AgentFiles;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

// These tests check file content, so they run init in-process; the command-line contract is covered by process tests.
public class InitAgentsMdTests
{
    private const string AgentsMdPath = "AGENTS.md";

    private const string ConfigPath = ".shadekit/config.json";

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
        await repository.WriteAsync(AgentsMdPath, prefix + outdatedSection + suffix);

        // Act
        var firstRun = await InProcessInit.RunAsync(repository.Root);

        // Assert
        firstRun.Ok.Should().BeTrue();
        var expectedBytes = Utf8(prefix + CrLfSection + suffix);
        (await repository.ReadBytesAsync(AgentsMdPath)).Should().Equal(expectedBytes);
        firstRun.Data!.Entries.Should().Contain(new InitEntry(AgentsMdPath, EntryResult.Updated));

        // Act
        File.SetLastWriteTimeUtc(repository.PathOf(AgentsMdPath), FixedPastWriteTimeUtc);
        var secondRun = await InProcessInit.RunAsync(repository.Root);

        // Assert
        secondRun.Ok.Should().BeTrue();
        secondRun.Data!.Entries.Should().Contain(new InitEntry(AgentsMdPath, EntryResult.Unchanged));
        (await repository.ReadBytesAsync(AgentsMdPath)).Should().Equal(expectedBytes);
        File.GetLastWriteTimeUtc(repository.PathOf(AgentsMdPath)).Should().Be(FixedPastWriteTimeUtc);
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
        await repository.WriteAsync(AgentsMdPath, content);
        File.SetLastWriteTimeUtc(repository.PathOf(AgentsMdPath), FixedPastWriteTimeUtc);

        // Act
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();
        (await repository.ReadBytesAsync(AgentsMdPath)).Should().Equal(Utf8(content));
        File.GetLastWriteTimeUtc(repository.PathOf(AgentsMdPath)).Should().Be(FixedPastWriteTimeUtc);

        envelope.Warnings.Should().ContainSingle(warning => warning.Code == ShadeKitCodes.ManagedSectionMalformed)
            .Which.Message.Should().Contain(AgentsMdPath);

        envelope.Data!.Entries.Should().Contain(new InitEntry(AgentsMdPath, EntryResult.Skipped));
        envelope.Data.Entries.Should().Contain(new InitEntry(ConfigPath, EntryResult.Created));
        File.Exists(repository.PathOf(ConfigPath)).Should().BeTrue();
    }

    [Fact]
    [Trait("Requirement", "AC-20")]
    public async Task Init_CrLfAgentsMdWithoutFinalBreak_AppendsEverythingInCrLf()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        const string content = "# Project\r\n\r\nLast line without break.";
        await repository.WriteAsync(AgentsMdPath, content);

        // Act
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();
        var bytes = await repository.ReadBytesAsync(AgentsMdPath);
        bytes.Should().Equal(Utf8(content + "\r\n" + "\r\n" + CrLfSection + "\r\n"));
        HasBareLineFeed(bytes).Should().BeFalse();
        envelope.Data!.Entries.Should().Contain(new InitEntry(AgentsMdPath, EntryResult.Updated));
    }

    [Theory]
    [Trait("Requirement", "AC-21")]
    [InlineData("# Project\r\n\r\nWindows line.\r\nUnix line.\n", "")]
    [InlineData("# Project", "\n")]
    public async Task Init_MixedOrNoLineBreaks_AppendsInLf(string content, string addedFinalBreak)
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        await repository.WriteAsync(AgentsMdPath, content);

        // Act
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();
        var bytes = await repository.ReadBytesAsync(AgentsMdPath);
        bytes.Should().StartWith(Utf8(content));
        bytes.Should().Equal(Utf8(content + addedFinalBreak + "\n" + ManagedSection.Text + "\n"));
        envelope.Data!.Entries.Should().Contain(new InitEntry(AgentsMdPath, EntryResult.Updated));
    }

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    private static bool HasBareLineFeed(byte[] bytes)
    {
        return bytes.Where((value, index) => value == (byte)'\n' && (index == 0 || bytes[index - 1] != (byte)'\r'))
            .Any();
    }
}
