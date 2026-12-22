using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using static CreativeCoders.ShadeKit.Core.UnitTests.Skills.SkillServiceScenario;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class SkillInstallServiceTests
{
    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-9")]
    public void Install_AllAgents_WritesThreeFolders()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship(FirstSkill, "checklist").Ship();

        // Act
        var envelope = scenario.Install("claude,copilot,codex,antigravity");

        // Assert
        (string, SkillResult)[] created = [(FirstSkill, SkillResult.Created), (Skill, SkillResult.Created)];
        envelope.ShouldReport(
            Report(AgentsFolder, ["codex", "copilot"], created),
            Report(ClaudeFolder, ["claude"], created),
            Report(GeminiFolder, ["antigravity"], created));
        envelope.Warnings.Should().BeEmpty();
        string[] folders = [AgentsFolder, ClaudeFolder, GeminiFolder];
        folders.Should().AllSatisfy(folder =>
        {
            scenario.Disk.Read(folder, skill: FirstSkill).Should().Be("checklist");
            scenario.Disk.Read(folder).Should().Be("new");
        });
        scenario.LoadManifest().Agents.Should().Equal("antigravity", "claude", "codex", "copilot");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-7")]
    public void Install_CopilotAndCodex_WritesOneSharedCopy()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();

        // Act
        var envelope = scenario.Install("copilot,codex");

        // Assert
        envelope.ShouldReport(Report(AgentsFolder, ["codex", "copilot"], (Skill, SkillResult.Created)));
        scenario.FilesBelow(PlanScenario.UserFolder).Should()
            .BeEquivalentTo(PlanScenario.PathOf(AgentsFolder, "SKILL.md"), ManifestPath);
        var entry = scenario.LoadManifest().Skills[Skill].Should().ContainSingle().Subject;
        entry.Directory.Should().Be(PlanScenario.FolderOf(AgentsFolder));
        entry.Agents.Should().Equal("codex", "copilot");
        entry.Version.Should().Be(CliVersion);
        entry.Hash.Should().Be(SkillHash.Compute([new SkillFile("SKILL.md", "new"u8.ToArray())]));
        entry.Files.Should().Equal("SKILL.md");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-16")]
    public void Install_Again_LeavesEverythingUnchanged()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Install("claude");

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Install("claude"));

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, ["claude"], (Skill, SkillResult.Unchanged)));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-9")]
    public void Install_OutdatedSkill_ReplacesOnlySkillsOfNamedAgent()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"]).Install(AgentsFolder, ["codex"]);
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Install("claude");

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, ["claude"], (Skill, SkillResult.Updated)));
        scenario.Disk.Read(ClaudeFolder).Should().Be("new");
        scenario.Disk.Read(AgentsFolder).Should().Be("old");
        PlanScenario.EntryOf(scenario.LoadManifest(), AgentsFolder).Version.Should()
            .Be(PlanScenario.InstalledVersion);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-17")]
    public void Install_OldFolderUsedByOtherAgent_KeepsOldCopy()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(LegacyFolder, ["claude", "codex"]);
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Install("claude");

        // Assert
        envelope.ShouldReport(
            Report(ClaudeFolder, ["claude"], (Skill, SkillResult.Created)),
            Report(LegacyFolder, ["codex"], (Skill, SkillResult.Unchanged)));
        scenario.Disk.Read(ClaudeFolder).Should().Be("new");
        scenario.Disk.Read(LegacyFolder).Should().Be("old");
        PlanScenario.EntryOf(scenario.LoadManifest(), LegacyFolder).Agents.Should().Equal("codex");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("cursor")]
    [InlineData("claude,")]
    [InlineData("claude,Codex")]
    [Trait("Requirement", "cli-skill-install:FR-5")]
    public void Install_UnknownAgent_ReturnsUsageErrorAndWritesNothing(string? agents)
    {
        // Arrange — every later check would fail too, so this also shows that the arguments are checked first
        var scenario = new SkillServiceScenario { UserFolder = null }.Ship().BreakManifest();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Install(agents, force: true));

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.UsageError, "--agent");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-8")]
    public void Install_UserFolderUnknown_ReturnsIoError(bool force)
    {
        // Arrange
        var scenario = new SkillServiceScenario { UserFolder = null }.Ship();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Install("claude", force));

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.IoError, "user folder cannot be determined");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Install_InvalidManifest_FailsAndKeepsManifest(bool force)
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship().BreakManifest();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Install("claude", force));

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.ManifestInvalid, ManifestPath);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Install_UnreadableManifest_ReturnsIoErrorAndKeepsManifest(bool force)
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"]);
        scenario.SaveManifest();
        var fileSystem = FaultyFileSystem.FailOnReadOf(scenario.FileSystem, ManifestPath);

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Install("claude", force, fileSystem));

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.IoError, ManifestPath);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void Install_Conflict_WritesNothingAndWarnsPerConflict()
    {
        // Arrange — one skill changed by hand, one never installed by the CLI, and one that could be written
        var scenario = new SkillServiceScenario().Ship(FirstSkill).Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"]).ChangeByHand(ClaudeFolder)
            .Write(AgentsFolder, FirstSkill, ("SKILL.md", "from somewhere else"));
        scenario.SaveManifest();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Install("claude,codex"));

        // Assert
        envelope.ShouldHaveConflicts(
            (ShadeKitCodes.SkillNotManaged, PlanScenario.FolderOf(AgentsFolder, FirstSkill)),
            (ShadeKitCodes.SkillModified, PlanScenario.FolderOf(ClaudeFolder)));
        envelope.Warnings[0].Message.Should().Contain("not installed by shade-kit");
        envelope.Warnings[1].Message.Should().Contain("changed");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void Install_ConflictWithForce_Overwrites()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship(FirstSkill).Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"]).ChangeByHand(ClaudeFolder)
            .Write(ClaudeFolder, FirstSkill, ("SKILL.md", "from somewhere else"), ("notes.md", "mine"));
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Install("claude", force: true);

        // Assert — no backup next to the files, and the extra file stays
        envelope.ShouldReport(Report(ClaudeFolder, ["claude"],
            (FirstSkill, SkillResult.Updated), (Skill, SkillResult.Updated)));
        envelope.Warnings.Should().BeEmpty();
        scenario.Disk.Read(ClaudeFolder).Should().Be("new");
        scenario.Disk.Read(ClaudeFolder, skill: FirstSkill).Should().Be("new");
        scenario.FilesBelow(ClaudeFolder).Should().BeEquivalentTo(
            PlanScenario.PathOf(ClaudeFolder, "SKILL.md"),
            PlanScenario.PathOf(ClaudeFolder, "SKILL.md", FirstSkill),
            PlanScenario.PathOf(ClaudeFolder, "notes.md", FirstSkill));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void Install_LinkedSkillFolderWithForce_ReplacesLinkAndKeepsTarget()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        var skillFolder = PlanScenario.FolderOf(ClaudeFolder);
        scenario.Disk.Link(skillFolder);

        // Act
        var envelope = scenario.Install("claude", force: true);

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, ["claude"], (Skill, SkillResult.Updated)));
        scenario.FileSystem.DirectoryInfo.New(skillFolder).LinkTarget.Should().BeNull();
        scenario.Disk.Read(ClaudeFolder).Should().Be("new");
        scenario.FileSystem.File.ReadAllText(Path.Combine(PlanScenario.OutsideFolder, "SKILL.md")).Should()
            .Be("outside");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void Install_NewVersionDropsFile_DeletesOldFile()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"), ("references/old.md", "old"));
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Install("claude");

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, ["claude"], (Skill, SkillResult.Updated)));
        scenario.FilesBelow(ClaudeFolder).Should().Equal(PlanScenario.PathOf(ClaudeFolder, "SKILL.md"));
        scenario.FileSystem.Directory.Exists(PlanScenario.PathOf(ClaudeFolder, "references")).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void Install_WriteFailsWhenVersionDropsFile_KeepsDroppedFile()
    {
        // Arrange — new files are written before old ones are deleted, so a failed write deletes nothing
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"), ("dropped.md", "old"));
        scenario.SaveManifest();
        var fileSystem = FaultyFileSystem.FailOnWrite(scenario.FileSystem, failingWriteNumber: 1);

        // Act
        var envelope = scenario.Install("claude", fileSystem: fileSystem);

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.IoError, PlanScenario.PathOf(ClaudeFolder, "SKILL.md"));
        scenario.Disk.Read(ClaudeFolder, "dropped.md").Should().Be("old");
        scenario.Disk.Read(ClaudeFolder).Should().Be("old");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Install_FailureAfterFirstSkill_ManifestHoldsFirstSkill()
    {
        // Arrange — the writes are: first skill, manifest, second skill
        var scenario = new SkillServiceScenario().Ship(FirstSkill).Ship();
        var fileSystem = FaultyFileSystem.FailOnWrite(scenario.FileSystem, failingWriteNumber: 3);

        // Act
        var envelope = scenario.Install("claude", fileSystem: fileSystem);

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.IoError, PlanScenario.PathOf(ClaudeFolder, "SKILL.md"));
        scenario.Disk.Read(ClaudeFolder, skill: FirstSkill).Should().Be("new");
        var manifest = scenario.LoadManifest();
        manifest.Agents.Should().Equal("claude");
        manifest.Skills.Keys.Should().Equal(FirstSkill);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Install_WriteFails_ReturnsIoError()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        var fileSystem = FaultyFileSystem.FailOnEveryContentWrite(scenario.FileSystem);

        // Act
        var envelope = scenario.Install("claude", fileSystem: fileSystem);

        // Assert — no temporary file and no manifest is left
        envelope.ShouldFailWith(ShadeKitCodes.IoError, FaultyFileSystem.FailureMessage,
            PlanScenario.PathOf(ClaudeFolder, "SKILL.md"));
        scenario.FilesBelow(PlanScenario.UserFolder).Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Install_SkillCannotBeRead_ReturnsIoErrorAndWritesNothing()
    {
        // Arrange — the first skill could be written, but the second one cannot be compared
        var scenario = new SkillServiceScenario().Ship(FirstSkill).Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"]);
        scenario.SaveManifest();
        var unreadable = PlanScenario.PathOf(ClaudeFolder, "SKILL.md");
        var fileSystem = FaultyFileSystem.FailOnReadOf(scenario.FileSystem, unreadable);

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Install("claude", force: true, fileSystem));

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.IoError, unreadable);
    }

    [Theory]
    [InlineData(2, SkillResult.Unchanged, SkillResult.Created)]
    [InlineData(3, SkillResult.Unchanged, SkillResult.Created)]
    [InlineData(4, SkillResult.Unchanged, SkillResult.Unchanged)]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Install_AfterFailedRun_CompletesTheRest(int failingWriteNumber, SkillResult first, SkillResult second)
    {
        // Arrange — the writes are: first skill, manifest, second skill, manifest
        var scenario = new SkillServiceScenario().Ship(FirstSkill).Ship();
        var fileSystem = FaultyFileSystem.FailOnWrite(scenario.FileSystem, failingWriteNumber);
        scenario.Install("claude", fileSystem: fileSystem).Ok.Should().BeFalse();

        // Act
        var envelope = scenario.Install("claude");

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, ["claude"], (FirstSkill, first), (Skill, second)));
        scenario.Disk.Read(ClaudeFolder).Should().Be("new");
        scenario.LoadManifest().Skills.Keys.Should().BeEquivalentTo(FirstSkill, Skill);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Install_AfterUninstallLeftExtraFile_WritesSkillAndKeepsFile()
    {
        // Arrange — Finder can create such a file
        var scenario = new SkillServiceScenario().Ship();
        scenario.Install("claude");
        scenario.Disk.Write(ClaudeFolder, Skill, (".DS_Store", "finder"));
        scenario.Uninstall("claude");
        var filesAfterUninstall = scenario.FilesBelow(ClaudeFolder).ToList();

        // Act
        var envelope = scenario.Install("claude");

        // Assert
        filesAfterUninstall.Should().Equal(PlanScenario.PathOf(ClaudeFolder, ".DS_Store"));
        envelope.ShouldReport(Report(ClaudeFolder, ["claude"], (Skill, SkillResult.Created)));
        scenario.Disk.Read(ClaudeFolder).Should().Be("new");
        scenario.Disk.Read(ClaudeFolder, ".DS_Store").Should().Be("finder");
        PlanScenario.EntryOf(scenario.LoadManifest(), ClaudeFolder).Files.Should().Equal("SKILL.md");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Install_AfterFailureInsideSkill_NeedsForce()
    {
        // Arrange — the first file of the skill is replaced, the second one is not
        var scenario = new SkillServiceScenario().Ship(Skill, ("SKILL.md", "new"), ("references/a.md", "new"));
        scenario.Disk.Install(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"), ("references/a.md", "old"));
        scenario.SaveManifest();
        var fileSystem = FaultyFileSystem.FailOnWrite(scenario.FileSystem, failingWriteNumber: 2);

        // Act
        var failed = scenario.Install("claude", fileSystem: fileSystem);
        var withoutForce = scenario.RunWithoutChange(() => scenario.Install("claude"));
        var withForce = scenario.Install("claude", force: true);

        // Assert
        failed.ShouldFailWith(ShadeKitCodes.IoError, PlanScenario.PathOf(ClaudeFolder, "references/a.md"));
        withoutForce.ShouldHaveConflicts((ShadeKitCodes.SkillModified, PlanScenario.FolderOf(ClaudeFolder)));
        withForce.ShouldReport(Report(ClaudeFolder, ["claude"], (Skill, SkillResult.Updated)));
        scenario.Disk.Read(ClaudeFolder, "references/a.md").Should().Be("new");
    }

    [Fact]
    public void Install_RequestIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new SkillInstallService(new UserFolder(), new MockFileSystem(), new EmbeddedSkillSource());

        // Act
        var act = () => sut.Install(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }
}
