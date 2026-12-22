using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Planning;
using static CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning.PlanScenario;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;

/// <summary>
/// Tests <see cref="SkillPlanner" /> for agents that lose a skill, because of <c>uninstall</c> or because the skill is
/// no longer shipped (tables B and C of the spec).
/// </summary>
public class SkillPlannerRemovalTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void PlanUninstall_LastAgent_Removes(bool force)
    {
        // Arrange — the files give the recorded hash; an extra file stays
        var scenario = new PlanScenario().Ship()
            .Install(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"), ("references/a.md", "a"))
            .Write(ClaudeFolder, Skill, ("notes.md", "mine"));

        // Act
        var plan = scenario.PlanUninstall(["claude"], force);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, [], SkillResult.Removed)]);
        scenario.Apply(plan);
        scenario.Read(ClaudeFolder).Should().BeNull();
        scenario.FileSystem.Directory.Exists(PathOf(ClaudeFolder, "references")).Should().BeFalse();
        scenario.Read(ClaudeFolder, "notes.md").Should().Be("mine");
        scenario.SavedManifests.Single().Skills.Should().BeEmpty();
        scenario.SavedManifests.Single().Agents.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void PlanUninstall_SameAsShippedSkill_DeletesFilesOfResult(bool force)
    {
        // Arrange — the files are current, but the entry still names the files of an earlier version
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), ("added.md", "a"))
            .Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"))
            .Write(ClaudeFolder, Skill, ("SKILL.md", "new"), ("added.md", "a"));

        // Act
        var plan = scenario.PlanUninstall(["claude"], force);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, [], SkillResult.Removed)]);
        scenario.Apply(plan);
        scenario.FileSystem.Directory.Exists(FolderOf(ClaudeFolder)).Should().BeFalse();
        scenario.FileSystem.Directory.Exists(ClaudeFolder).Should().BeTrue();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void PlanUninstall_MissingFolder_DropsEntry(bool force)
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"));

        // Act
        var plan = scenario.PlanUninstall(["claude"], force);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Actions.Should().BeEmpty();
        plan.FinalManifest!.Skills.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, [], SkillResult.Removed)]);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void PlanUninstall_ChangedByHand_ReportsSkillModified()
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Install(ClaudeFolder, ["claude"]).ChangeByHand(ClaudeFolder);

        // Act
        var plan = scenario.PlanUninstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
        plan.Actions.Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void PlanUninstall_ChangedByHandWithForce_DeletesFilesOfEntry()
    {
        // Arrange — one file is changed, and one is a link now
        var scenario = new PlanScenario().Ship()
            .Install(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"), ("linked.md", "l"))
            .ChangeByHand(ClaudeFolder).Write(ClaudeFolder, Skill, ("notes.md", "mine"));
        scenario.FileSystem.File.Delete(PathOf(ClaudeFolder, "linked.md"));
        scenario.Link(PathOf(ClaudeFolder, "linked.md"));

        // Act
        var plan = scenario.PlanUninstall(["claude"], force: true);

        // Assert
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, [], SkillResult.Removed)]);
        scenario.Apply(plan);
        scenario.FileSystem.Directory.GetFileSystemEntries(FolderOf(ClaudeFolder)).Should()
            .Equal(PathOf(ClaudeFolder, "notes.md"));
        scenario.FileSystem.File.ReadAllText(Path.Combine(OutsideFolder, "SKILL.md")).Should().Be("outside");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void PlanUninstall_LinkAboveFilesOfEntryWithForce_RemovesLinkOnce()
    {
        // Arrange
        (string, string)[] files = [("SKILL.md", "old"), ("references/a.md", "a"), ("references/b.md", "b")];
        var scenario = new PlanScenario().Ship().Install(ClaudeFolder, ["claude"], Skill, files)
            .Link(PathOf(ClaudeFolder, "references"));

        // Act
        var plan = scenario.PlanUninstall(["claude"], force: true);

        // Assert
        plan.Actions.Single().Changes.ToRemove.Should().Equal($"{Skill}/references");
        scenario.Apply(plan);
        scenario.FileSystem.Directory.Exists(FolderOf(ClaudeFolder)).Should().BeFalse();
        scenario.FileSystem.File.ReadAllText(Path.Combine(OutsideFolder, "SKILL.md")).Should().Be("outside");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-21")]
    public void PlanUninstall_ForeignFileAboveFileOfEntryWithForce_KeepsForeignFile()
    {
        // Arrange — nothing needs the path of the file
        var scenario = new PlanScenario().Ship()
            .Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old"), ("references/a.md", "a"))
            .Write(ClaudeFolder, Skill, ("SKILL.md", "old"), ("references", "mine"));

        // Act
        var plan = scenario.PlanUninstall(["claude"], force: true);

        // Assert
        plan.Actions.Single().Changes.ToRemove.Should().BeEmpty();
        scenario.Apply(plan).Read(ClaudeFolder, "references").Should().Be("mine");
        scenario.Read(ClaudeFolder).Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void PlanUninstall_LinkedSkillFolder_ReportsSkillNotManaged()
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "outside"))
            .Link(FolderOf(ClaudeFolder));

        // Act
        var plan = scenario.PlanUninstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillNotManaged, FolderOf(ClaudeFolder)));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void PlanUninstall_LinkedSkillFolderWithForce_RemovesOnlyLink()
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "outside"))
            .Link(FolderOf(ClaudeFolder));

        // Act
        var plan = scenario.PlanUninstall(["claude"], force: true);

        // Assert
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, [], SkillResult.Removed)]);
        plan.Actions.Single().Changes.Should().BeEquivalentTo(new SkillFileChanges([Skill], [], []));
        scenario.Apply(plan);
        scenario.FileSystem.Directory.GetFileSystemEntries(ClaudeFolder).Should().BeEmpty();
        scenario.FileSystem.File.ReadAllText(Path.Combine(OutsideFolder, "SKILL.md")).Should().Be("outside");
    }

    [Theory]
    [InlineData("missing", false)]
    [InlineData("missing", true)]
    [InlineData("current", false)]
    [InlineData("current", true)]
    [InlineData("recorded", false)]
    [InlineData("recorded", true)]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void PlanUninstall_OtherAgentLeft_KeepsFiles(string state, bool force)
    {
        // Arrange
        var scenario = new PlanScenario().Ship();
        if (state == "missing")
        {
            scenario.Record(AgentsFolder, ["codex", "copilot"], Skill, ("SKILL.md", "old"));
        }
        else
        {
            scenario.Install(AgentsFolder, ["codex", "copilot"], state == "current" ? "new" : "old");
        }

        // Act
        var plan = scenario.PlanUninstall(["codex"], force);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Actions.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(AgentsFolder, ["copilot"], SkillResult.Unchanged)]);
        plan.FinalManifest!.Agents.Should().Equal("copilot");
        EntryOf(plan.FinalManifest, AgentsFolder).Should().BeEquivalentTo(
            EntryOf(scenario.CreateManifest(), AgentsFolder) with { Agents = ["copilot"] });
    }

    [Theory]
    [InlineData(false, ShadeKitCodes.SkillModified)]
    [InlineData(true, ShadeKitCodes.SkillNotManaged)]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void PlanUninstall_OtherAgentLeftAndSkillChanged_ReportsConflict(bool isLink, string expectedCode)
    {
        // Arrange
        var scenario = CreateChangedSharedSkill(isLink).Ship();

        // Act
        var plan = scenario.PlanUninstall(["codex"]);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(expectedCode, FolderOf(AgentsFolder)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void PlanUninstall_OtherAgentLeftAndSkillChangedWithForce_LeavesFiles(bool isLink)
    {
        // Arrange
        var scenario = CreateChangedSharedSkill(isLink).Ship();

        // Act
        var plan = scenario.PlanUninstall(["codex"], force: true);

        // Assert
        plan.Actions.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(AgentsFolder, ["copilot"], SkillResult.Unchanged)]);
        EntryOf(plan.FinalManifest!, AgentsFolder).Agents.Should().Equal("copilot");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void PlanUninstall_FolderNotInTargetTable_FindsRecordedFolders()
    {
        // Arrange — an unfinished move left two entries for the agent
        var scenario = new PlanScenario().Ship().Install(LegacyFolder, ["claude"]).Install(ClaudeFolder, ["claude"]);

        // Act
        var plan = scenario.PlanUninstall(["claude"]);

        // Assert
        plan.Directories.Should().BeEquivalentTo(
        [
            Report(ClaudeFolder, [], SkillResult.Removed), Report(LegacyFolder, [], SkillResult.Removed)
        ], options => options.WithStrictOrdering());
        scenario.Apply(plan);
        scenario.Read(ClaudeFolder).Should().BeNull();
        scenario.Read(LegacyFolder).Should().BeNull();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-9")]
    public void Plan_SkillNoLongerShipped_Removes(bool force)
    {
        // Arrange
        var scenario = new PlanScenario().Ship("shade-kit-spec", ("SKILL.md", "spec"))
            .Install(ClaudeFolder, ["claude"]);

        // Act
        var plan = scenario.PlanInstall(["claude"], force);

        // Assert
        plan.Directories.Should().BeEquivalentTo(
        [
            new SkillDirectoryReport(ClaudeFolder, ["claude"],
            [
                new SkillReport(Skill, SkillResult.Removed), new SkillReport("shade-kit-spec", SkillResult.Created)
            ])
        ]);
        scenario.Apply(plan).Read(ClaudeFolder).Should().BeNull();
        scenario.SavedManifests[^1].Skills.Keys.Should().Equal("shade-kit-spec");
        scenario.SavedManifests[^1].Agents.Should().Equal("claude");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void Plan_ChangedSkillNoLongerShipped_IsConflictAndForceRemoves()
    {
        // Arrange
        var scenario = new PlanScenario().Install(ClaudeFolder, ["claude"]).ChangeByHand(ClaudeFolder);

        // Act
        var plan = scenario.PlanInstall(["claude"]);
        var forced = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(ClaudeFolder)));
        forced.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, [], SkillResult.Removed)]);
        scenario.Apply(forced).Read(ClaudeFolder).Should().BeNull();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-9")]
    public void Plan_SkillNoLongerShippedAndOtherAgentLeft_KeepsFiles(bool force)
    {
        // Arrange — install works only for the named agent
        var scenario = new PlanScenario().Install(AgentsFolder, ["codex", "copilot"]);

        // Act
        var plan = scenario.PlanInstall(["codex"], force);

        // Assert
        plan.Actions.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(AgentsFolder, ["copilot"], SkillResult.Unchanged)]);
        plan.FinalManifest!.Agents.Should().Equal("codex", "copilot");
    }

    [Theory]
    [InlineData(false, ShadeKitCodes.SkillModified)]
    [InlineData(true, ShadeKitCodes.SkillNotManaged)]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void Plan_ChangedSkillNoLongerShippedAndOtherAgentLeft_IsConflictAndForceLeavesFiles(bool isLink,
        string expectedCode)
    {
        // Arrange
        var scenario = CreateChangedSharedSkill(isLink);

        // Act
        var plan = scenario.PlanInstall(["codex"]);
        var forced = scenario.PlanInstall(["codex"], force: true);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(expectedCode, FolderOf(AgentsFolder)));
        forced.Actions.Should().BeEmpty();
        forced.Directories.Should().BeEquivalentTo([Report(AgentsFolder, ["copilot"], SkillResult.Unchanged)]);
        EntryOf(forced.FinalManifest!, AgentsFolder).Agents.Should().Equal("copilot");
    }

    private static PlanScenario CreateChangedSharedSkill(bool isLink)
    {
        var scenario = new PlanScenario().Install(AgentsFolder, ["codex", "copilot"]);

        return isLink ? scenario.Link(FolderOf(AgentsFolder)) : scenario.ChangeByHand(AgentsFolder);
    }
}
