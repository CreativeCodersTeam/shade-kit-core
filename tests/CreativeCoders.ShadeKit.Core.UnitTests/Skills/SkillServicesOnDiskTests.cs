using System.IO.Abstractions;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

/// <summary>
/// Tests the skill services on the real file system in a temporary user folder, because the mock does not follow
/// links.
/// </summary>
public sealed class SkillServicesOnDiskTests : IDisposable
{
    private const string Skill = "shade-kit-new";

    private const string CliVersion = "1.1.0";

    private readonly string _temporaryFolder =
        Directory.CreateTempSubdirectory("shade-kit-skill-services-").FullName;

    private readonly FileSystem _fileSystem = new FileSystem();

    private readonly IUserFolder _userFolder = A.Fake<IUserFolder>();

    private readonly ISkillSource _skillSource = A.Fake<ISkillSource>();

    public SkillServicesOnDiskTests()
    {
        A.CallTo(() => _userFolder.GetPath()).Returns(_temporaryFolder);
        A.CallTo(() => _skillSource.GetSkills())
            .Returns([new ShippedSkill(Skill, [new SkillFile("SKILL.md", "new"u8.ToArray())])]);
    }

    public void Dispose()
    {
        Directory.Delete(_temporaryFolder, recursive: true);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Uninstall_InstalledThroughLinkedSkillsFolder_KeepsFilesUntilLastAgent()
    {
        // Arrange — ~/.claude/skills leads to ~/.agents/skills before the first run
        var agentsFolder = PathOf(".agents", "skills");
        Directory.CreateDirectory(agentsFolder);
        Directory.CreateDirectory(PathOf(".claude"));
        Directory.CreateSymbolicLink(PathOf(".claude", "skills"), agentsFolder);
        var resolvedFolder = new SkillFolderResolver(_fileSystem).Resolve(agentsFolder);
        var skillFile = Path.Combine(agentsFolder, Skill, "SKILL.md");
        var uninstallService = new SkillUninstallService(_userFolder, _fileSystem, _skillSource);

        // Act
        var installed = Install("claude,codex");
        var contentAfterInstall = File.ReadAllText(skillFile);
        var first = uninstallService.Uninstall(new SkillUninstallRequest("claude", Force: false, CliVersion));
        var existsAfterFirst = File.Exists(skillFile);
        var second = uninstallService.Uninstall(new SkillUninstallRequest("codex", Force: false, CliVersion));

        // Assert
        installed.ShouldReport(
            SkillServiceScenario.Report(resolvedFolder, ["claude", "codex"], (Skill, SkillResult.Created)));
        contentAfterInstall.Should().Be("new");
        first.ShouldReport(SkillServiceScenario.Report(resolvedFolder, ["codex"], (Skill, SkillResult.Unchanged)));
        existsAfterFirst.Should().BeTrue();
        second.ShouldReport(SkillServiceScenario.Report(resolvedFolder, [], (Skill, SkillResult.Removed)));
        Directory.EnumerateFileSystemEntries(agentsFolder).Should().BeEmpty();
        Directory.EnumerateFileSystemEntries(PathOf(".shade-kit")).Should()
            .Equal(PathOf(".shade-kit", "skills-manifest.json"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Uninstall_LinkTargetInOtherSpelling_KeepsFilesOfOtherAgent()
    {
        // Arrange — ~/.claude/skills leads to ~/.Agents/skills, and the folder is ~/.agents/skills
        var agentsFolder = PathOf(".agents", "skills");
        Directory.CreateDirectory(agentsFolder);
        CaseInsensitiveVolume.SkipIfCaseSensitive(PathOf(".agents"));
        Directory.CreateDirectory(PathOf(".claude"));
        Directory.CreateSymbolicLink(PathOf(".claude", "skills"), PathOf(".Agents", "skills"));
        var resolvedFolder = new SkillFolderResolver(_fileSystem).Resolve(agentsFolder);

        // Act
        var installed = Install("claude,codex");
        var uninstalled = new SkillUninstallService(_userFolder, _fileSystem, _skillSource)
            .Uninstall(new SkillUninstallRequest("claude", Force: false, CliVersion));

        // Assert
        installed.ShouldReport(
            SkillServiceScenario.Report(resolvedFolder, ["claude", "codex"], (Skill, SkillResult.Created)));
        uninstalled.ShouldReport(
            SkillServiceScenario.Report(resolvedFolder, ["codex"], (Skill, SkillResult.Unchanged)));
        File.ReadAllText(Path.Combine(agentsFolder, Skill, "SKILL.md")).Should().Be("new");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Update_UserFolderInOtherSpelling_KeepsSkills()
    {
        // Arrange
        CaseInsensitiveVolume.SkipIfCaseSensitive(_temporaryFolder);
        var claudeFolder = PathOf(".claude", "skills");
        Install("claude").Ok.Should().BeTrue();
        var resolvedFolder = new SkillFolderResolver(_fileSystem).Resolve(claudeFolder);
        A.CallTo(() => _userFolder.GetPath()).Returns(CaseInsensitiveVolume.ToOtherSpelling(_temporaryFolder));

        // Act
        var updated = new SkillUpdateService(_userFolder, _fileSystem, _skillSource)
            .Update(new SkillUpdateRequest(Force: false, CliVersion));

        // Assert
        updated.ShouldReport(SkillServiceScenario.Report(resolvedFolder, ["claude"], (Skill, SkillResult.Unchanged)));
        File.ReadAllText(Path.Combine(claudeFolder, Skill, "SKILL.md")).Should().Be("new");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Install_LinkLoopInSkillsFolder_ReturnsIoErrorAndWritesNothing()
    {
        // Arrange
        Directory.CreateSymbolicLink(PathOf(".claude"), PathOf(".loop"));
        Directory.CreateSymbolicLink(PathOf(".loop"), PathOf(".claude"));

        // Act
        var envelope = Install("claude,codex");

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.IoError, PathOf(".claude", "skills"));
        Directory.EnumerateFileSystemEntries(_temporaryFolder).Should()
            .BeEquivalentTo(PathOf(".claude"), PathOf(".loop"));
    }

    private Envelope<SkillInstallationData> Install(string agents)
    {
        return new SkillInstallService(_userFolder, _fileSystem, _skillSource)
            .Install(new SkillInstallRequest(agents, Force: false, CliVersion));
    }

    private string PathOf(params string[] parts)
    {
        return Path.Combine([_temporaryFolder, .. parts]);
    }
}
