using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Skills;

// Runs the built CLI as a child process and checks the CLI contract of install, update, and uninstall: exit codes and
// standard output. HOME points to a temporary directory, so these tests are skipped on Windows (ShadeKitProcess).
public class SkillCommandTests
{
    private const string JsonOption = "--json";

    private const string AllAgents = "claude,copilot,codex,antigravity";

    private static readonly string[] ClaudeAgents = ["claude"];

    private static readonly string[] SharedAgents = ["codex", "copilot"];

    private static readonly string[] AntigravityAgents = ["antigravity"];

    private static readonly string[] SkillsFolders = [".agents/skills", ".claude/skills", ".gemini/config/skills"];

    private static readonly string[] SkillNames = InProcessSkills.Shipped.Select(skill => skill.Name).ToArray();

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    public async Task Install_Json_WritesOneEnvelope()
    {
        // Arrange
        using var userFolder = TempDirectory.Create();
        using var workingDirectory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunInUserFolderAsync(userFolder, workingDirectory.Path, "install",
            "--agent", AllAgents, JsonOption);

        // Assert
        AssertSuccessEnvelope(result,
            (PathOf(userFolder, ".agents/skills"), SharedAgents, "created"),
            (PathOf(userFolder, ".claude/skills"), ClaudeAgents, "created"),
            (PathOf(userFolder, ".gemini/config/skills"), AntigravityAgents, "created"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    public async Task UpdateAndUninstall_Json_WriteOneEnvelopeEach()
    {
        // Arrange
        using var userFolder = TempDirectory.Create();
        using var workingDirectory = TempDirectory.Create();
        InProcessSkills.Install(userFolder, "copilot,codex").Ok.Should().BeTrue();
        var skillsFolder = PathOf(userFolder, ".agents/skills");

        // Act
        var update = await ShadeKitProcess.RunInUserFolderAsync(userFolder, workingDirectory.Path, "update",
            JsonOption);
        var uninstallOne = await ShadeKitProcess.RunInUserFolderAsync(userFolder, workingDirectory.Path, "uninstall",
            "--agent", "copilot", JsonOption);
        var uninstallLast = await ShadeKitProcess.RunInUserFolderAsync(userFolder, workingDirectory.Path, "uninstall",
            "--agent", "codex", JsonOption);

        // Assert
        AssertSuccessEnvelope(update, (skillsFolder, SharedAgents, "unchanged"));
        AssertSuccessEnvelope(uninstallOne, (skillsFolder, ["codex"], "unchanged"));
        AssertSuccessEnvelope(uninstallLast, (skillsFolder, [], "removed"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    public async Task Install_OutsideGitRepository_Succeeds()
    {
        // Arrange — TempDirectory sets GIT_CEILING_DIRECTORIES, so the new directory is not inside any repository
        using var userFolder = TempDirectory.Create();
        using var workingDirectory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunInUserFolderAsync(userFolder, workingDirectory.Path, "install",
            "--agent", "claude");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        var expectedLines = SkillNames.Select(name => $"  created    {name}")
            .Prepend($"Skills folder: {PathOf(userFolder, ".claude/skills")} (claude)");
        Lines(result).Should().Equal(expectedLines);
        Directory.EnumerateFileSystemEntries(workingDirectory.Path).Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    public async Task Install_InsideGitRepository_LeavesRepositoryUnchanged()
    {
        // Arrange
        using var userFolder = TempDirectory.Create();
        using var repository = await TempGitRepository.CreateAsync();
        var before = DirectoryContent.Read(repository.Root);

        // Act
        var result = await ShadeKitProcess.RunInUserFolderAsync(userFolder, repository.Root, "install", "--agent",
            "claude", JsonOption);

        // Assert
        AssertSuccessEnvelope(result, (PathOf(userFolder, ".claude/skills"), ClaudeAgents, "created"));
        DirectoryContent.Read(repository.Root).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-28")]
    [Trait("Requirement", "cli-skill-install:FR-7")]
    public async Task Install_ChildProcessWithHome_WritesBelowHome()
    {
        // Arrange
        using var userFolder = TempDirectory.Create();
        using var workingDirectory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunInUserFolderAsync(userFolder, workingDirectory.Path, "install",
            "--agent", AllAgents);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        var content = DirectoryContent.Read(userFolder.Path);
        content.Keys.Should().Contain(".shade-kit/skills-manifest.json");
        content.Remove(".shade-kit/skills-manifest.json");
        content.Should().BeEquivalentTo(SkillsFolders.SelectMany(InProcessSkills.ShippedFilesIn).ToDictionary());
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    [InlineData("install", "--agent", "claude,antigravity")]
    [InlineData("update")]
    [InlineData("uninstall", "--agent", "claude,antigravity")]
    public async Task Run_ChangedAndReplacedSkills_FailsWithEveryConflictAndLeavesFiles(params string[] args)
    {
        // Arrange — a skill changed by hand, and one whose folder is now a file
        using var userFolder = TempDirectory.Create();
        using var workingDirectory = TempDirectory.Create();
        InProcessSkills.Install(userFolder, "claude,antigravity").Ok.Should().BeTrue();
        var changedSkill = PathOf(userFolder, $".claude/skills/{SkillNames[0]}");
        await File.AppendAllTextAsync(Path.Combine(changedSkill, "SKILL.md"), "by hand\n",
            TestContext.Current.CancellationToken);
        var replacedSkill = PathOf(userFolder, $".gemini/config/skills/{SkillNames[1]}");
        Directory.Delete(replacedSkill, recursive: true);
        await File.WriteAllTextAsync(replacedSkill, "mine\n", TestContext.Current.CancellationToken);
        var before = DirectoryContent.Read(userFolder.Path);

        // Act
        var json = await ShadeKitProcess.RunInUserFolderAsync(userFolder, workingDirectory.Path,
            [.. args, JsonOption]);
        var text = await ShadeKitProcess.RunInUserFolderAsync(userFolder, workingDirectory.Path, args);

        // Assert
        json.ExitCode.Should().Be(ShadeKitExitCodes.Failure, json.StandardOutput + json.StandardError);
        json.StandardError.Should().BeEmpty();
        using (var document = json.ParseEnvelope())
        {
            var envelope = document.RootElement;
            envelope.GetProperty("ok").GetBoolean().Should().BeFalse();
            envelope.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
            envelope.GetProperty("error").GetProperty("code").GetString().Should().Be(ShadeKitCodes.SkillConflict);
            var warnings = envelope.GetProperty("warnings").EnumerateArray().ToList();
            warnings.Select(warning => warning.GetProperty("code").GetString())
                .Should().Equal(ShadeKitCodes.SkillModified, ShadeKitCodes.SkillNotManaged);
            warnings[0].GetProperty("message").GetString().Should().Contain($"'{changedSkill}'");
            warnings[1].GetProperty("message").GetString().Should().Contain($"'{replacedSkill}'");
        }

        text.ExitCode.Should().Be(ShadeKitExitCodes.Failure, text.StandardOutput + text.StandardError);
        text.StandardError.Should().BeEmpty();
        Lines(text).Should().SatisfyRespectively(
            line => line.Should().StartWith("Warning skill-modified: ").And.Contain(changedSkill),
            line => line.Should().StartWith("Warning skill-not-managed: ").And.Contain(replacedSkill),
            line => line.Should().StartWith("Error skill-conflict: ").And.Contain("--force"));
        DirectoryContent.Read(userFolder.Path).Should().BeEquivalentTo(before);
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    [InlineData("--force", "--agent", "claude")]
    [InlineData("--agent", "claude", "--force")]
    public async Task Install_ForceAtAnyPosition_ReplacesChangedSkill(params string[] args)
    {
        // Arrange
        using var userFolder = TempDirectory.Create();
        using var workingDirectory = TempDirectory.Create();
        InProcessSkills.Install(userFolder, "claude").Ok.Should().BeTrue();
        var before = DirectoryContent.Read(userFolder.Path);
        await File.WriteAllTextAsync(PathOf(userFolder, $".claude/skills/{SkillNames[0]}/SKILL.md"), "by hand\n",
            TestContext.Current.CancellationToken);

        // Act
        var result = await ShadeKitProcess.RunInUserFolderAsync(userFolder, workingDirectory.Path,
            ["install", .. args]);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        Lines(result).Should().Contain($"  updated    {SkillNames[0]}");
        DirectoryContent.Read(userFolder.Path).Should().BeEquivalentTo(before);
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-12")]
    [InlineData("update")]
    [InlineData("uninstall", "--agent", "claude")]
    public async Task Run_NothingInstalled_SucceedsWithOnlyWarning(params string[] args)
    {
        // Arrange
        using var userFolder = TempDirectory.Create();
        using var workingDirectory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunInUserFolderAsync(userFolder, workingDirectory.Path, args);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        Lines(result).Should().ContainSingle().Which.Should().StartWith("Warning nothing-installed: ");
        Directory.EnumerateFileSystemEntries(userFolder.Path).Should().BeEmpty();
    }

    // Checks a success envelope without warnings in which all shipped skills have the same result per skills folder.
    private static void AssertSuccessEnvelope(ProcessResult result,
        params (string Directory, string[] Agents, string Result)[] expected)
    {
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        using var document = result.ParseEnvelope();
        var envelope = document.RootElement;
        envelope.GetProperty("ok").GetBoolean().Should().BeTrue();
        envelope.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
        envelope.GetProperty("warnings").GetArrayLength().Should().Be(0);
        var data = envelope.GetProperty("data");
        data.GetProperty("version").GetString().Should().Be(ShadeKitApp.CliVersion);

        var directories = data.GetProperty("directories").EnumerateArray().ToList();
        directories.Select(directory => directory.GetProperty("directory").GetString())
            .Should().Equal(expected.Select(directory => directory.Directory));

        foreach (var (directory, (_, agents, skillResult)) in directories.Zip(expected))
        {
            directory.GetProperty("agents").EnumerateArray().Select(agent => agent.GetString()).Should().Equal(agents);
            directory.GetProperty("skills").EnumerateArray()
                .Select(skill => (skill.GetProperty("name").GetString(), skill.GetProperty("result").GetString()))
                .Should().Equal(SkillNames.Select(name => ((string?)name, (string?)skillResult)));
        }
    }

    private static List<string> Lines(ProcessResult result)
    {
        return result.StandardOutput.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0).ToList();
    }

    private static string PathOf(TempDirectory userFolder, string relativePath)
    {
        return Path.GetFullPath(Path.Combine(userFolder.Path, relativePath));
    }
}
