using System.Text.RegularExpressions;
using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public partial class SkillCliCallsTests
{
    private const string StatusSkillName = "shade-kit-status";

    // The commands that read the workflow state and write nothing (spec skill-status FR-3).
    private static readonly string[] ReadingCommands = ["version", "status", "feature list"];

    private const string ResearchSkillName = "shade-kit-research";

    // The reading commands plus the two writing calls of the Research step (spec skill-research FR-3).
    private static readonly string[] ResearchCommands =
        ["version", "status", "feature list", "phase enter spec", "step done research"];

    private const string RefineSkillName = "shade-kit-refine";

    // The reading commands plus the one writing call of the Refine step (spec skill-refine FR-3).
    private static readonly string[] RefineCommands = ["version", "status", "feature list", "step done refine"];

    private const string SpecSkillName = "shade-kit-spec";

    // The reading commands plus the one writing call of the Create Spec step (spec skill-create-spec FR-3).
    private static readonly string[] SpecCommands = ["version", "status", "feature list", "step done create-spec"];

    private const string DiagnoseBugSkillName = "shade-kit-diagnose-bug";

    // The reading commands plus the two writing calls of the Diagnose Bug step (spec skill-diagnose-bug FR-3).
    private static readonly string[] DiagnoseBugCommands =
        ["version", "status", "feature list", "phase enter spec", "step done diagnose-bug"];

    private const string PlanSkillName = "shade-kit-plan";

    // The reading commands plus the three writing calls of the Create Dev Plan step (spec skill-plan FR-3).
    private static readonly string[] PlanCommands =
        ["version", "status", "feature list", "phase enter implement", "step done create-dev-plan", "plan approve"];

    [Fact]
    [Trait("Requirement", "skill-status:FR-3")]
    public void CliCalls_StatusSkill_CallOnlyReadingCommands()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(StatusSkillName);

        // Act
        var commands = RepositorySkills.ExtractCliCalls(content).Select(RepositorySkills.GetCliCommand).ToList();

        // Assert
        commands.Should().NotBeEmpty("the CLI calls table must list the calls of the skill");
        commands.Should().OnlyContain(command => ReadingCommands.Contains(command),
            "shade-kit-status moves no phase and writes nothing");
    }

    [Fact]
    [Trait("Requirement", "skill-status:FR-3")]
    public void CliCalls_StatusSkill_NameStatusCommand()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(StatusSkillName);

        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().Contain("shade-kit status --json");
    }

    [Fact]
    [Trait("Requirement", "skill-new:FR-2")]
    public void CliCalls_NewSkill_ListActiveFeatures()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-new");

        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().Contain("shade-kit feature list --active --json",
            "shade-kit-new warns about the other active features before it creates one");
    }

    [Fact]
    [Trait("Requirement", "skill-research:FR-3")]
    public void CliCalls_ResearchSkill_CallOnlyStatusPhaseEnterSpecAndStepDoneResearch()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(ResearchSkillName);

        // Act
        var commands = RepositorySkills.ExtractCliCalls(content).Select(RepositorySkills.GetCliCommand).ToList();

        // Assert
        commands.Should().NotBeEmpty("the CLI calls table must list the calls of the skill");
        commands.Should().OnlyContain(command => ResearchCommands.Contains(command),
            "shade-kit-research changes the workflow state only by entering spec and recording the research step");
    }

    [Fact]
    [Trait("Requirement", "skill-research:FR-3")]
    public void CliCalls_ResearchSkill_NamePhaseEnterSpecAndStepDoneResearch()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(ResearchSkillName);

        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().Contain("shade-kit phase enter spec --json");
        calls.Should().Contain("shade-kit step done research --json");
        calls.Should().NotContain("shade-kit feature current --json",
            "status --json resolves the current feature itself (spec skill-research FR-3)");
    }

    [Theory]
    [Trait("Requirement", "skill-research:FR-3")]
    [Trait("Requirement", "skill-refine:FR-3")]
    [Trait("Requirement", "skill-create-spec:FR-3")]
    [Trait("Requirement", "skill-diagnose-bug:FR-3")]
    [Trait("Requirement", "skill-plan:FR-3")]
    [InlineData(ResearchSkillName)]
    [InlineData(RefineSkillName)]
    [InlineData(SpecSkillName)]
    [InlineData(DiagnoseBugSkillName)]
    [InlineData(PlanSkillName)]
    public void CliCalls_FinishedStepSkill_TextAndTableNameTheSameCommands(string skillName)
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(skillName);
        var table = RepositorySkills.ExtractSection(content, "CLI calls");
        table.Should().NotBeNullOrEmpty("the skill has a CLI calls section");
        var text = content.Replace(table, string.Empty, StringComparison.Ordinal);

        // Act
        var tableCommands = RepositorySkills.ExtractCliCalls(content).Select(RepositorySkills.GetCliCommand)
            .Distinct().ToList();
        var textCommands = JsonCallRegex().Matches(text)
            .Select(match => RepositorySkills.GetCliCommand(match.Groups["call"].Value))
            .Distinct().ToList();

        // Assert
        textCommands.Should().BeEquivalentTo(tableCommands,
            "every --json call the steps make is in the CLI calls table, and every call in the table is made in the steps");
    }

    [Fact]
    [Trait("Requirement", "skill-refine:FR-3")]
    public void CliCalls_RefineSkill_CallOnlyStatusFeatureListAndStepDoneRefine()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(RefineSkillName);

        // Act
        var commands = RepositorySkills.ExtractCliCalls(content).Select(RepositorySkills.GetCliCommand).ToList();

        // Assert
        commands.Should().NotBeEmpty("the CLI calls table must list the calls of the skill");
        commands.Should().OnlyContain(command => RefineCommands.Contains(command),
            "shade-kit-refine changes the workflow state only by recording the refine step");
    }

    [Fact]
    [Trait("Requirement", "skill-refine:FR-3")]
    public void CliCalls_RefineSkill_NameStepDoneRefineAndNoPhaseCall()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(RefineSkillName);

        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().Contain("shade-kit step done refine --json");
        calls.Should().NotContain(call => call.StartsWith("shade-kit phase enter", StringComparison.Ordinal),
            "Refine runs in phase spec only and never moves the phase (spec skill-refine FR-5)");
        calls.Should().NotContain("shade-kit feature current --json",
            "status --json resolves the current feature itself (spec skill-refine FR-3)");
    }

    [Fact]
    [Trait("Requirement", "skill-create-spec:FR-3")]
    public void CliCalls_SpecSkill_CallOnlyStatusFeatureListAndStepDoneCreateSpec()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(SpecSkillName);

        // Act
        var commands = RepositorySkills.ExtractCliCalls(content).Select(RepositorySkills.GetCliCommand).ToList();

        // Assert
        commands.Should().NotBeEmpty("the CLI calls table must list the calls of the skill");
        commands.Should().OnlyContain(command => SpecCommands.Contains(command),
            "shade-kit-spec changes the workflow state only by recording the create-spec step");
    }

    [Fact]
    [Trait("Requirement", "skill-create-spec:FR-3")]
    public void CliCalls_SpecSkill_NameStepDoneCreateSpecAndNoPhaseCall()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(SpecSkillName);

        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().Contain("shade-kit step done create-spec --json");
        calls.Should().NotContain(call => call.StartsWith("shade-kit phase enter", StringComparison.Ordinal),
            "Create Spec runs in phase spec only and never moves the phase (spec skill-create-spec FR-5)");
        calls.Should().NotContain("shade-kit feature current --json",
            "status --json resolves the current feature itself (spec skill-create-spec FR-3)");
    }

    [Fact]
    [Trait("Requirement", "skill-diagnose-bug:FR-3")]
    public void CliCalls_DiagnoseBugSkill_CallOnlyStatusPhaseEnterSpecAndStepDoneDiagnoseBug()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(DiagnoseBugSkillName);

        // Act
        var commands = RepositorySkills.ExtractCliCalls(content).Select(RepositorySkills.GetCliCommand).ToList();

        // Assert
        commands.Should().NotBeEmpty("the CLI calls table must list the calls of the skill");
        commands.Should().OnlyContain(command => DiagnoseBugCommands.Contains(command),
            "shade-kit-diagnose-bug changes the workflow state only by entering spec and recording its step");
    }

    [Fact]
    [Trait("Requirement", "skill-diagnose-bug:FR-3")]
    public void CliCalls_DiagnoseBugSkill_NamePhaseEnterSpecAndStepDoneDiagnoseBug()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(DiagnoseBugSkillName);

        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().Contain("shade-kit phase enter spec --json");
        calls.Should().Contain("shade-kit step done diagnose-bug --json");
        calls.Should().NotContain("shade-kit feature current --json",
            "status --json resolves the current feature itself (spec skill-diagnose-bug FR-3)");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-3")]
    public void CliCalls_PlanSkill_CallOnlyStatusPhaseEnterImplementStepDoneAndPlanApprove()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(PlanSkillName);

        // Act
        var commands = RepositorySkills.ExtractCliCalls(content).Select(RepositorySkills.GetCliCommand).ToList();

        // Assert
        commands.Should().NotBeEmpty("the CLI calls table must list the calls of the skill");
        commands.Should().OnlyContain(command => PlanCommands.Contains(command),
            "shade-kit-plan changes the workflow state only by entering implement, recording its step, and approving the plan");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-3")]
    public void CliCalls_PlanSkill_NamePhaseEnterImplementStepDoneAndPlanApprove()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(PlanSkillName);

        // Act
        var calls = RepositorySkills.ExtractCliCalls(content);

        // Assert
        calls.Should().Contain("shade-kit phase enter implement --json");
        calls.Should().Contain("shade-kit step done create-dev-plan --json");
        calls.Should().Contain("shade-kit plan approve --json");
        calls.Should().NotContain("shade-kit feature current --json",
            "status --json resolves the current feature itself (spec skill-plan FR-3)");
    }

    // A code span with a shade-kit call that the agent makes itself: it carries --json.
    [GeneratedRegex("`(?<call>shade-kit [^`]*--json[^`]*)`")]
    private static partial Regex JsonCallRegex();
}
