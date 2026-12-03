using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class EnterPhaseRulesTests
{
    private const string FeatureId = "2026-12-02-001-csv-export";

    private static readonly string[] AllFeatureSteps =
        ["research", "refine", "create-spec", "create-dev-plan", "implement-dev-plan"];

    private static readonly string[] AllBugfixSteps =
        ["diagnose-bug", "create-spec", "create-dev-plan", "implement-dev-plan"];

    public static TheoryData<string, string> NotNextPhases { get; } = new()
    {
        { "new", "implement" },
        { "new", "done" },
        { "spec", "spec" },
        { "spec", "done" },
        { "implement", "spec" },
        { "implement", "implement" },
        { "done", "spec" },
        { "done", "implement" },
        { "done", "done" }
    };

    public static TheoryData<string, string, string, string[], bool, string> MissingRequiredSteps { get; } = new()
    {
        { "feature", "spec", "implement", ["research", "refine"], false, "create-spec" },
        { "bugfix", "spec", "implement", ["diagnose-bug"], false, "create-spec" },
        { "feature", "implement", "done", ["research", "refine", "create-spec", "create-dev-plan"], true, "implement-dev-plan" },
        { "bugfix", "implement", "done", ["diagnose-bug", "create-spec", "create-dev-plan"], true, "implement-dev-plan" }
    };

    public static TheoryData<string, string, string, string[], bool, string> AllowedTransitions { get; } = new()
    {
        { "feature", "new", "spec", [], false, "enter" },
        { "feature", "spec", "implement", ["research", "refine", "create-spec"], false, "approve" },
        { "bugfix", "spec", "implement", ["diagnose-bug", "create-spec"], false, "approve" },
        { "feature", "implement", "done", AllFeatureSteps, true, "approve" },
        { "bugfix", "implement", "done", AllBugfixSteps, true, "approve" },
        { "feature", "implement", "done", ["research", "create-spec", "implement-dev-plan"], false, "approve" },
        { "feature", "spec", "implement", ["create-spec"], false, "approve" }
    };

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-41")]
    [MemberData(nameof(NotNextPhases))]
    public void EnterPhase_NotNextPhase_FailsWithPhaseTransitionInvalidNamingCurrentPhase(string currentPhase,
        string targetPhase)
    {
        // Arrange: every step is done and the plan is approved, so only the next-phase rule can refuse the call.
        var state = new FeatureState(FeatureId, "feature", currentPhase, AllFeatureSteps, PlanApproved: true);

        // Act
        var outcome = WorkflowRules.EnterPhase(state, targetPhase);

        // Assert
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.PhaseTransitionInvalid);
        outcome.Error.Message.Should().Contain($"phase '{currentPhase}'");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-42")]
    [MemberData(nameof(MissingRequiredSteps))]
    public void EnterPhase_RequiredStepMissing_FailsWithStepRequiredNamingStep(string profile, string currentPhase,
        string targetPhase, string[] completedSteps, bool planApproved, string requiredStep)
    {
        // Arrange
        var state = new FeatureState(FeatureId, profile, currentPhase, completedSteps, planApproved);

        // Act
        var outcome = WorkflowRules.EnterPhase(state, targetPhase);

        // Assert
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.StepRequired);
        outcome.Error.Message.Should().Contain($"'{requiredStep}'");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-43")]
    [InlineData("feature")]
    [InlineData("bugfix")]
    public void EnterPhase_SpecFromNew_SucceedsWithoutFurtherChecks(string profile)
    {
        // Arrange: no completed step and no approved plan.
        var state = new FeatureState(FeatureId, profile, "new", [], PlanApproved: false);

        // Act
        var outcome = WorkflowRules.EnterPhase(state, "spec");

        // Assert
        outcome.Error.Should().BeNull();
        outcome.Change.Should().NotBeNull();
        outcome.Change.NewState.Phase.Should().Be("spec");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-44")]
    [MemberData(nameof(AllowedTransitions))]
    public void EnterPhase_Allowed_SetsPhaseAndAddsEnterOrApproveEntry(string profile, string currentPhase,
        string targetPhase, string[] completedSteps, bool planApproved, string expectedAction)
    {
        // Arrange
        var state = new FeatureState(FeatureId, profile, currentPhase, completedSteps, planApproved);

        // Act
        var outcome = WorkflowRules.EnterPhase(state, targetPhase);

        // Assert
        outcome.Error.Should().BeNull();
        outcome.Change.Should().NotBeNull();

        var newState = outcome.Change.NewState;
        newState.Id.Should().Be(FeatureId);
        newState.Profile.Should().Be(profile);
        newState.Phase.Should().Be(targetPhase);
        newState.CompletedSteps.Should().Equal(completedSteps);
        newState.PlanApproved.Should().Be(planApproved);

        outcome.Change.Entries.Should().Equal(new HistoryEntry(expectedAction, From: currentPhase, To: targetPhase));
        outcome.Change.Warnings.Should().BeEmpty();
    }

    [Theory]
    [InlineData("new")]
    [InlineData("review")]
    [InlineData("Spec")]
    [InlineData("")]
    [InlineData(null)]
    public void EnterPhase_PhaseNotEnterable_ThrowsArgumentException(string? notEnterablePhase)
    {
        // Arrange
        var state = new FeatureState(FeatureId, "feature", "new", [], PlanApproved: false);

        // Act
        var act = () => WorkflowRules.EnterPhase(state, notEnterablePhase!);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("phase");
    }

    [Theory]
    [InlineData("new", "implement")]
    [InlineData("new", "done")]
    [InlineData("spec", "done")]
    public void EnterPhase_NotNextPhaseAndStepMissing_FailsWithPhaseTransitionInvalid(string currentPhase,
        string targetPhase)
    {
        // Arrange: the next-phase rule and the required-step rule both refuse the call; the next-phase rule wins.
        var state = new FeatureState(FeatureId, "feature", currentPhase, [], PlanApproved: false);

        // Act
        var outcome = WorkflowRules.EnterPhase(state, targetPhase);

        // Assert
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.PhaseTransitionInvalid);
    }

    [Fact]
    public void EnterPhase_NullState_ThrowsArgumentNullException()
    {
        // Act
        var act = () => WorkflowRules.EnterPhase(null!, "spec");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("state");
    }
}
