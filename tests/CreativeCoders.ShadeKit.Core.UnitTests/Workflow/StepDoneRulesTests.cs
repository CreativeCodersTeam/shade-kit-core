using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class StepDoneRulesTests
{
    private const string FeatureId = "2026-12-02-001-csv-export";

    private static readonly string[] AllStepIds =
        ["research", "refine", "diagnose-bug", "create-spec", "create-dev-plan", "implement-dev-plan"];

    public static TheoryData<string, string, string> StepsNotInCurrentPhaseOfProfile { get; } = CreateNotAllowed();

    public static TheoryData<string, string, string, string> StepsWithArtifact { get; } = new()
    {
        { "feature", "spec", "research", "research.md" },
        { "bugfix", "spec", "diagnose-bug", "diagnosis.md" },
        { "feature", "spec", "create-spec", "spec.md" },
        { "bugfix", "spec", "create-spec", "spec.md" },
        { "feature", "implement", "create-dev-plan", "plan.md" },
        { "bugfix", "implement", "implement-dev-plan", "verification.md" },
        { "feature", "implement", "implement-dev-plan", "verification.md" }
    };

    public static TheoryData<string, string, string, string[], string> RepeatedStepsWithArtifact { get; } = new()
    {
        { "feature", "spec", "research", ["research"], "research.md" },
        { "bugfix", "spec", "create-spec", ["diagnose-bug", "create-spec"], "spec.md" },
        { "feature", "implement", "create-dev-plan", ["create-spec", "create-dev-plan"], "plan.md" }
    };

    public static TheoryData<string, string, string, bool, string> SeveralFailingChecks { get; } = new()
    {
        // FR-21 and FR-22 and FR-23 fail: the step is not a step of phase 'spec'.
        { "feature", "spec", "implement-dev-plan", false, ShadeKitCodes.StepNotAllowed },
        // FR-21 and FR-23 fail: the step is not a step of the 'bugfix' profile.
        { "bugfix", "spec", "research", true, ShadeKitCodes.StepNotAllowed },
        // FR-21 and FR-23 fail: phase 'done' has no steps.
        { "feature", "done", "create-spec", true, ShadeKitCodes.StepNotAllowed },
        // FR-22 and FR-23 fail.
        { "feature", "implement", "implement-dev-plan", false, ShadeKitCodes.PlanNotApproved },
        { "bugfix", "implement", "implement-dev-plan", false, ShadeKitCodes.PlanNotApproved }
    };

    public static TheoryData<string, string, string, string[], bool, string[]> AllowedSteps { get; } = new()
    {
        { "feature", "spec", "research", [], false, ["research"] },
        { "feature", "spec", "refine", ["research"], false, ["research", "refine"] },
        { "feature", "spec", "create-spec", ["refine"], false, ["refine", "create-spec"] },
        { "bugfix", "spec", "diagnose-bug", [], false, ["diagnose-bug"] },
        { "bugfix", "spec", "create-spec", ["diagnose-bug"], false, ["diagnose-bug", "create-spec"] },
        { "feature", "implement", "create-dev-plan", ["create-spec"], false, ["create-spec", "create-dev-plan"] },
        {
            "feature", "implement", "implement-dev-plan", ["create-spec", "create-dev-plan"], true,
            ["create-spec", "create-dev-plan", "implement-dev-plan"]
        },
        // A repeat keeps the position of the first completion.
        { "feature", "spec", "research", ["research", "refine"], false, ["research", "refine"] },
        { "feature", "spec", "refine", ["research", "refine", "create-spec"], false, ["research", "refine", "create-spec"] },
        { "bugfix", "spec", "diagnose-bug", ["diagnose-bug", "create-spec"], false, ["diagnose-bug", "create-spec"] },
        {
            "bugfix", "implement", "implement-dev-plan",
            ["diagnose-bug", "create-spec", "implement-dev-plan", "create-dev-plan"], true,
            ["diagnose-bug", "create-spec", "implement-dev-plan", "create-dev-plan"]
        }
    };

    public static TheoryData<string, string[], bool, string[], string[], string[]> PlanResets { get; } = new()
    {
        // Approved only: the approval is reset, no step is removed.
        {
            "feature", ["research", "create-spec", "create-dev-plan"], true,
            ["research", "create-spec", "create-dev-plan"], [], ["plan approval"]
        },
        // Approved and implemented: the approval is reset and implement-dev-plan is removed.
        {
            "feature", ["research", "create-spec", "create-dev-plan", "implement-dev-plan"], true,
            ["research", "create-spec", "create-dev-plan"], ["implement-dev-plan"],
            ["plan approval", "'implement-dev-plan'"]
        },
        {
            "bugfix", ["diagnose-bug", "create-spec", "create-dev-plan", "implement-dev-plan"], true,
            ["diagnose-bug", "create-spec", "create-dev-plan"], ["implement-dev-plan"],
            ["plan approval", "'implement-dev-plan'"]
        },
        // Implemented without approval: implement-dev-plan is removed.
        {
            "feature", ["create-spec", "implement-dev-plan", "create-dev-plan"], false,
            ["create-spec", "create-dev-plan"], ["implement-dev-plan"], ["'implement-dev-plan'"]
        },
        // Approved before create-dev-plan was recorded: the step is added and the approval is reset.
        {
            "bugfix", ["create-spec"], true,
            ["create-spec", "create-dev-plan"], [], ["plan approval"]
        }
    };

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-21")]
    [MemberData(nameof(StepsNotInCurrentPhaseOfProfile))]
    public void StepDone_StepNotInCurrentPhaseOfProfile_FailsWithStepNotAllowed(string profile, string phase,
        string step)
    {
        // Arrange: the plan is approved and every artifact is present, so only FR-21 can refuse the call.
        var state = new FeatureState(FeatureId, profile, phase, [], PlanApproved: true);

        // Act
        var outcome = WorkflowRules.StepDone(state, step, _ => true);

        // Assert
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.StepNotAllowed);
        outcome.Error.Message.Should().Contain($"'{step}'").And.Contain($"'{phase}'");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-22")]
    [InlineData("feature")]
    [InlineData("bugfix")]
    public void StepDone_ImplementDevPlanWithoutApproval_FailsWithPlanNotApproved(string profile)
    {
        // Arrange: verification.md is present, so only FR-22 can refuse the call.
        var state = new FeatureState(FeatureId, profile, "implement", ["create-spec", "create-dev-plan"],
            PlanApproved: false);

        // Act
        var outcome = WorkflowRules.StepDone(state, "implement-dev-plan", _ => true);

        // Assert
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.PlanNotApproved);
        outcome.Error.Message.Should().Contain($"'{FeatureId}'");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-23")]
    [MemberData(nameof(StepsWithArtifact))]
    public void StepDone_ArtifactNotPresent_FailsWithArtifactMissingNamingPath(string profile, string phase,
        string step, string artifact)
    {
        // Arrange
        var state = new FeatureState(FeatureId, profile, phase, [], PlanApproved: true);
        var askedFileNames = new List<string>();

        // Act
        var outcome = WorkflowRules.StepDone(state, step, fileName =>
        {
            askedFileNames.Add(fileName);
            return false;
        });

        // Assert
        askedFileNames.Should().Equal(artifact);
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.ArtifactMissing);
        outcome.Error.Message.Should().Contain($".shadekit/features/{FeatureId}/{artifact}");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-23")]
    [MemberData(nameof(RepeatedStepsWithArtifact))]
    public void StepDone_RepeatedStepArtifactNotPresent_FailsWithArtifactMissing(string profile, string phase,
        string step, string[] completedSteps, string artifact)
    {
        // Arrange: the step is completed already; a repeat checks its artifact again.
        var state = new FeatureState(FeatureId, profile, phase, completedSteps, PlanApproved: false);

        // Act
        var outcome = WorkflowRules.StepDone(state, step, _ => false);

        // Assert
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.ArtifactMissing);
        outcome.Error.Message.Should().Contain($".shadekit/features/{FeatureId}/{artifact}");
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-23")]
    public void StepDone_RefineWithoutArtifact_SucceedsWithoutAskingPredicate()
    {
        // Arrange
        var state = new FeatureState(FeatureId, "feature", "spec", [], PlanApproved: false);
        var predicateCalls = 0;

        // Act
        var outcome = WorkflowRules.StepDone(state, "refine", _ =>
        {
            predicateCalls++;
            return false;
        });

        // Assert
        predicateCalls.Should().Be(0);
        outcome.Error.Should().BeNull();
        outcome.Change.Should().NotBeNull();
        outcome.Change.NewState.CompletedSteps.Should().Equal("refine");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-24")]
    [MemberData(nameof(SeveralFailingChecks))]
    public void StepDone_SeveralChecksFail_ReportsFirstInSpecifiedOrder(string profile, string phase, string step,
        bool planApproved, string expectedCode)
    {
        // Arrange: no artifact is present, so FR-23 fails as well.
        var state = new FeatureState(FeatureId, profile, phase, [], planApproved);
        var predicateCalls = 0;

        // Act
        var outcome = WorkflowRules.StepDone(state, step, _ =>
        {
            predicateCalls++;
            return false;
        });

        // Assert
        predicateCalls.Should().Be(0);
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(expectedCode);
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-25")]
    [MemberData(nameof(AllowedSteps))]
    public void StepDone_Allowed_AddsStepOnceAndAppendsStepEntry(string profile, string phase, string step,
        string[] completedSteps, bool planApproved, string[] expectedCompletedSteps)
    {
        // Arrange
        var state = new FeatureState(FeatureId, profile, phase, completedSteps, planApproved);

        // Act
        var outcome = WorkflowRules.StepDone(state, step, _ => true);

        // Assert
        outcome.Error.Should().BeNull();
        outcome.Change.Should().NotBeNull();

        var newState = outcome.Change.NewState;
        newState.Id.Should().Be(FeatureId);
        newState.Profile.Should().Be(profile);
        newState.Phase.Should().Be(phase);
        newState.CompletedSteps.Should().Equal(expectedCompletedSteps);
        newState.PlanApproved.Should().Be(planApproved);

        outcome.Change.Entries.Should().Equal(new HistoryEntry(HistoryEntry.ActionStep, Step: step));
        outcome.Change.Warnings.Should().BeEmpty();
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-26")]
    [MemberData(nameof(PlanResets))]
    public void StepDone_CreateDevPlanAfterApprovalOrImplementation_ResetsApprovalWithWarning(string profile,
        string[] completedSteps, bool planApproved, string[] expectedCompletedSteps, string[] expectedRemovedSteps,
        string[] expectedWarningParts)
    {
        // Arrange
        var state = new FeatureState(FeatureId, profile, "implement", completedSteps, planApproved);

        // Act
        var outcome = WorkflowRules.StepDone(state, "create-dev-plan", _ => true);

        // Assert
        outcome.Error.Should().BeNull();
        outcome.Change.Should().NotBeNull();

        var newState = outcome.Change.NewState;
        newState.Phase.Should().Be("implement");
        newState.CompletedSteps.Should().Equal(expectedCompletedSteps);
        newState.PlanApproved.Should().BeFalse();

        var entries = outcome.Change.Entries;
        entries.Should().HaveCount(2);
        entries[0].Should().Be(new HistoryEntry(HistoryEntry.ActionStep, Step: "create-dev-plan"));
        entries[1].Action.Should().Be(HistoryEntry.ActionResetPlanApproval);
        entries[1].RemovedSteps.Should().NotBeNull().And.Equal(expectedRemovedSteps);

        var warning = outcome.Change.Warnings.Should().ContainSingle().Subject;
        warning.Code.Should().Be(ShadeKitCodes.PlanApprovalReset);
        warning.Message.Should().Contain($"'{FeatureId}'");

        foreach (var part in expectedWarningParts)
        {
            warning.Message.Should().Contain(part);
        }
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-26")]
    [InlineData("feature")]
    [InlineData("bugfix")]
    public void StepDone_CreateDevPlanFirstRecord_AppendsOnlyStepEntryWithoutWarning(string profile)
    {
        // Arrange: no approval and no implement-dev-plan.
        var state = new FeatureState(FeatureId, profile, "implement", ["create-spec"], PlanApproved: false);

        // Act
        var outcome = WorkflowRules.StepDone(state, "create-dev-plan", _ => true);

        // Assert
        outcome.Error.Should().BeNull();
        outcome.Change.Should().NotBeNull();
        outcome.Change.NewState.CompletedSteps.Should().Equal("create-spec", "create-dev-plan");
        outcome.Change.NewState.PlanApproved.Should().BeFalse();
        outcome.Change.Entries.Should().Equal(new HistoryEntry(HistoryEntry.ActionStep, Step: "create-dev-plan"));
        outcome.Change.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void StepDone_PlanReset_LeavesGivenStateUnchanged()
    {
        // Arrange
        string[] completedSteps = ["create-spec", "create-dev-plan", "implement-dev-plan"];
        var state = new FeatureState(FeatureId, "feature", "implement", completedSteps, PlanApproved: true);

        // Act
        WorkflowRules.StepDone(state, "create-dev-plan", _ => true);

        // Assert
        state.CompletedSteps.Should().Equal("create-spec", "create-dev-plan", "implement-dev-plan");
        state.PlanApproved.Should().BeTrue();
    }

    [Theory]
    [InlineData("review")]
    [InlineData("Research")]
    [InlineData("")]
    [InlineData(null)]
    public void StepDone_NotAStepId_ThrowsArgumentException(string? notAStep)
    {
        // Arrange
        var state = new FeatureState(FeatureId, "feature", "spec", [], PlanApproved: false);

        // Act
        var act = () => WorkflowRules.StepDone(state, notAStep!, _ => true);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("step");
    }

    [Fact]
    public void StepDone_NullState_ThrowsArgumentNullException()
    {
        // Act
        var act = () => WorkflowRules.StepDone(null!, "research", _ => true);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("state");
    }

    [Fact]
    public void StepDone_NullPredicate_ThrowsArgumentNullException()
    {
        // Arrange
        var state = new FeatureState(FeatureId, "feature", "spec", [], PlanApproved: false);

        // Act
        var act = () => WorkflowRules.StepDone(state, "research", null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("isArtifactPresent");
    }

    private static TheoryData<string, string, string> CreateNotAllowed()
    {
        var data = new TheoryData<string, string, string>();

        foreach (var profile in new[] { "feature", "bugfix" })
        {
            foreach (var phase in new[] { "new", "done" })
            {
                foreach (var step in AllStepIds)
                {
                    data.Add(profile, phase, step);
                }
            }
        }

        data.Add("bugfix", "spec", "research");
        data.Add("bugfix", "spec", "refine");
        data.Add("feature", "spec", "diagnose-bug");
        data.Add("feature", "implement", "research");
        data.Add("feature", "implement", "refine");
        data.Add("feature", "implement", "create-spec");
        data.Add("bugfix", "implement", "diagnose-bug");
        data.Add("bugfix", "implement", "create-spec");
        data.Add("bugfix", "implement", "research");
        data.Add("feature", "spec", "create-dev-plan");
        data.Add("feature", "spec", "implement-dev-plan");
        data.Add("bugfix", "spec", "create-dev-plan");
        data.Add("bugfix", "spec", "implement-dev-plan");

        return data;
    }
}
