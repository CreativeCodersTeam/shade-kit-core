using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class WorkflowDefinitionTests
{
    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-21")]
    public void StepsOf_Profile_ReturnsStepsWithPhaseInProfileOrder()
    {
        // Arrange
        WorkflowStep[] expectedFeatureSteps =
        [
            new WorkflowStep("research", "spec", "shade-kit-research"),
            new WorkflowStep("refine", "spec", "shade-kit-refine"),
            new WorkflowStep("create-spec", "spec", "shade-kit-spec"),
            new WorkflowStep("create-dev-plan", "implement", "shade-kit-plan"),
            new WorkflowStep("implement-dev-plan", "implement", "shade-kit-implement")
        ];
        WorkflowStep[] expectedBugfixSteps =
        [
            new WorkflowStep("diagnose-bug", "spec", "shade-kit-diagnose-bug"),
            new WorkflowStep("create-spec", "spec", "shade-kit-spec"),
            new WorkflowStep("create-dev-plan", "implement", "shade-kit-plan"),
            new WorkflowStep("implement-dev-plan", "implement", "shade-kit-implement")
        ];

        // Act
        var featureSteps = WorkflowDefinition.StepsOf("feature");
        var bugfixSteps = WorkflowDefinition.StepsOf("bugfix");

        // Assert
        featureSteps.Should().Equal(expectedFeatureSteps);
        bugfixSteps.Should().Equal(expectedBugfixSteps);
        featureSteps.Concat(bugfixSteps).Should().NotContain(step => step.Phase == "new" || step.Phase == "done");
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("")]
    [InlineData("Feature")]
    [InlineData(null)]
    public void StepsOf_UnknownProfile_ThrowsArgumentException(string? unknownProfile)
    {
        // Arrange — the profile is given by the theory data

        // Act
        var act = () => WorkflowDefinition.StepsOf(unknownProfile!);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("profile");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-23")]
    [InlineData("research", "research.md")]
    [InlineData("refine", null)]
    [InlineData("diagnose-bug", "diagnosis.md")]
    [InlineData("create-spec", "spec.md")]
    [InlineData("create-dev-plan", "plan.md")]
    [InlineData("implement-dev-plan", "verification.md")]
    public void ArtifactOf_Step_ReturnsSpecifiedFileNameOrNull(string step, string? expectedArtifact)
    {
        // Arrange — the step is given by the theory data

        // Act
        var artifact = WorkflowDefinition.ArtifactOf(step);

        // Assert
        artifact.Should().Be(expectedArtifact);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("")]
    [InlineData("Research")]
    [InlineData(" research")]
    [InlineData(null)]
    public void ArtifactOf_UnknownStep_ThrowsArgumentException(string? unknownStep)
    {
        // Arrange — the step is given by the theory data

        // Act
        var act = () => WorkflowDefinition.ArtifactOf(unknownStep!);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("step");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-41")]
    [InlineData("new", "spec")]
    [InlineData("spec", "implement")]
    [InlineData("implement", "done")]
    [InlineData("done", null)]
    public void NextPhase_Phase_ReturnsFollowingPhaseOrNull(string phase, string? expectedNextPhase)
    {
        // Arrange — the phase is given by the theory data

        // Act
        var nextPhase = WorkflowDefinition.NextPhase(phase);

        // Assert
        nextPhase.Should().Be(expectedNextPhase);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("")]
    [InlineData("Spec")]
    [InlineData(null)]
    public void NextPhase_UnknownPhase_ThrowsArgumentException(string? unknownPhase)
    {
        // Arrange — the phase is given by the theory data

        // Act
        var act = () => WorkflowDefinition.NextPhase(unknownPhase!);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("phase");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-53")]
    [InlineData("research", "shade-kit-research")]
    [InlineData("refine", "shade-kit-refine")]
    [InlineData("diagnose-bug", "shade-kit-diagnose-bug")]
    [InlineData("create-spec", "shade-kit-spec")]
    [InlineData("create-dev-plan", "shade-kit-plan")]
    [InlineData("implement-dev-plan", "shade-kit-implement")]
    public void SkillOf_Step_ReturnsSpecifiedSkill(string step, string expectedSkill)
    {
        // Arrange — the step is given by the theory data

        // Act
        var skill = WorkflowDefinition.SkillOf(step);

        // Assert
        skill.Should().Be(expectedSkill);
        WorkflowDefinition.PlanSkill.Should().Be("shade-kit-plan");
        WorkflowDefinition.DoneSkill.Should().Be("shade-kit-done");
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("")]
    [InlineData("Research")]
    [InlineData(" research")]
    [InlineData(null)]
    public void SkillOf_UnknownStep_ThrowsArgumentException(string? unknownStep)
    {
        // Arrange — the step is given by the theory data

        // Act
        var act = () => WorkflowDefinition.SkillOf(unknownStep!);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("step");
    }

    [Theory]
    [InlineData("research", true, false, false)]
    [InlineData("refine", true, false, false)]
    [InlineData("diagnose-bug", true, false, false)]
    [InlineData("create-spec", true, false, false)]
    [InlineData("create-dev-plan", true, false, false)]
    [InlineData("implement-dev-plan", true, false, false)]
    [InlineData("new", false, true, false)]
    [InlineData("spec", false, true, true)]
    [InlineData("implement", false, true, true)]
    [InlineData("done", false, true, true)]
    [InlineData("feature", false, false, false)]
    [InlineData("Research", false, false, false)]
    [InlineData("SPEC", false, false, false)]
    [InlineData(" spec", false, false, false)]
    [InlineData("", false, false, false)]
    [InlineData(null, false, false, false)]
    public void IsStepIdIsPhaseIsEnterablePhase_Value_MatchSpecifiedSets(string? value, bool expectedIsStepId,
        bool expectedIsPhase, bool expectedIsEnterablePhase)
    {
        // Arrange — the value is given by the theory data

        // Act
        var isStepId = WorkflowDefinition.IsStepId(value);
        var isPhase = WorkflowDefinition.IsPhase(value);
        var isEnterablePhase = WorkflowDefinition.IsEnterablePhase(value);

        // Assert
        isStepId.Should().Be(expectedIsStepId);
        isPhase.Should().Be(expectedIsPhase);
        isEnterablePhase.Should().Be(expectedIsEnterablePhase);
    }

    [Theory]
    [InlineData("feature", true)]
    [InlineData("bugfix", true)]
    [InlineData("Feature", false)]
    [InlineData("spec", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsProfile_Value_MatchesSpecifiedSet(string? value, bool expectedIsProfile)
    {
        // Arrange — the value is given by the theory data

        // Act
        var isProfile = WorkflowDefinition.IsProfile(value);

        // Assert
        isProfile.Should().Be(expectedIsProfile);
    }

    [Theory]
    [InlineData("feature")]
    [InlineData("bugfix")]
    public void StepsOf_Profile_ReturnsStepsWhoseSkillMatchesSkillOf(string profile)
    {
        // Arrange — the profile is given by the theory data

        // Act
        var steps = WorkflowDefinition.StepsOf(profile);

        // Assert
        steps.Should().AllSatisfy(step => step.Skill.Should().Be(WorkflowDefinition.SkillOf(step.Step)));
    }

    [Fact]
    public void StepsOf_ResultCastToList_CannotBeChanged()
    {
        // Arrange
        var steps = WorkflowDefinition.StepsOf("feature");

        // Act
        var act = () => ((IList<WorkflowStep>)steps)[0] = new WorkflowStep("x", "y", "z");

        // Assert
        act.Should().Throw<NotSupportedException>();
        WorkflowDefinition.StepsOf("feature")[0].Step.Should().Be("research");
    }

    [Fact]
    public void StepIdsPhasesProfiles_ResultCastToList_CannotBeChanged()
    {
        // Arrange
        var lists = new[] { WorkflowDefinition.StepIds, WorkflowDefinition.Phases, WorkflowDefinition.Profiles };

        // Act
        var acts = lists.Select(list => (Action)(() => ((IList<string>)list)[0] = "changed")).ToList();

        // Assert
        acts.Should().AllSatisfy(act => act.Should().Throw<NotSupportedException>());
    }

    [Fact]
    public void StepIdsPhasesProfiles_Get_ReturnSpecifiedValuesInOrder()
    {
        // Arrange — the expected values are spec §3 Terms

        // Act
        var stepIds = WorkflowDefinition.StepIds;
        var phases = WorkflowDefinition.Phases;
        var profiles = WorkflowDefinition.Profiles;

        // Assert
        stepIds.Should().Equal("research", "refine", "diagnose-bug", "create-spec", "create-dev-plan",
            "implement-dev-plan");
        phases.Should().Equal("new", "spec", "implement", "done");
        profiles.Should().Equal("feature", "bugfix");
    }
}
