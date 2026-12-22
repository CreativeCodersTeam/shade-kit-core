using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Skills;

// These tests check what install, update, and uninstall do to real files, so they run in-process, on every system.
public class SkillRunTests
{
    private const string AllAgents = "claude,copilot,codex,antigravity";

    private const string AgentsFolder = ".agents/skills";

    private const string ClaudeFolder = ".claude/skills";

    private const string ManifestFile = ".shade-kit/skills-manifest.json";

    private static readonly string[] AllSkillsFolders = [AgentsFolder, ClaudeFolder, ".gemini/config/skills"];

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-9")]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    [Trait("Requirement", "cli-skill-install:FR-28")]
    public void InstallUpdateUninstall_TemporaryUserFolder_LeavesOnlyManifest()
    {
        // Arrange
        using var userFolder = TempDirectory.Create();

        // Act
        var install = InProcessSkills.Install(userFolder, AllAgents);
        var installedFiles = ReadSkillFiles(userFolder);
        var update = InProcessSkills.Update(userFolder);
        var updatedFiles = ReadSkillFiles(userFolder);
        var uninstall = InProcessSkills.Uninstall(userFolder, AllAgents);

        // Assert
        var expectedFiles = AllSkillsFolders.SelectMany(InProcessSkills.ShippedFilesIn).ToDictionary();
        ShouldReportEverySkill(install, SkillResult.Created, AllSkillsFolders.Length);
        installedFiles.Should().BeEquivalentTo(expectedFiles);
        ShouldReportEverySkill(update, SkillResult.Unchanged, AllSkillsFolders.Length);
        updatedFiles.Should().BeEquivalentTo(expectedFiles);
        ShouldReportEverySkill(uninstall, SkillResult.Removed, AllSkillsFolders.Length);
        DirectoryContent.Read(userFolder.Path).Keys.Should().Equal(ManifestFile);
        using var manifest = JsonDocument.Parse(File.ReadAllText(PathOf(userFolder, ManifestFile)));
        manifest.RootElement.GetProperty("agents").GetArrayLength().Should().Be(0);
        manifest.RootElement.GetProperty("skills").EnumerateObject().Should().BeEmpty();
        AllSkillsFolders.Should().OnlyContain(folder => IsEmptyDirectory(PathOf(userFolder, folder)));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-10")]
    public void Update_SkillsOfOlderCli_BringsEveryAgentToShippedSkills()
    {
        // Arrange — the older CLI had one skill with other content, one more skill, and lacked the last one
        using var userFolder = TempDirectory.Create();
        var shipped = InProcessSkills.Shipped;
        var oldContent = Encoding.UTF8.GetBytes("old\n");
        const string retiredSkill = "shade-kit-retired";
        List<ShippedSkill> olderSkills =
        [
            new ShippedSkill(shipped[0].Name, [new SkillFile("SKILL.md", oldContent)]),
            .. shipped.Skip(1).SkipLast(1),
            new ShippedSkill(retiredSkill, [new SkillFile("SKILL.md", oldContent)])
        ];
        InProcessSkills.Install(userFolder, "claude,codex", olderSkills).Ok.Should().BeTrue();

        // Act
        var envelope = InProcessSkills.Update(userFolder);

        // Assert
        envelope.Error.Should().BeNull();
        envelope.Data!.Directories.Select(directory => directory.Directory)
            .Should().Equal(PathOf(userFolder, AgentsFolder), PathOf(userFolder, ClaudeFolder));
        envelope.Data.Directories.Should().AllSatisfy(directory => directory.Skills
            .Where(skill => skill.Result != SkillResult.Unchanged).Should().BeEquivalentTo(
            [
                new SkillReport(shipped[0].Name, SkillResult.Updated),
                new SkillReport(shipped[^1].Name, SkillResult.Created),
                new SkillReport(retiredSkill, SkillResult.Removed)
            ]));
        ReadSkillFiles(userFolder).Should().BeEquivalentTo(InProcessSkills.ShippedFilesIn(AgentsFolder)
            .Concat(InProcessSkills.ShippedFilesIn(ClaudeFolder)).ToDictionary());
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void Uninstall_AgentsWithSharedFolder_DeletesFilesWithLastAgent()
    {
        // Arrange
        using var userFolder = TempDirectory.Create();
        InProcessSkills.Install(userFolder, "copilot,codex").Ok.Should().BeTrue();

        // Act
        var first = InProcessSkills.Uninstall(userFolder, "codex");
        var filesAfterFirst = ReadSkillFiles(userFolder);
        var last = InProcessSkills.Uninstall(userFolder, "copilot");

        // Assert
        ShouldReportEverySkill(first, SkillResult.Unchanged, 1, "copilot");
        filesAfterFirst.Should().BeEquivalentTo(InProcessSkills.ShippedFilesIn(AgentsFolder));
        ShouldReportEverySkill(last, SkillResult.Removed, 1);
        ReadSkillFiles(userFolder).Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Uninstall_ClaudeFolderLinkedToAgentsFolder_KeepsFilesForCodex()
    {
        // Arrange — ~/.claude/skills is a link to ~/.agents/skills
        using var userFolder = TempDirectory.Create();
        var agentsFolder = PathOf(userFolder, AgentsFolder);
        Directory.CreateDirectory(agentsFolder);
        Directory.CreateDirectory(PathOf(userFolder, ".claude"));
        CreateDirectoryLinkOrSkip(PathOf(userFolder, ClaudeFolder), agentsFolder);

        // Act
        var install = InProcessSkills.Install(userFolder, "claude,codex");
        var uninstall = InProcessSkills.Uninstall(userFolder, "claude");

        // Assert
        ShouldReportEverySkill(install, SkillResult.Created, 1, "claude", "codex");
        ShouldReportEverySkill(uninstall, SkillResult.Unchanged, 1, "codex");
        uninstall.Data!.Directories.Should().ContainSingle().Which.Directory.Should().Be(agentsFolder);
        DirectoryContent.Read(agentsFolder).Should().HaveCount(InProcessSkills.ShippedFilesIn(AgentsFolder).Count);
        new DirectoryInfo(PathOf(userFolder, ClaudeFolder)).LinkTarget.Should().Be(agentsFolder);
    }

    // Checks that every shipped skill has the same result in each of the expected number of skills folders.
    private static void ShouldReportEverySkill(Envelope<SkillInstallationData> envelope, SkillResult result,
        int directoryCount, params string[] agents)
    {
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data!.Directories.Should().HaveCount(directoryCount);
        envelope.Data.Directories.Should().AllSatisfy(directory => directory.Skills.Should()
            .Equal(InProcessSkills.Shipped.Select(skill => new SkillReport(skill.Name, result))));

        if (agents.Length > 0)
        {
            envelope.Data.Directories.Should().AllSatisfy(directory => directory.Agents.Should().Equal(agents));
        }
    }

    private static Dictionary<string, string> ReadSkillFiles(TempDirectory userFolder)
    {
        return DirectoryContent.Read(userFolder.Path).Where(file => file.Key != ManifestFile).ToDictionary();
    }

    private static void CreateDirectoryLinkOrSkip(string path, string target)
    {
        try
        {
            Directory.CreateSymbolicLink(path, target);
        }
        catch (IOException exception) when (OperatingSystem.IsWindows())
        {
            Assert.Skip(
                $"Windows creates symbolic links only with a privilege or in developer mode: {exception.Message}");
        }
    }

    private static bool IsEmptyDirectory(string path)
    {
        return Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any();
    }

    private static string PathOf(TempDirectory userFolder, string relativePath)
    {
        return Path.GetFullPath(Path.Combine(userFolder.Path, relativePath));
    }
}
