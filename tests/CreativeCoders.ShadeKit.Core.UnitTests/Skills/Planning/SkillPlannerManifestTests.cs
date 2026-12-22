using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.Skills.Planning;
using CreativeCoders.ShadeKit.Core.Skills.Transformation;
using static CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning.PlanScenario;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;

/// <summary>
/// Tests which manifests a plan of <see cref="SkillPlanner" /> saves, and what a second run then finds.
/// </summary>
public class SkillPlannerManifestTests
{
    private const string OtherSkill = "shade-kit-spec";

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Plan_TwoSkills_SavesManifestAfterEachSkillWithAgentFromFirstSave()
    {
        // Arrange
        var scenario = new PlanScenario().Ship(OtherSkill, ("SKILL.md", "spec")).Ship();

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.Actions.Select(action => action.SkillName).Should().Equal(Skill, OtherSkill);
        plan.Actions[0].Manifest.Skills.Keys.Should().Equal(Skill);
        plan.Actions[0].Manifest.Agents.Should().Equal("claude");
        plan.Actions[1].Manifest.Skills.Keys.Should().BeEquivalentTo(Skill, OtherSkill);
        plan.FinalManifest.Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-2")]
    public void Plan_PipelineChangesFiles_RecordsHashOfTransformedFiles()
    {
        // Arrange
        var scenario = new PlanScenario { Pipeline = new SkillPipeline([new TargetNameStep()]) }.Ship();

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        EntryOf(plan.Actions.Single().Manifest, ClaudeFolder).Hash.Should()
            .Be(SkillHash.Compute([new SkillFile("SKILL.md", "Claude"u8.ToArray())]));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void PlanUninstall_TwoSkills_AgentLeavesWithLastSave()
    {
        // Arrange
        var scenario = new PlanScenario().Install(ClaudeFolder, ["claude"])
            .Install(ClaudeFolder, ["claude"], OtherSkill, ("SKILL.md", "old"));

        // Act
        var plan = scenario.PlanUninstall(["claude"]);

        // Assert
        plan.Actions.Should().HaveCount(2);
        plan.Actions[0].Manifest.Agents.Should().Equal("claude");
        plan.Actions[0].Manifest.Skills.Keys.Should().Equal(OtherSkill);
        plan.Actions[1].Manifest.Should().BeEquivalentTo(SkillManifest.Empty);
        plan.FinalManifest.Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void PlanUninstall_AgentWithoutEntries_RemovesAgentOnly()
    {
        // Arrange
        var scenario = new PlanScenario().Ship();

        // Act
        var plan = scenario.Plan(SkillOperation.Uninstall, force: false, ["claude"],
            manifest: SkillManifest.Empty with { Agents = ["claude", "codex"] });

        // Assert
        plan.Actions.Should().BeEmpty();
        plan.Directories.Should().BeEmpty();
        plan.FinalManifest!.Agents.Should().Equal("codex");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Plan_SecondRunOfSameVersion_ChangesNothing(bool force)
    {
        // Arrange
        var scenario = new PlanScenario().Ship(Skill, ("SKILL.md", "new"), ("references/a.md", "a"));
        scenario.Apply(scenario.PlanInstall(["claude", "codex"]));

        // Act
        var plan = scenario.Plan(SkillOperation.Install, force, ["claude", "codex"],
            manifest: scenario.SavedManifests[^1]);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Actions.Should().BeEmpty();
        plan.FinalManifest.Should().BeNull();
        plan.Directories.SelectMany(directory => directory.Skills).Should()
            .OnlyContain(skill => skill.Result == SkillResult.Unchanged);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Plan_RunWasInterruptedAfterFirstAction_CompletesRest()
    {
        // Arrange — a move of two skills that stops after the first save
        var scenario = new PlanScenario().Ship().Ship(OtherSkill, ("SKILL.md", "spec"))
            .Install(LegacyFolder, ["claude"]).Install(LegacyFolder, ["claude"], OtherSkill, ("SKILL.md", "old"));
        var firstPlan = scenario.PlanInstall(["claude"]);
        scenario.Apply(firstPlan with { Actions = [firstPlan.Actions[0]] });

        // Act
        var plan = scenario.Plan(SkillOperation.Install, force: false, ["claude"],
            manifest: scenario.SavedManifests[^1]);

        // Assert
        plan.Conflicts.Should().BeEmpty();
        scenario.Apply(plan);
        scenario.Read(ClaudeFolder).Should().Be("new");
        scenario.Read(ClaudeFolder, skill: OtherSkill).Should().Be("spec");
        scenario.Read(LegacyFolder).Should().BeNull();
        scenario.Read(LegacyFolder, skill: OtherSkill).Should().BeNull();
        scenario.SavedManifests[^1].Skills.Values.Should().OnlyContain(entries => entries.Count == 1);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Plan_EntryOnlyChangeAfterLastAction_IsInLastSavedManifest()
    {
        // Arrange — the second skill is equal and only moves on to the running version
        var scenario = new PlanScenario().Ship().Ship(OtherSkill, ("SKILL.md", "same"))
            .Install(ClaudeFolder, ["claude"]).Install(ClaudeFolder, ["claude"], OtherSkill, ("SKILL.md", "same"));

        // Act
        var plan = scenario.PlanInstall(["claude"]);

        // Assert
        plan.FinalManifest.Should().BeNull();
        EntryOf(plan.Actions.Single().Manifest, ClaudeFolder, OtherSkill).Version.Should().Be(CliVersion);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-14")]
    public void Plan_OtherFoldersInSkillsFolder_AreNotTouched()
    {
        // Arrange — neither shipped nor recorded, also not with force
        var scenario = new PlanScenario().Ship().Write(ClaudeFolder, "shade-kit-mine", ("SKILL.md", "mine"))
            .Write(ClaudeFolder, "other", ("SKILL.md", "other"));

        // Act
        var plan = scenario.PlanInstall(["claude"], force: true);

        // Assert
        plan.Actions.Should().ContainSingle().Which.SkillName.Should().Be(Skill);
        plan.Directories.Single().Skills.Select(skill => skill.Name).Should().Equal(Skill);
    }
}
