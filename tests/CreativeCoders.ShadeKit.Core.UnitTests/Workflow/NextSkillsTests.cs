using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class NextSkillsTests
{
    private const string FeatureId = "2026-12-03-001-csv-export";

    private static readonly string[] FeatureSteps =
        ["research", "refine", "create-spec", "create-dev-plan", "implement-dev-plan"];

    private static readonly string[] BugfixSteps = ["diagnose-bug", "create-spec", "create-dev-plan", "implement-dev-plan"];

    private static readonly string[] FeatureSpecSteps = ["research", "refine", "create-spec"];

    private static readonly string[] BugfixSpecSteps = ["diagnose-bug", "create-spec"];

    private static readonly string[] Phases = ["new", "spec", "implement", "done"];

    private static readonly string[] Kinds = ["step", "gate", "plan-approval"];

    public static TheoryData<string, string, string[], bool> AllStates { get; } = CreateAllStates();

    public static TheoryData<string, string, string[], bool, NextSkill[]> TableRows { get; } = new()
    {
        // Row 'new': the first step of 'spec' in profile order, no alternatives.
        { "feature", "new", [], false, [Recommended("shade-kit-research", "step", "research")] },
        { "bugfix", "new", [], false, [Recommended("shade-kit-diagnose-bug", "step", "diagnose-bug")] },

        // Row 'spec, a step of spec not done': the first such step, then the done steps of 'spec'.
        { "feature", "spec", [], false, [Recommended("shade-kit-research", "step", "research")] },
        {
            "feature", "spec", ["research"], false,
            [Recommended("shade-kit-refine", "step", "refine"), Alternative("shade-kit-research", "research")]
        },
        {
            "feature", "spec", ["refine"], false,
            [Recommended("shade-kit-research", "step", "research"), Alternative("shade-kit-refine", "refine")]
        },
        {
            "feature", "spec", ["refine", "research"], false,
            [
                Recommended("shade-kit-spec", "step", "create-spec"), Alternative("shade-kit-research", "research"),
                Alternative("shade-kit-refine", "refine")
            ]
        },
        {
            "feature", "spec", ["create-spec", "research"], false,
            [
                Recommended("shade-kit-refine", "step", "refine"), Alternative("shade-kit-research", "research"),
                Alternative("shade-kit-spec", "create-spec")
            ]
        },
        { "bugfix", "spec", [], false, [Recommended("shade-kit-diagnose-bug", "step", "diagnose-bug")] },
        {
            "bugfix", "spec", ["diagnose-bug"], false,
            [Recommended("shade-kit-spec", "step", "create-spec"), Alternative("shade-kit-diagnose-bug", "diagnose-bug")]
        },
        {
            "bugfix", "spec", ["create-spec"], false,
            [Recommended("shade-kit-diagnose-bug", "step", "diagnose-bug"), Alternative("shade-kit-spec", "create-spec")]
        },

        // Row 'spec, all steps of spec done': the plan gate, then the steps of 'spec'.
        {
            "feature", "spec", ["create-spec", "refine", "research"], false,
            [
                Recommended("shade-kit-plan", "gate", null), Alternative("shade-kit-research", "research"),
                Alternative("shade-kit-refine", "refine"), Alternative("shade-kit-spec", "create-spec")
            ]
        },
        {
            "bugfix", "spec", ["create-spec", "diagnose-bug"], false,
            [
                Recommended("shade-kit-plan", "gate", null), Alternative("shade-kit-diagnose-bug", "diagnose-bug"),
                Alternative("shade-kit-spec", "create-spec")
            ]
        },

        // Row 'implement, create-dev-plan not done': the plan step, no alternatives, also when approved by hand.
        {
            "feature", "implement", ["research", "refine", "create-spec"], false,
            [Recommended("shade-kit-plan", "step", "create-dev-plan")]
        },
        {
            "feature", "implement", ["research", "refine", "create-spec"], true,
            [Recommended("shade-kit-plan", "step", "create-dev-plan")]
        },
        { "bugfix", "implement", ["diagnose-bug", "create-spec"], false, [Recommended("shade-kit-plan", "step", "create-dev-plan")] },
        { "bugfix", "implement", ["diagnose-bug", "create-spec"], true, [Recommended("shade-kit-plan", "step", "create-dev-plan")] },

        // Row 'implement, plan not approved': the plan approval, no alternatives.
        {
            "feature", "implement", ["research", "refine", "create-spec", "create-dev-plan"], false,
            [Recommended("shade-kit-plan", "plan-approval", null)]
        },
        {
            "bugfix", "implement", ["diagnose-bug", "create-spec", "create-dev-plan"], false,
            [Recommended("shade-kit-plan", "plan-approval", null)]
        },

        // Row 'implement, approved, implement-dev-plan not done': the implement step, then the plan step.
        {
            "feature", "implement", ["research", "refine", "create-spec", "create-dev-plan"], true,
            [
                Recommended("shade-kit-implement", "step", "implement-dev-plan"),
                Alternative("shade-kit-plan", "create-dev-plan")
            ]
        },
        {
            "bugfix", "implement", ["diagnose-bug", "create-spec", "create-dev-plan"], true,
            [
                Recommended("shade-kit-implement", "step", "implement-dev-plan"),
                Alternative("shade-kit-plan", "create-dev-plan")
            ]
        },

        // Row 'implement, implement-dev-plan done': the done gate, then the steps of 'implement' in profile order (C-1).
        {
            "feature", "implement", ["research", "refine", "create-spec", "create-dev-plan", "implement-dev-plan"], true,
            [
                Recommended("shade-kit-done", "gate", null), Alternative("shade-kit-plan", "create-dev-plan"),
                Alternative("shade-kit-implement", "implement-dev-plan")
            ]
        },
        {
            "bugfix", "implement", ["diagnose-bug", "create-spec", "implement-dev-plan", "create-dev-plan"], true,
            [
                Recommended("shade-kit-done", "gate", null), Alternative("shade-kit-plan", "create-dev-plan"),
                Alternative("shade-kit-implement", "implement-dev-plan")
            ]
        },

        // Row 'done': no entries.
        { "feature", "done", ["research", "refine", "create-spec", "create-dev-plan", "implement-dev-plan"], true, [] },
        { "bugfix", "done", ["diagnose-bug", "create-spec", "create-dev-plan", "implement-dev-plan"], true, [] }
    };

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-52")]
    [MemberData(nameof(AllStates))]
    public void For_AnyState_FirstMatchingRowWinsWithOneRecommendationAndUniqueSkills(string profile, string phase,
        string[] completedSteps, bool planApproved)
    {
        // Arrange
        var state = new FeatureState(FeatureId, profile, phase, completedSteps, planApproved);

        // Act
        var next = NextSkills.For(state);

        // Assert
        if (phase == "done")
        {
            next.Should().BeEmpty();

            return;
        }

        next.Should().ContainSingle(entry => entry.Recommended);
        next[0].Should().Be(ExpectedRecommendation(profile, phase, completedSteps, planApproved));
        next.Select(entry => entry.Skill).Should().OnlyHaveUniqueItems();
        next.Should().AllSatisfy(entry =>
        {
            entry.Kind.Should().BeOneOf(Kinds);
            (entry.Step is not null).Should().Be(entry.Kind == "step");
        });
        next.Skip(1).Should().AllSatisfy(entry => entry.Kind.Should().Be("step"));
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:AC-18")]
    [MemberData(nameof(TableRows))]
    public void For_EachTableRowAndProfile_MatchesSpecifiedEntries(string profile, string phase,
        string[] completedSteps, bool planApproved, NextSkill[] expected)
    {
        // Arrange
        var state = new FeatureState(FeatureId, profile, phase, completedSteps, planApproved);

        // Act
        var next = NextSkills.For(state);

        // Assert
        next.Should().Equal(expected);
    }

    private static NextSkill Recommended(string skill, string kind, string? step)
    {
        return new NextSkill(skill, kind, step, Recommended: true);
    }

    private static NextSkill Alternative(string skill, string step)
    {
        return new NextSkill(skill, "step", step, Recommended: false);
    }

    // The recommended entry of the FR-52 table, with the rows checked from top to bottom (G-3).
    private static NextSkill ExpectedRecommendation(string profile, string phase, string[] completedSteps,
        bool planApproved)
    {
        var specSteps = profile == "feature" ? FeatureSpecSteps : BugfixSpecSteps;

        if (phase == "new")
        {
            return Recommended(SkillOf(specSteps[0]), "step", specSteps[0]);
        }

        if (phase == "spec")
        {
            var firstOpen = specSteps.FirstOrDefault(step => !completedSteps.Contains(step));

            return firstOpen is not null
                ? Recommended(SkillOf(firstOpen), "step", firstOpen)
                : Recommended("shade-kit-plan", "gate", null);
        }

        if (!completedSteps.Contains("create-dev-plan"))
        {
            return Recommended("shade-kit-plan", "step", "create-dev-plan");
        }

        if (!planApproved)
        {
            return Recommended("shade-kit-plan", "plan-approval", null);
        }

        return completedSteps.Contains("implement-dev-plan")
            ? Recommended("shade-kit-done", "gate", null)
            : Recommended("shade-kit-implement", "step", "implement-dev-plan");
    }

    private static string SkillOf(string step)
    {
        return step switch
        {
            "research" => "shade-kit-research",
            "refine" => "shade-kit-refine",
            "diagnose-bug" => "shade-kit-diagnose-bug",
            "create-spec" => "shade-kit-spec",
            _ => throw new ArgumentOutOfRangeException(nameof(step), step, "Not a step of phase 'spec'.")
        };
    }

    // Every profile × phase × subset of the profile's steps × plan approval.
    private static TheoryData<string, string, string[], bool> CreateAllStates()
    {
        var data = new TheoryData<string, string, string[], bool>();

        foreach (var (profile, steps) in new[] { ("feature", FeatureSteps), ("bugfix", BugfixSteps) })
        {
            for (var mask = 0; mask < 1 << steps.Length; mask++)
            {
                var completedSteps = steps.Where((_, index) => (mask & (1 << index)) != 0).ToArray();

                foreach (var phase in Phases)
                {
                    data.Add(profile, phase, completedSteps, false);
                    data.Add(profile, phase, completedSteps, true);
                }
            }
        }

        return data;
    }
}
