using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Skills;

// Runs the built CLI as a child process on every system. Every call must end in a usage error before the user folder is
// read, because on Windows the process would use the real one. The calls that test another argument therefore name an
// unknown agent as well; the expected message shows which of the two errors was reported. update has no --agent, so its
// calls are skipped on Windows.
public class SkillUsageTests
{
    private const string JsonOption = "--json";

    private const string UnknownAgent = "cursor";

    // Arguments after the command and a part of the expected message.
    public static TheoryData<string[], string> AgentErrors => new TheoryData<string[], string>
    {
        { [], "Required argument missing: --agent" },
        { ["--agent"], "--agent is required" },
        { ["--agent", "--force"], "--agent is required" },
        { ["--agent", UnknownAgent], "names the unknown agent 'cursor'" },
        { ["--agent", "claude,cursor"], "names the unknown agent 'cursor'" },
        { ["--agent", "claude,"], "names the unknown agent ''" }
    };

    public static TheoryData<string[], string> ArgumentErrors => new TheoryData<string[], string>
    {
        { ["--agent", UnknownAgent, "--bogus"], "Unknown arguments: --bogus" },
        { ["--agent", UnknownAgent, "stray"], "Unknown arguments: stray" },
        { ["--agent", UnknownAgent, "--force", "stray"], "Unknown arguments: stray" }
    };

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    [MemberData(nameof(AgentErrors))]
    public Task Install_MissingOrUnknownAgent_ExitsWithUsageError(string[] args, string expectedMessage)
    {
        return AssertUsageErrorAsync(["install", .. args], expectedMessage);
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    [MemberData(nameof(AgentErrors))]
    public Task Uninstall_MissingOrUnknownAgent_ExitsWithUsageError(string[] args, string expectedMessage)
    {
        return AssertUsageErrorAsync(["uninstall", .. args], expectedMessage);
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    [MemberData(nameof(ArgumentErrors))]
    public Task Install_UnknownArgument_ExitsWithUsageError(string[] args, string expectedMessage)
    {
        return AssertUsageErrorAsync(["install", .. args], expectedMessage);
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    [MemberData(nameof(ArgumentErrors))]
    public Task Uninstall_UnknownArgument_ExitsWithUsageError(string[] args, string expectedMessage)
    {
        return AssertUsageErrorAsync(["uninstall", .. args], expectedMessage);
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    [InlineData("Unknown arguments: --agent claude", "--agent", "claude")]
    [InlineData("Unknown arguments: --bogus", "--bogus")]
    [InlineData("Unknown arguments: stray", "--force", "stray")]
    public Task Update_UnknownArgument_ExitsWithUsageError(string expectedMessage, params string[] args)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(),
            "update has no --agent, so only the check under test keeps it out of the real user folder on Windows.");

        return AssertUsageErrorAsync(["update", .. args], expectedMessage);
    }

    // Runs the command with and without --json. With --json last, `--agent --json` is among the calls.
    private static async Task AssertUsageErrorAsync(string[] args, string expectedMessage)
    {
        // Arrange
        using var userFolder = TempDirectory.Create();
        using var workingDirectory = TempDirectory.Create();

        // Act
        var json = await ShadeKitProcess.RunUserFolderUsageErrorAsync(userFolder, workingDirectory.Path,
            [.. args, JsonOption]);
        var text = await ShadeKitProcess.RunUserFolderUsageErrorAsync(userFolder, workingDirectory.Path, args);

        // Assert
        json.ExitCode.Should().Be(ShadeKitExitCodes.Usage, json.StandardOutput + json.StandardError);
        json.StandardError.Should().BeEmpty();
        using (var envelope = json.ParseEnvelope())
        {
            envelope.RootElement.GetProperty("ok").GetBoolean().Should().BeFalse();
        }

        json.Error().Code.Should().Be(ShadeKitCodes.UsageError);
        json.Error().Message.Should().Contain(expectedMessage);

        text.ExitCode.Should().Be(ShadeKitExitCodes.Usage, text.StandardOutput + text.StandardError);
        (text.StandardOutput + text.StandardError).Should().Contain(expectedMessage).And.NotContain("\"ok\"");

        Directory.EnumerateFileSystemEntries(userFolder.Path).Should().BeEmpty();
        Directory.EnumerateFileSystemEntries(workingDirectory.Path).Should().BeEmpty();
    }
}
