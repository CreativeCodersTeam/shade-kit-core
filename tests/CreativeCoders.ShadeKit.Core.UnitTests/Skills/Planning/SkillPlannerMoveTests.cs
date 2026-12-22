using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Planning;
using static CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning.PlanScenario;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;

/// <summary>
/// Tests <see cref="SkillPlanner" /> for agents whose new folder differs from their recorded folder.
/// </summary>
public class SkillPlannerMoveTests
{
    private static readonly SkillTargets CodexInLegacyFolder = TargetsWith(("codex", ".legacy/skills"));

    [Theory]
    [InlineData("missing", false)]
    [InlineData("missing", true)]
    [InlineData("current", false)]
    [InlineData("current", true)]
    [InlineData("recorded", false)]
    [InlineData("recorded", true)]
    [Trait("Requirement", "cli-skill-install:FR-17")]
    public void Plan_ChangedTargetFolder_Moves(string oldState, bool force)
    {
        // Arrange
        var scenario = new PlanScenario().Ship();
        if (oldState == "missing")
        {
            scenario.Record(LegacyFolder, ["claude"], Skill, ("SKILL.md", "old"));
        }
        else
        {
            scenario.Install(LegacyFolder, ["claude"], oldState == "current" ? "new" : "old");
        }

        // Act
        var plan = scenario.PlanInstall(["claude"], force);

        // Assert — the skill is reported once, under its new folder
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Moved)]);
        scenario.Apply(plan).Read(ClaudeFolder).Should().Be("new");
        scenario.Read(LegacyFolder).Should().BeNull();
        scenario.SavedManifests[^1].Skills[Skill].Should().ContainSingle()
            .Which.Directory.Should().Be(FolderOf(ClaudeFolder));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-17")]
    public void Plan_ChangedTargetFolder_RecordsNewFolderBeforeTouchingOldOne()
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Install(LegacyFolder, ["claude"]);

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Actions.Select(action => action.SkillsFolder).Should().Equal(ClaudeFolder, LegacyFolder);
        plan.Actions[0].Manifest.Skills[Skill].Select(entry => entry.Directory).Should()
            .BeEquivalentTo(FolderOf(ClaudeFolder), FolderOf(LegacyFolder));
        EntryOf(plan.Actions[0].Manifest, LegacyFolder).Agents.Should().Equal("claude");
        plan.Actions[1].Manifest.Skills[Skill].Should().ContainSingle();
    }

    [Theory]
    [InlineData("new")]
    [InlineData("old")]
    [Trait("Requirement", "cli-skill-install:FR-17")]
    public void Plan_UnfinishedMove_FinishesMove(string contentOfNewFolder)
    {
        // Arrange — an earlier run wrote and recorded the new folder, but did not delete the old one
        var scenario = new PlanScenario().Ship().Install(LegacyFolder, ["claude"])
            .Install(ClaudeFolder, ["claude"], contentOfNewFolder);

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Moved)]);
        scenario.Apply(plan).Read(LegacyFolder).Should().BeNull();
        scenario.Read(ClaudeFolder).Should().Be("new");
    }

    [Theory]
    [InlineData("missing", false)]
    [InlineData("missing", true)]
    [InlineData("current", false)]
    [InlineData("current", true)]
    [InlineData("recorded", false)]
    [InlineData("recorded", true)]
    [Trait("Requirement", "cli-skill-install:FR-17")]
    public void Plan_ChangedFolderOfOneSharedAgent_CreatesAndKeepsOldCopy(string oldState, bool force)
    {
        // Arrange — only codex is named, so the copy of copilot stays as it is
        var scenario = new PlanScenario().Ship();
        if (oldState == "missing")
        {
            scenario.Record(AgentsFolder, ["codex", "copilot"], Skill, ("SKILL.md", "old"));
        }
        else
        {
            scenario.Install(AgentsFolder, ["codex", "copilot"], oldState == "current" ? "new" : "old");
        }

        var contentBefore = scenario.Read(AgentsFolder);

        // Act
        var plan = scenario.PlanInstall(["codex"], force, CodexInLegacyFolder);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo(
        [
            Report(AgentsFolder, ["copilot"], SkillResult.Unchanged),
            Report(LegacyFolder, ["codex"], SkillResult.Created)
        ]);
        scenario.Apply(plan).Read(AgentsFolder).Should().Be(contentBefore);
        scenario.Read(LegacyFolder).Should().Be("new");
        EntryOf(scenario.SavedManifests[^1], AgentsFolder).Agents.Should().Equal("copilot");
        EntryOf(scenario.SavedManifests[^1], LegacyFolder).Agents.Should().Equal("codex");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-17")]
    public void Plan_BothSharedAgentsNamedAndOneMoves_UpdatesOldFolderAndCreatesNewOne()
    {
        // Arrange — the old folder is still the new folder of copilot
        var scenario = new PlanScenario().Ship().Install(AgentsFolder, ["codex", "copilot"]);

        // Act
        var plan = scenario.PlanInstall(["codex", "copilot"], targets: CodexInLegacyFolder);

        // Assert — codex leaves the old entry only after its new folder is recorded
        plan.Directories.Should().BeEquivalentTo(
        [
            Report(AgentsFolder, ["copilot"], SkillResult.Updated),
            Report(LegacyFolder, ["codex"], SkillResult.Created)
        ]);
        plan.Actions.Should().HaveCount(2);
        EntryOf(plan.Actions[0].Manifest, AgentsFolder).Agents.Should().Equal("codex", "copilot");
        EntryOf(plan.Actions[1].Manifest, AgentsFolder).Agents.Should().Equal("copilot");
        EntryOf(plan.Actions[1].Manifest, LegacyFolder).Agents.Should().Equal("codex");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-17")]
    public void Plan_AllSharedAgentsMoveToDifferentFolders_ReportsBothAsMoved()
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Install(LegacyFolder, ["claude", "codex"]);

        // Act
        var plan = scenario.PlanInstall(["claude", "codex"]);

        // Assert
        plan.Directories.Should().BeEquivalentTo(
        [
            Report(AgentsFolder, ["codex"], SkillResult.Moved), Report(ClaudeFolder, ["claude"], SkillResult.Moved)
        ]);
        plan.Actions[^1].SkillsFolder.Should().Be(LegacyFolder);
    }

    [Theory]
    [InlineData(false, ShadeKitCodes.SkillModified)]
    [InlineData(true, ShadeKitCodes.SkillNotManaged)]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void Plan_OldCopyOfMoveChanged_IsConflictAndForceRemoves(bool isLink, string expectedCode)
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Install(LegacyFolder, ["claude"]);
        _ = isLink ? scenario.Link(FolderOf(LegacyFolder)) : scenario.ChangeByHand(LegacyFolder);

        // Act
        var plan = scenario.PlanInstall(["claude"]);
        var forced = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(expectedCode, FolderOf(LegacyFolder)));
        forced.Directories.Should().BeEquivalentTo([Report(ClaudeFolder, ["claude"], SkillResult.Moved)]);
        scenario.Apply(forced).Read(ClaudeFolder).Should().Be("new");
        scenario.FileSystem.Directory.GetFileSystemEntries(LegacyFolder).Should().BeEmpty();
        scenario.FileSystem.File.ReadAllText(Path.Combine(OutsideFolder, "SKILL.md")).Should().Be("outside");
    }

    [Theory]
    [InlineData(false, ShadeKitCodes.SkillModified)]
    [InlineData(true, ShadeKitCodes.SkillNotManaged)]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void Plan_OldCopyOfSharedMoveChanged_IsConflictAndForceRewritesForAgentsLeft(bool isLink,
        string expectedCode)
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Install(AgentsFolder, ["codex", "copilot"]);
        _ = isLink ? scenario.Link(FolderOf(AgentsFolder)) : scenario.ChangeByHand(AgentsFolder);

        // Act
        var plan = scenario.PlanInstall(["codex"], targets: CodexInLegacyFolder);
        var forced = scenario.PlanInstall(["codex"], force: true, CodexInLegacyFolder);

        // Assert
        plan.Conflicts.Should().Equal(new SkillConflict(expectedCode, FolderOf(AgentsFolder)));
        forced.Directories.Should().BeEquivalentTo(
        [
            Report(AgentsFolder, ["copilot"], SkillResult.Updated),
            Report(LegacyFolder, ["codex"], SkillResult.Created)
        ]);
        forced.Actions.Select(action => action.SkillsFolder).Should().Equal(LegacyFolder, AgentsFolder);
        scenario.Apply(forced).Read(AgentsFolder).Should().Be("new");
        var entry = EntryOf(scenario.SavedManifests[^1], AgentsFolder);
        entry.Agents.Should().Equal("copilot");
        entry.Version.Should().Be(CliVersion);
        entry.Hash.Should().Be(SkillHash.Compute([new SkillFile("SKILL.md", "new"u8.ToArray())]));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-16")]
    public void Plan_ConflictsInOldAndNewFolder_ReportsBoth()
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Install(LegacyFolder, ["claude"]).ChangeByHand(LegacyFolder)
            .Write(ClaudeFolder, Skill, ("SKILL.md", "mine"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Conflicts.Should().Equal(
            new SkillConflict(ShadeKitCodes.SkillNotManaged, FolderOf(ClaudeFolder)),
            new SkillConflict(ShadeKitCodes.SkillModified, FolderOf(LegacyFolder)));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-17")]
    public void Plan_AgentsSwapFolders_KeepsBothFolders()
    {
        // Arrange — each folder is the new folder of one agent and the recorded folder of the other
        var scenario = new PlanScenario().Ship("same").Install(ClaudeFolder, ["codex"], "same")
            .Install(LegacyFolder, ["claude"], "same");

        // Act
        var plan = scenario.PlanInstall(["claude", "codex"], targets: CodexInLegacyFolder);

        // Assert
        plan.Actions.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo(
        [
            Report(ClaudeFolder, ["claude"], SkillResult.Unchanged),
            Report(LegacyFolder, ["codex"], SkillResult.Unchanged)
        ]);
    }
}
