using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Planning;
using CreativeCoders.ShadeKit.Core.Skills.Transformation;
using static CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning.PlanScenario;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;

/// <summary>
/// Tests <see cref="SkillPlanner" /> for skills folders that lead to the same place through links, and for agents of
/// different targets in one folder.
/// </summary>
public class SkillPlannerSharedFolderTests
{
    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Plan_TwoFoldersAreSamePlace_ShareOneFolder()
    {
        // Arrange
        var scenario = new PlanScenario { ResolvedFolders = { [ClaudeFolder] = AgentsFolder } }.Ship();

        // Act
        var plan = scenario.PlanInstall(["claude", "codex"]);

        // Assert
        plan.Actions.Should().ContainSingle();
        plan.Directories.Should().BeEquivalentTo([Report(AgentsFolder, ["claude", "codex"], SkillResult.Created)]);
        plan.Actions.Single().Manifest.Skills[Skill].Should().ContainSingle()
            .Which.Directory.Should().Be(FolderOf(AgentsFolder));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void PlanUninstall_TwoFoldersAreSamePlace_KeepsFilesOfOtherAgent()
    {
        // Arrange — the entries were recorded before the link was made
        var scenario = new PlanScenario { ResolvedFolders = { [ClaudeFolder] = AgentsFolder } }.Ship()
            .Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "old")).Install(AgentsFolder, ["codex"]);

        // Act
        var plan = scenario.PlanUninstall(["claude"]);

        // Assert
        plan.Actions.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(AgentsFolder, ["codex"], SkillResult.Unchanged)]);
        plan.FinalManifest!.Skills[Skill].Should().ContainSingle().Which.Agents.Should().Equal("codex");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Plan_EntriesResolveToSameFolder_AreMerged()
    {
        // Arrange — the entry that already names the resolved path wins, although it is not the first one
        var scenario = new PlanScenario { ResolvedFolders = { [ClaudeFolder] = LegacyFolder } }
            .Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "other"), ("other.md", "o"))
            .Install(LegacyFolder, ["codex"]);

        // Act
        var layout = scenario.CreateLayout(SkillOperation.Uninstall, force: false, ["antigravity"]);

        // Assert
        layout.Manifest.Skills[Skill].Should().BeEquivalentTo(
        [
            EntryOf(scenario.CreateManifest(), LegacyFolder) with { Agents = ["claude", "codex"] }
        ]);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Plan_NoEntryNamesResolvedFolder_TakesFirstEntryByDirectory()
    {
        // Arrange
        var resolved = Path.Combine(OutsideFolder, "skills");
        var scenario = new PlanScenario
        {
            ResolvedFolders = { [ClaudeFolder] = resolved, [AgentsFolder] = resolved }
        };
        scenario.Record(ClaudeFolder, ["claude"], Skill, ("SKILL.md", "claude"))
            .Record(AgentsFolder, ["codex"], Skill, ("SKILL.md", "agents"));

        // Act
        var layout = scenario.CreateLayout(SkillOperation.Uninstall, force: false, ["antigravity"]);

        // Assert
        layout.Manifest.Skills[Skill].Should().BeEquivalentTo(
        [
            EntryOf(scenario.CreateManifest(), AgentsFolder) with
            {
                Directory = FolderOf(resolved), Agents = ["claude", "codex"]
            }
        ]);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Plan_LinkWasRemoved_CreatesFolderAndKeepsSharedOne()
    {
        // Arrange — claude is recorded in the folder to which its own one no longer leads
        var scenario = new PlanScenario().Ship("same").Install(AgentsFolder, ["claude", "codex"], "same");

        // Act
        var plan = scenario.PlanInstall(["claude", "codex"]);

        // Assert
        plan.Directories.Should().BeEquivalentTo(
        [
            Report(AgentsFolder, ["codex"], SkillResult.Unchanged),
            Report(ClaudeFolder, ["claude"], SkillResult.Created)
        ]);
        plan.Actions.Should().ContainSingle();
        EntryOf(plan.Actions.Single().Manifest, AgentsFolder).Agents.Should().Equal("codex");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_AgentsOfDifferentTargetsInOneFolder_WritesFilesForFirstAgent()
    {
        // Arrange
        var scenario = new PlanScenario
        {
            ResolvedFolders = { [AgentsFolder] = ClaudeFolder },
            Pipeline = new SkillPipeline([new TargetNameStep()])
        }.Ship();

        // Act — the order in which the agents are named does not matter
        var plan = scenario.PlanInstall(["codex", "claude"]);

        // Assert
        scenario.Apply(plan).Read(ClaudeFolder).Should().Be(nameof(SkillTarget.Claude));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Plan_ForcedMoveLeavesAgentOfOtherTarget_RewritesFilesForAgentLeft()
    {
        // Arrange — before the run, the folder holds the files for claude; codex is left
        var scenario = new PlanScenario { Pipeline = new SkillPipeline([new TargetNameStep()]) }.Ship()
            .Install(LegacyFolder, ["claude", "codex"]).ChangeByHand(LegacyFolder);

        // Act
        var plan = scenario.PlanInstall(["claude"], force: true);

        // Assert
        scenario.Apply(plan).Read(LegacyFolder).Should().Be(nameof(SkillTarget.Agents));
        scenario.Read(ClaudeFolder).Should().Be(nameof(SkillTarget.Claude));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void PlanUninstall_FolderHoldsFilesForTargetBeforeRun_IsNoConflict()
    {
        // Arrange — the files are those for claude, the first agent before the run, but not for codex, which is left
        var scenario = new PlanScenario { Pipeline = new SkillPipeline([new TargetNameStep()]) }.Ship()
            .Record(LegacyFolder, ["claude", "codex"], Skill, ("SKILL.md", "old"))
            .Write(LegacyFolder, Skill, ("SKILL.md", nameof(SkillTarget.Claude)));

        // Act
        var plan = scenario.PlanUninstall(["claude"]);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo([Report(LegacyFolder, ["codex"], SkillResult.Unchanged)]);
    }
}
