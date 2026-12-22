using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.Skills.Planning;
using static CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning.PlanScenario;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;

/// <summary>
/// Tests <see cref="SkillPlanner" /> for the new folder of an agent (table A of the spec).
/// </summary>
public class SkillPlannerNewFolderTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-16")]
    public void Plan_MissingFolder_Creates(bool force)
    {
        // Arrange
        var scenario = new PlanScenario().Ship();

        // Act
        var plan = scenario.PlanInstall(["claude"], force);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Created)]);
        scenario.Apply(plan).Read(ClaudeFolder).Should().Be("new");
        var entry = EntryOf(scenario.SavedManifests.Single(), ClaudeFolder);
        entry.Should().BeEquivalentTo(new SkillManifestEntry(FolderOf(ClaudeFolder), ["claude"], CliVersion,
            SkillHash.Compute([new SkillFile("SKILL.md", "new"u8.ToArray())]), ["SKILL.md"]));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_RecordedSkillWasDeletedByHand_Creates()
    {
        // Arrange — an entry, but only an empty folder on disk
        var scenario = new PlanScenario().Ship().Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"));
        scenario.FileSystem.AddDirectory(PathOf(ClaudeFolder, "references"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Created)]);
        scenario.Apply(plan).Read(ClaudeFolder).Should().Be("new");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-16")]
    public void Plan_SameAsNewResult_IsUnchanged(bool force)
    {
        // Arrange
        var scenario = new PlanScenario().Ship("same").Install(ClaudeFolder, ["claude"], "same");

        // Act
        var plan = scenario.PlanInstall(["claude"], force);

        // Assert — only the entry moves on to the running version
        plan.Conflicts.Should().BeEmpty();
        plan.Actions.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Unchanged)]);
        EntryOf(plan.FinalManifest!, ClaudeFolder).Version.Should().Be(CliVersion);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_SameAsNewResultWithoutEntry_TakesFolderOver()
    {
        // Arrange — an extra file does not change the state
        var scenario = new PlanScenario().Ship("same")
            .Write(ClaudeFolder, Skill, ("SKILL.md", "same"), ("notes.md", "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Actions.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Unchanged)]);
        EntryOf(plan.FinalManifest!, ClaudeFolder).Files.Should().Equal("SKILL.md");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_SameAsNewResultButNotAsManifestHash_IsUnchanged()
    {
        // Arrange — for example after an interrupted run that wrote the files but not the manifest
        var scenario = new PlanScenario().Ship().Install(ClaudeFolder, ["claude"])
            .Write(ClaudeFolder, Skill, ("SKILL.md", "new"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Actions.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Unchanged)]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-16")]
    public void Plan_SameAsManifestHash_Replaces(bool force)
    {
        // Arrange — a file is changed, one is new, one is no longer in the skill, and one is an extra file
        var scenario = new PlanScenario()
            .Ship(Skill, ("SKILL.md", "new"), ("references/new.md", "n"))
            .Install(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"), ("scripts/old.sh", "o"))
            .Write(ClaudeFolder, Skill, ("notes.md", "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"], force);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Updated)]);
        scenario.Apply(plan);
        scenario.Read(ClaudeFolder).Should().Be("new");
        scenario.Read(ClaudeFolder, "references/new.md").Should().Be("n");
        scenario.Read(ClaudeFolder, "notes.md").Should().Be("mine");
        scenario.FileSystem.Directory.Exists(PathOf(ClaudeFolder, "scripts")).Should().BeFalse();
        EntryOf(scenario.SavedManifests.Single(), ClaudeFolder).Files.Should().Equal("SKILL.md", "references/new.md");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_OldFileLeftNextToCurrentFiles_ReplacesOnlyWhenHashFits()
    {
        // Arrange — the new version only leaves out a file
        var untouched = new PlanScenario().Ship(Skill, ("SKILL.md", "same"))
            .Install(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "same"), ("old.md", "o"));
        var changed = new PlanScenario().Ship(Skill, ("SKILL.md", "same"))
            .Install(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "same"), ("old.md", "o"))
            .Write(ClaudeFolder, Skill, ("old.md", "changed"));

        // Act
        var untouchedPlan = untouched.PlanInstall(["claude"]);
        var changedPlan = changed.PlanInstall(["claude"]);

        // Assert
        untouched.Apply(untouchedPlan).Read(ClaudeFolder, "old.md").Should().BeNull();
        changedPlan.Conflicts.Should()
            .Equal(new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
    }

    [Theory]
    [InlineData("old.md")]
    [InlineData("scripts")]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_LinkLeftAtOldFileNextToCurrentFiles_IsConflictAndForceRemovesLink(string link)
    {
        // Arrange — the new version leaves out both old files; a link stands at one of them, or above it
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "same"))
            .Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "same"), ("old.md", "o"), ("scripts/old.sh", "o"))
            .Write(ClaudeFolder, Skill, ("SKILL.md", "same")).Link(PathOf(ClaudeFolder, link));

        // Act
        var plan = scenario.PlanInstall(["claude"]);
        var forced = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
        forced.Actions.Single().Changes.ToRemove.Should().Equal($"{Skill}/{link}");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_ExtraFileAboveDeletedOldFile_IsUnchanged()
    {
        // Arrange — the old file is gone, and an extra file stands where its folder was
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "same"))
            .Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "same"), ("scripts/old.sh", "o"))
            .Write(ClaudeFolder, Skill, ("SKILL.md", "same"), ("scripts", "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Unchanged)]);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-19")]
    public void Plan_FileOfSkillBecomesFolder_IsConflictAndForceReplacesFile()
    {
        // Arrange
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), ("references/a.md", "a"))
            .Install(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"), ("references", "a file"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);
        var forced = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
        scenario.Apply(forced).Read(ClaudeFolder, "references/a.md").Should().Be("a");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-19")]
    public void Plan_FolderAtNewSkillFile_IsNoConflict()
    {
        // Arrange — a known limit of the spec: the write then ends with io-error, also with force
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), ("references", "r"))
            .Install(ClaudeFolder, ["claude"]).Write(ClaudeFolder, Skill, ("references/mine.md", "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Actions.Single().Changes.ToRemove.Should().BeEmpty();
    }

    [Theory]
    [InlineData("references/new.md", "references/new.md")]
    [InlineData("references/new.md", "references")]
    [Trait("Requirement", "cli-skill-install:FR-19")]
    public void Plan_ForeignFileAtNewSkillFile_ReportsSkillModified(string newFile, string foreignFile)
    {
        // Arrange
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), (newFile, "n"))
            .Install(ClaudeFolder, ["claude"]).Write(ClaudeFolder, Skill, (foreignFile, "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
        plan.Actions.Should().BeEmpty();
        plan.FinalManifest.Should().BeNull();
        plan.Directories.Should().BeEmpty();
    }

    [Theory]
    [InlineData("references/new.md", "references/new.md")]
    [InlineData("references/new.md", "references")]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void Plan_ForeignFileAtNewSkillFileWithForce_OverwritesFile(string newFile, string foreignFile)
    {
        // Arrange
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), (newFile, "n"))
            .Install(ClaudeFolder, ["claude"]).Write(ClaudeFolder, Skill, (foreignFile, "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Updated)]);
        scenario.Apply(plan).Read(ClaudeFolder, newFile).Should().Be("n");
    }

    [Theory]
    [InlineData("references/new.md")]
    [InlineData("references")]
    [Trait("Requirement", "cli-skill-install:FR-19")]
    public void Plan_LinkAtOrAboveNewSkillFile_IsConflictAndForceRemovesLink(string link)
    {
        // Arrange
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), ("references/new.md", "n"))
            .Install(ClaudeFolder, ["claude"]).Link(PathOf(ClaudeFolder, link));

        // Act
        var plan = scenario.PlanInstall(["claude"]);
        var forced = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
        forced.Actions.Single().Changes.ToRemove.Should().Equal($"{Skill}/{link}");
        scenario.Apply(forced).Read(ClaudeFolder, "references/new.md").Should().Be("n");
        scenario.FileSystem.File.ReadAllText(Path.Combine(OutsideFolder, "SKILL.md")).Should().Be("outside");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-19")]
    public void Plan_SameFileAtNewSkillFile_IsNoConflict()
    {
        // Arrange
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), ("references/new.md", "n"))
            .Install(ClaudeFolder, ["claude"]).Write(ClaudeFolder, Skill, ("references/new.md", "n"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Updated)]);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void Plan_ChangedByHand_ReportsSkillModified()
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Install(ClaudeFolder, ["claude"]).ChangeByHand(ClaudeFolder);

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
        plan.Actions.Should().BeEmpty();
        plan.FinalManifest.Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_FileOfSkillReplacedByLink_ReportsSkillModified()
    {
        // Arrange — links inside a skill folder count as changed, and force removes them
        (string, string)[] files = [("SKILL.md", "s"), ("references/a.md", "a"), ("references/b.md", "b")];
        var scenario = new PlanScenario().Ship(Skill, files).Install(ClaudeFolder, ["claude"], Skill, files)
            .Link(PathOf(ClaudeFolder, "references"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);
        var forced = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
        forced.Actions.Single().Changes.ToRemove.Should().Equal($"{Skill}/references");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void Plan_ChangedByHandWithForce_OverwritesResultAndDeletesOldFiles()
    {
        // Arrange
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"))
            .Install(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"), ("old.md", "o"))
            .ChangeByHand(ClaudeFolder).Write(ClaudeFolder, Skill, ("notes.md", "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Updated)]);
        scenario.Apply(plan);
        scenario.Read(ClaudeFolder).Should().Be("new");
        scenario.Read(ClaudeFolder, "old.md").Should().BeNull();
        scenario.Read(ClaudeFolder, "notes.md").Should().Be("mine");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void Plan_ForeignFolder_ReportsSkillNotManaged()
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Write(ClaudeFolder, Skill, ("SKILL.md", "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillNotManaged, FolderOf(ClaudeFolder)));
        plan.Actions.Should().BeEmpty();
    }

    [Theory]
    [InlineData(".DS_Store")]
    [InlineData("references/notes.md")]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_FolderWithoutEntryHoldsOnlyExtraFile_CreatesAndKeepsFile(string extraFile)
    {
        // Arrange
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), ("references/a.md", "a"))
            .Write(ClaudeFolder, Skill, (extraFile, "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Created)]);
        scenario.Apply(plan).Read(ClaudeFolder).Should().Be("new");
        scenario.Read(ClaudeFolder, "references/a.md").Should().Be("a");
        scenario.Read(ClaudeFolder, extraFile).Should().Be("mine");
        EntryOf(scenario.SavedManifests[^1], ClaudeFolder).Files.Should().Equal("SKILL.md", "references/a.md");
    }

    [Theory]
    [InlineData("references/a.md")]
    [InlineData("references")]
    [InlineData("SKILL.md/notes.md")]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_FolderWithoutEntryHoldsFileInTheWay_ReportsSkillNotManaged(string foreignFile)
    {
        // Arrange — at a path of the skill, above one, and below one, so that a folder stands at the path
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), ("references/a.md", "a"))
            .Write(ClaudeFolder, Skill, (foreignFile, "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillNotManaged, FolderOf(ClaudeFolder)));
        plan.Actions.Should().BeEmpty();
    }

    [Theory]
    [InlineData("SKILL.md")]
    [InlineData("references")]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_FolderWithoutEntryHoldsLinkInTheWay_ReportsSkillNotManaged(string link)
    {
        // Arrange
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), ("references/a.md", "a"))
            .Link(PathOf(ClaudeFolder, link));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillNotManaged, FolderOf(ClaudeFolder)));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_FolderWithEntryHoldsOnlyExtraFile_ReportsSkillModified()
    {
        // Arrange — the files of the entry were deleted by hand
        var scenario = new PlanScenario().Ship().Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"))
            .Write(ClaudeFolder, Skill, ("notes.md", "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void Plan_ForeignFolderWithForce_OverwritesResultAndKeepsOtherFiles()
    {
        // Arrange
        var scenario = new PlanScenario().Ship()
            .Write(ClaudeFolder, Skill, ("SKILL.md", "mine"), ("other.md", "other"));

        // Act
        var plan = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Updated)]);
        scenario.Apply(plan).Read(ClaudeFolder).Should().Be("new");
        scenario.Read(ClaudeFolder, "other.md").Should().Be("other");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_LinkedSkillFolder_ReportsSkillNotManaged(bool hasEntry)
    {
        // Arrange — the entry does not make the link a managed folder
        var scenario = new PlanScenario().Ship();
        if (hasEntry)
        {
            scenario.Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "outside"));
        }

        scenario.Link(FolderOf(ClaudeFolder));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillNotManaged, FolderOf(ClaudeFolder)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void Plan_LinkOrFileAtSkillFolderWithForce_ReplacesItWithFolder(bool isLink)
    {
        // Arrange
        var scenario = new PlanScenario().Ship();
        if (isLink)
        {
            scenario.Link(FolderOf(ClaudeFolder));
        }
        else
        {
            scenario.FileSystem.AddFile(FolderOf(ClaudeFolder), "a file");
        }

        // Act
        var plan = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Updated)]);
        plan.Actions.Single().Changes.ToRemove.Should().Equal(Skill);
        scenario.Apply(plan).Read(ClaudeFolder).Should().Be("new");
        scenario.FileSystem.DirectoryInfo.New(FolderOf(ClaudeFolder)).LinkTarget.Should().BeNull();
        scenario.FileSystem.File.ReadAllText(Path.Combine(OutsideFolder, "SKILL.md")).Should().Be("outside");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void Plan_FileAtSkillFolder_ReportsSkillNotManaged()
    {
        // Arrange
        var scenario = new PlanScenario().Ship();
        scenario.FileSystem.AddFile(FolderOf(ClaudeFolder), "a file");

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillNotManaged, FolderOf(ClaudeFolder)));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void Plan_SeveralConflicts_ReportsAll()
    {
        // Arrange — two kinds of conflict in two folders, and one skill without a conflict
        var scenario = new PlanScenario()
            .Ship("shade-kit-spec", ("SKILL.md", "new")).Ship().Ship("shade-kit-done", ("SKILL.md", "new"))
            .Install(ClaudeFolder, ["claude"]).ChangeByHand(ClaudeFolder)
            .Write(AgentsFolder, "shade-kit-spec", ("SKILL.md", "mine"))
            .Write(ClaudeFolder, "shade-kit-done", ("SKILL.md", "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude", "codex"]);

        // Assert — ordered by path
        plan.Conflicts.Should().Equal(
            new SkillConflict(ShadeKitCodes.SkillNotManaged, FolderOf(AgentsFolder, "shade-kit-spec")),
            new SkillConflict(ShadeKitCodes.SkillNotManaged, FolderOf(ClaudeFolder, "shade-kit-done")),
            new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
        plan.Actions.Should().BeEmpty();
        plan.FinalManifest.Should().BeNull();
        plan.Directories.Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-9")]
    public void Plan_AgentJoinsSharedFolder_KeepsOtherAgentAndReplacesOnce()
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Install(AgentsFolder, ["codex"]);

        // Act
        var plan = scenario.PlanInstall(["copilot"]);

        // Assert
        plan.Directories.Should()
            .BeEquivalentTo([Report(AgentsFolder, ["codex", "copilot"], SkillResult.Updated)]);
        plan.Actions.Should().ContainSingle();
        EntryOf(plan.Actions.Single().Manifest, AgentsFolder).Agents.Should().Equal("codex", "copilot");
        plan.Actions.Single().Manifest.Agents.Should().Equal("codex", "copilot");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-9")]
    public void Plan_AgentNotNamed_LeavesItsFoldersOut()
    {
        // Arrange — a conflict of another agent does not matter
        var scenario = new PlanScenario().Ship().Install(AgentsFolder, ["codex"]).ChangeByHand(AgentsFolder);

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Created)]);
        EntryOf(plan.Actions.Single().Manifest, AgentsFolder).Version.Should().Be(InstalledVersion);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-10")]
    public void Plan_NewSkillInCli_CreatesForEveryAgent()
    {
        // Arrange
        var scenario = new PlanScenario().Ship("same").Ship("shade-kit-spec", ("SKILL.md", "spec"))
            .Install(ClaudeFolder, ["claude"], "same").Install(AgentsFolder, ["codex", "copilot"], "same");

        // Act
        var plan = scenario.PlanInstall(["claude", "codex", "copilot"]);

        // Assert
        plan.Directories.Should().BeEquivalentTo(
        [
            new SkillDirectoryReport(AgentsFolder, ["codex", "copilot"],
            [
                new SkillReport(Skill, SkillResult.Unchanged), new SkillReport("shade-kit-spec", SkillResult.Created)
            ]),
            new SkillDirectoryReport(ClaudeFolder, ["claude"],
            [
                new SkillReport(Skill, SkillResult.Unchanged), new SkillReport("shade-kit-spec", SkillResult.Created)
            ])
        ], options => options.WithStrictOrdering());
    }
}
