using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class ApprovePlanRulesTests
{
    private const string FeatureId = "2026-12-02-001-csv-export";

    public static TheoryData<string, string, string[], string> SeveralFailingChecks { get; } = new()
    {
        // FR-30, FR-31, and FR-32 fail.
        { "feature", "new", [], ShadeKitCodes.WrongPhase },
        { "feature", "spec", ["research"], ShadeKitCodes.WrongPhase },
        { "bugfix", "spec", ["diagnose-bug", "create-spec"], ShadeKitCodes.WrongPhase },
        // FR-30 and FR-32 fail: create-dev-plan is completed, but the phase is not 'implement'.
        { "feature", "done", ["create-spec", "create-dev-plan", "implement-dev-plan"], ShadeKitCodes.WrongPhase },
        // FR-31 and FR-32 fail.
        { "feature", "implement", ["create-spec"], ShadeKitCodes.StepRequired },
        { "bugfix", "implement", ["diagnose-bug", "create-spec"], ShadeKitCodes.StepRequired }
    };

    public static TheoryData<string, string[], bool> AllowedApprovals { get; } = new()
    {
        { "feature", ["create-spec", "create-dev-plan"], false },
        { "bugfix", ["diagnose-bug", "create-spec", "create-dev-plan"], false },
        // An approved plan can be approved again (decision Q-5b).
        { "feature", ["research", "create-spec", "create-dev-plan"], true },
        { "feature", ["create-spec", "create-dev-plan", "implement-dev-plan"], true },
        { "bugfix", ["diagnose-bug", "create-spec", "create-dev-plan"], true },
        // implement-dev-plan completed without an approved plan: the step stays completed.
        { "feature", ["create-spec", "create-dev-plan", "implement-dev-plan"], false }
    };

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-30")]
    [InlineData("new")]
    [InlineData("spec")]
    [InlineData("done")]
    public void ApprovePlan_PhaseNotImplement_FailsWithWrongPhase(string phase)
    {
        // Arrange: create-dev-plan is completed and plan.md is present, so only FR-30 can refuse the call.
        var state = new FeatureState(FeatureId, "feature", phase, ["create-spec", "create-dev-plan"],
            PlanApproved: false);
        var predicateCalls = 0;

        // Act
        var outcome = WorkflowRules.ApprovePlan(state, _ =>
        {
            predicateCalls++;
            return true;
        });

        // Assert
        predicateCalls.Should().Be(0);
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.WrongPhase);
        outcome.Error.Message.Should().Contain($"'{phase}'").And.Contain("'implement'").And.Contain($"'{FeatureId}'");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-31")]
    [InlineData("feature", new[] { "create-spec" })]
    [InlineData("feature", new[] { "research", "refine", "create-spec" })]
    [InlineData("bugfix", new[] { "diagnose-bug", "create-spec" })]
    [InlineData("feature", new string[] { })]
    public void ApprovePlan_CreateDevPlanNotDone_FailsWithStepRequired(string profile, string[] completedSteps)
    {
        // Arrange: plan.md is present, so only FR-31 can refuse the call.
        var state = new FeatureState(FeatureId, profile, "implement", completedSteps, PlanApproved: false);
        var predicateCalls = 0;

        // Act
        var outcome = WorkflowRules.ApprovePlan(state, _ =>
        {
            predicateCalls++;
            return true;
        });

        // Assert
        predicateCalls.Should().Be(0);
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.StepRequired);
        outcome.Error.Message.Should().Contain("'create-dev-plan'").And.Contain($"'{FeatureId}'");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-32")]
    [InlineData("feature", new[] { "create-spec", "create-dev-plan" }, false)]
    [InlineData("feature", new[] { "create-spec", "create-dev-plan" }, true)]
    [InlineData("bugfix", new[] { "diagnose-bug", "create-spec", "create-dev-plan" }, false)]
    public void ApprovePlan_PlanFileNotPresent_FailsWithArtifactMissing(string profile, string[] completedSteps,
        bool planApproved)
    {
        // Arrange
        var state = new FeatureState(FeatureId, profile, "implement", completedSteps, planApproved);
        var askedFileNames = new List<string>();

        // Act
        var outcome = WorkflowRules.ApprovePlan(state, fileName =>
        {
            askedFileNames.Add(fileName);
            return false;
        });

        // Assert
        askedFileNames.Should().Equal("plan.md");
        outcome.Change.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.ArtifactMissing);
        outcome.Error.Message.Should().Contain($".shadekit/features/{FeatureId}/plan.md");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-33")]
    [MemberData(nameof(SeveralFailingChecks))]
    public void ApprovePlan_SeveralChecksFail_ReportsFirstInSpecifiedOrder(string profile, string phase,
        string[] completedSteps, string expectedCode)
    {
        // Arrange: plan.md is not present, so FR-32 fails as well.
        var state = new FeatureState(FeatureId, profile, phase, completedSteps, PlanApproved: false);
        var predicateCalls = 0;

        // Act
        var outcome = WorkflowRules.ApprovePlan(state, _ =>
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
    [Trait("Requirement", "cli-phase-commands:FR-34")]
    [MemberData(nameof(AllowedApprovals))]
    public void ApprovePlan_Allowed_SetsApprovedAndAppendsApprovePlanEntry(string profile, string[] completedSteps,
        bool planApproved)
    {
        // Arrange
        var state = new FeatureState(FeatureId, profile, "implement", completedSteps, planApproved);
        var askedFileNames = new List<string>();

        // Act
        var outcome = WorkflowRules.ApprovePlan(state, fileName =>
        {
            askedFileNames.Add(fileName);
            return true;
        });

        // Assert
        askedFileNames.Should().Equal("plan.md");
        outcome.Error.Should().BeNull();
        outcome.Change.Should().NotBeNull();

        var newState = outcome.Change.NewState;
        newState.Id.Should().Be(FeatureId);
        newState.Profile.Should().Be(profile);
        newState.Phase.Should().Be("implement");
        newState.CompletedSteps.Should().Equal(completedSteps);
        newState.PlanApproved.Should().BeTrue();

        outcome.Change.Entries.Should().Equal(new HistoryEntry(HistoryEntry.ActionApprovePlan));
        outcome.Change.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void ApprovePlan_StateNull_ThrowsArgumentNullException()
    {
        // Act
        var act = () => WorkflowRules.ApprovePlan(null!, _ => true);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("state");
    }

    [Fact]
    public void ApprovePlan_PredicateNull_ThrowsArgumentNullException()
    {
        // Arrange: the state would fail FR-30; the argument check comes first.
        var state = new FeatureState(FeatureId, "feature", "spec", [], PlanApproved: false);

        // Act
        var act = () => WorkflowRules.ApprovePlan(state, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("isArtifactPresent");
    }

    [Fact]
    public void ApprovePlan_PredicateThrows_PassesExceptionOn()
    {
        // Arrange
        var state = new FeatureState(FeatureId, "feature", "implement", ["create-spec", "create-dev-plan"],
            PlanApproved: false);
        var failure = new IOException("The disk is not ready.");

        // Act
        var act = () => WorkflowRules.ApprovePlan(state, _ => throw failure);

        // Assert
        act.Should().Throw<IOException>().Which.Should().BeSameAs(failure);
    }
}
