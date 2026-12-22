using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;
using static CreativeCoders.ShadeKit.Core.UnitTests.Skills.SkillServiceScenario;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class SkillUpdateServiceTests
{
    private const string DroppedSkill = "shade-kit-old";

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-10")]
    public void Update_OlderSkills_UpdatesEveryAgent()
    {
        // Arrange — the running CLI ships one changed skill, one new skill, and no longer the dropped one
        var scenario = new SkillServiceScenario().Ship(FirstSkill, "added").Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"]).Install(AgentsFolder, ["codex", "copilot"])
            .Install(ClaudeFolder, ["claude"], DroppedSkill, ("SKILL.md", "dropped"));
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Update();

        // Assert
        envelope.ShouldReport(
            Report(AgentsFolder, ["codex", "copilot"], (FirstSkill, SkillResult.Created), (Skill, SkillResult.Updated)),
            Report(ClaudeFolder, ["claude"], (FirstSkill, SkillResult.Created), (Skill, SkillResult.Updated),
                (DroppedSkill, SkillResult.Removed)));
        envelope.Warnings.Should().BeEmpty();
        scenario.Disk.Read(AgentsFolder).Should().Be("new");
        scenario.Disk.Read(ClaudeFolder).Should().Be("new");
        scenario.Disk.Read(AgentsFolder, skill: FirstSkill).Should().Be("added");
        scenario.FileSystem.Directory.Exists(PlanScenario.FolderOf(ClaudeFolder, DroppedSkill)).Should().BeFalse();
        var manifest = scenario.LoadManifest();
        manifest.Agents.Should().Equal("claude", "codex", "copilot");
        manifest.Skills.Keys.Should().BeEquivalentTo(FirstSkill, Skill);
        manifest.Skills.Values.SelectMany(entries => entries).Should()
            .OnlyContain(entry => entry.Version == CliVersion);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-17")]
    public void Update_ManifestNamesOldFolder_MovesSkills()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(LegacyFolder, ["claude"]);
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Update();

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, ["claude"], (Skill, SkillResult.Moved)));
        scenario.Disk.Read(ClaudeFolder).Should().Be("new");
        scenario.FileSystem.Directory.Exists(PlanScenario.FolderOf(LegacyFolder)).Should().BeFalse();
        scenario.FileSystem.Directory.Exists(LegacyFolder).Should().BeTrue();
        scenario.LoadManifest().Skills[Skill].Should().ContainSingle()
            .Which.Directory.Should().Be(PlanScenario.FolderOf(ClaudeFolder));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Update_SameContentOfNewerCli_ChangesOnlyManifest()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship(content: "same");
        scenario.Disk.Install(ClaudeFolder, ["claude"], "same");
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Update();

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, ["claude"], (Skill, SkillResult.Unchanged)));
        PlanScenario.EntryOf(scenario.LoadManifest(), ClaudeFolder).Version.Should().Be(CliVersion);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-12")]
    public void Update_NoOrEmptyManifest_WarnsNothingInstalled(bool hasManifest)
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();

        if (hasManifest)
        {
            scenario.SaveManifest();
        }

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Update());

        // Assert
        envelope.ShouldReport();
        var warning = envelope.Warnings.Should().ContainSingle().Subject;
        warning.Code.Should().Be(ShadeKitCodes.NothingInstalled);
        warning.Message.Should().Contain("shade-kit install --agent <agent>");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    public void Update_Conflict_WritesNothingAndWarnsPerConflict()
    {
        // Arrange — the conflicts are in the folders of two agents
        var scenario = new SkillServiceScenario().Ship(FirstSkill).Ship();
        scenario.Disk.Install(AgentsFolder, ["codex"]).Install(ClaudeFolder, ["claude"]).ChangeByHand(AgentsFolder)
            .Link(PlanScenario.FolderOf(ClaudeFolder));
        scenario.SaveManifest();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Update());

        // Assert
        envelope.ShouldHaveConflicts(
            (ShadeKitCodes.SkillModified, PlanScenario.FolderOf(AgentsFolder)),
            (ShadeKitCodes.SkillNotManaged, PlanScenario.FolderOf(ClaudeFolder)));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void Update_ConflictWithForce_Overwrites()
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship();
        scenario.Disk.Install(ClaudeFolder, ["claude"]).ChangeByHand(ClaudeFolder);
        scenario.SaveManifest();

        // Act
        var envelope = scenario.Update(force: true);

        // Assert
        envelope.ShouldReport(Report(ClaudeFolder, ["claude"], (Skill, SkillResult.Updated)));
        envelope.Warnings.Should().BeEmpty();
        scenario.Disk.Read(ClaudeFolder).Should().Be("new");
        scenario.FilesBelow(ClaudeFolder).Should().ContainSingle();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void Update_InvalidManifest_FailsAndKeepsManifest(bool force)
    {
        // Arrange
        var scenario = new SkillServiceScenario().Ship().BreakManifest();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Update(force));

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.ManifestInvalid, ManifestPath);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-8")]
    public void Update_UserFolderUnknown_ReturnsIoError()
    {
        // Arrange
        var scenario = new SkillServiceScenario { UserFolder = null }.Ship();

        // Act
        var envelope = scenario.RunWithoutChange(() => scenario.Update());

        // Assert
        envelope.ShouldFailWith(ShadeKitCodes.IoError, "user folder cannot be determined");
    }

    [Fact]
    public void Update_RequestIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new SkillUpdateService(new UserFolder(), new MockFileSystem(), new EmbeddedSkillSource());

        // Act
        var act = () => sut.Update(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }
}
