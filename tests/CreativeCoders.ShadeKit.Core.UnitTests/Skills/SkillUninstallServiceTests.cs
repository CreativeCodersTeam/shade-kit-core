using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;
using static CreativeCoders.ShadeKit.Core.UnitTests.Skills.SkillServiceScenario;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class SkillUninstallServiceTests
{
    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void Uninstall_OneOfTwoAgents_KeepsSharedFiles()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(AgentsFolder, ["codex", "copilot"]);
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Uninstall("codex");

        // Assert
        envelope.ShouldReport(Report(AgentsFolder, ["copilot"], (Skill, SkillResult.Unchanged)));
        envelope.Warnings.Should().BeEmpty();
        scenario.Disk.Read(AgentsFolder).Should().Be("old");
        var manifest = scenario.LoadManifest();
        manifest.Agents.Should().Equal("copilot");
        PlanScenario.EntryOf(manifest, AgentsFolder).Agents.Should().Equal("copilot");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void Uninstall_LastAgent_LeavesEmptyManifest()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship(FirstSkill).Ship();
        scenario.Install("claude");

        // Act
        var envelope = scenario.Uninstall("claude");

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, [], (FirstSkill, SkillResult.Removed),
            (Skill, SkillResult.Removed)));
        scenario.FilesBelow(PlanScenario.UserFolder).Should().Equal(ManifestPath);
        scenario.FileSystem.Directory.EnumerateFileSystemEntries(ClaudeFolder).Should().BeEmpty();
        var manifest = scenario.LoadManifest();
        manifest.Agents.Should().BeEmpty();
        manifest.Skills.Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void Uninstall_RecordedFolderNotInTable_RemovesSkills()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(LegacyFolder, ["claude"]);
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Uninstall("claude");

        // Assert
        envelope.ShouldReport(Report(LegacyFolder, [], (Skill, SkillResult.Removed)));
        scenario.FileSystem.Directory.Exists(PlanScenario.FolderOf(LegacyFolder)).Should().BeFalse();
        scenario.LoadManifest().Skills.Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Uninstall_LinkedSkillsFolders_KeepsFilesOfOtherAgent()
    {
        // Arrange — each agent was installed in its own folder, and ~/.claude/skills is now a link to ~/.agents/skills
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(AgentsFolder, ["codex"]).Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"));
        scenario.SaveManifest();
        scenario.FileSystem.Directory.CreateDirectory(Path.GetDirectoryName(ClaudeFolder)!);
        scenario.FileSystem.Directory.CreateSymbolicLink(ClaudeFolder, AgentsFolder);

        // Act
        var first = scenario.Uninstall("claude");
        var contentAfterFirst = scenario.Disk.Read(AgentsFolder);
        var second = scenario.Uninstall("codex");

        // Assert
        first.ShouldReport(Report(AgentsFolder, ["codex"], (Skill, SkillResult.Unchanged)));
        contentAfterFirst.Should().Be("old");
        second.ShouldReport(Report(AgentsFolder, [], (Skill, SkillResult.Removed)));
        scenario.Disk.Read(AgentsFolder).Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-21")]
    public void Uninstall_ExtraFile_KeepsFileAndFolder()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"]).Write(ClaudeFolder, Skill, ("notes.md", "mine"));
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Uninstall("claude", force: true);

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, [], (Skill, SkillResult.Removed)));
        scenario.FilesBelow(ClaudeFolder).Should().Equal(PlanScenario.PathOf(ClaudeFolder, "notes.md"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Uninstall_ManifestNotSavedAndExtraFileLeft_NeedsForce()
    {
        // Arrange — the files are deleted, but the entry stays, and the extra file keeps the folder
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"]).Write(ClaudeFolder, Skill, ("notes.md", "mine"));
        scenario.SaveManifest();
        var fileSystem = FaultyFileSystem.FailOnWrite(scenario.FileSystem, failingWriteNumber: 1);

        // Act
        var failed = scenario.Uninstall("claude", fileSystem: fileSystem);
        var withoutForce = scenario.RunWithoutChange(() => scenario.Uninstall("claude"));
        var withForce = scenario.Uninstall("claude", force: true);

        // Assert
        failed.ShouldFailWith(ShadeKitCodes.IoError, "skills-manifest.json");
        withoutForce.ShouldHaveConflicts((ShadeKitCodes.SkillModified, PlanScenario.FolderOf(ClaudeFolder)));
        withForce.ShouldReport(Report(ClaudeFolder, [], (Skill, SkillResult.Removed)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("cursor")]
    [InlineData("claude,")]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    public void Uninstall_UnknownAgent_ReturnsUsageErrorAndWritesNothing(string? agents)
    {
        // Arrange — every later check would fail too, so this also shows that the arguments are checked first
        var scenario = new SkillServiceScenario { UserFolder = null }.Ship().BreakManifest();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Uninstall(agents, force: true));

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.UsageError, "--agent");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-12")]
    public void Uninstall_AgentNotInstalled_WarnsNothingInstalled(bool hasManifest)
    {
        // Arrange — the folder of the agent holds a skill that the CLI did not install
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Write(AgentsFolder, Skill, ("SKILL.md", "from somewhere else"));

        if (hasManifest)
        {
            scenario.Disk.Install(ClaudeFolder, ["claude"]);
            scenario.SaveManifest();
        }

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Uninstall("copilot,codex", force: true));

        // Assert
        envelope.ShouldReport();
        var warning = envelope.Warnings.Should().ContainSingle().Subject;
        warning.Code.Should().Be(ShadeKitCodes.NothingInstalled);
        warning.Message.Should().Contain("codex, copilot");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-12")]
    public void Uninstall_SomeAgentsNotInstalled_UninstallsOthersAndWarns()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"]);
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Uninstall("claude,codex,antigravity");

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, [], (Skill, SkillResult.Removed)));
        scenario.Disk.Read(ClaudeFolder).Should().BeNull();
        var warning = envelope.Warnings.Should().ContainSingle().Subject;
        warning.Code.Should().Be(ShadeKitCodes.NothingInstalled);
        warning.Message.Should().Contain("antigravity, codex").And.NotContain("claude");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void Uninstall_Conflict_WritesNothingAndWarnsPerConflict()
    {
        // Arrange — one of the named agents is not installed, but the warnings hold only the conflicts
        var scenario = new SkillServiceScenario().Ship(FirstSkill).Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"])
            .Install(ClaudeFolder, ["claude"], FirstSkill, ("SKILL.md", "old"))
            .ChangeByHand(ClaudeFolder)
            .Link(PlanScenario.FolderOf(ClaudeFolder, FirstSkill));
        scenario.SaveManifest();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Uninstall("claude,codex"));

        // Assert
        envelope.ShouldHaveConflicts(
            (ShadeKitCodes.SkillNotManaged, PlanScenario.FolderOf(ClaudeFolder, FirstSkill)),
            (ShadeKitCodes.SkillModified, PlanScenario.FolderOf(ClaudeFolder)));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void Uninstall_ConflictWithForce_Overwrites()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship(FirstSkill).Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"])
            .Install(ClaudeFolder, ["claude"], FirstSkill, ("SKILL.md", "old"))
            .ChangeByHand(ClaudeFolder)
            .Link(PlanScenario.FolderOf(ClaudeFolder, FirstSkill));
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Uninstall("claude", force: true);

        // Assert — the target of the link stays
        envelope.ShouldReport(Report(ClaudeFolder, [], (FirstSkill, SkillResult.Removed),
            (Skill, SkillResult.Removed)));
        scenario.FileSystem.Directory.EnumerateFileSystemEntries(ClaudeFolder).Should().BeEmpty();
        scenario.FileSystem.FileExists(Path.Combine(PlanScenario.OutsideFolder, "SKILL.md")).Should().BeTrue();
        scenario.LoadManifest().Skills.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Uninstall_InvalidManifest_FailsAndKeepsManifest(bool force)
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship().BreakManifest();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Uninstall("claude", force));

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.ManifestInvalid, ManifestPath);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-8")]
    public void Uninstall_UserFolderUnknown_ReturnsIoError()
    {
        // Arrange
        var scenario = new SkillServiceScenario { UserFolder = null }.Ship();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Uninstall("claude"));

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.IoError, "user folder cannot be determined");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Uninstall_DeleteFails_ReturnsIoErrorAndLaterRunCompletes()
    {
        // Arrange — the first skill can be deleted, the second one cannot
        var scenario = new SkillServiceScenario().Ship(FirstSkill).Ship();
        scenario.Install("claude");
        var undeletable = PlanScenario.PathOf(ClaudeFolder, "SKILL.md");

        // Act
        var failed = scenario.Uninstall("claude,codex", fileSystem: FailOnDeleteOf(scenario, undeletable));
        var manifestAfterFailure = scenario.LoadManifest();
        var completed = scenario.Uninstall("claude");

        // Assert — the agent leaves the manifest only with the last save
        failed.Ok.Should().BeFalse();
        failed.Error!.Code.Should().Be(ShadeKitCodes.IoError);
        failed.Error.Message.Should().Contain(undeletable);
        failed.Warnings.Should().ContainSingle().Which.Code.Should().Be(ShadeKitCodes.NothingInstalled);
        manifestAfterFailure.Agents.Should().Equal("claude");
        manifestAfterFailure.Skills.Keys.Should().Equal(Skill);
        completed.ShouldReport(Report(ClaudeFolder, [], (Skill, SkillResult.Removed)));
        scenario.LoadManifest().Agents.Should().BeEmpty();
    }

    [Fact]
    public void Uninstall_RequestIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new SkillUninstallService(new UserFolder(), new MockFileSystem(), new EmbeddedSkillSource());

        // Act
        var act = () => sut.Uninstall(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    private static IFileSystem FailOnDeleteOf(SkillServiceScenario scenario, string path)
    {
        var file = A.Fake<IFile>(options => options.Wrapping(scenario.FileSystem.File));
        A.CallTo(() => file.Delete(path)).Throws(new IOException(FaultyFileSystem.DeleteFailureMessage));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(scenario.FileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);

        return fileSystem;
    }
}
