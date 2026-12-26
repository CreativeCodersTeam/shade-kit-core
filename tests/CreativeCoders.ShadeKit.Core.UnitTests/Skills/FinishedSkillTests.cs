using System.Text.RegularExpressions;
using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public partial class FinishedSkillTests
{
    // The banner that marks an unfinished skill (CLAUDE.md, section Skills): a block quote line that starts with it.
    private const string SkeletonBannerLinePrefix = "> **Skeleton.**";

    private const string TodoMarker = "TODO";

    public static TheoryData<string> FinishedSkillNames => new TheoryData<string>(RepositorySkills.FinishedSkillNames);

    public static TheoryData<string> StepSkillNames => new TheoryData<string>(RepositorySkills.DiscoverSkillNames()
        .Where(name => !RepositorySkills.IsHelperSkill(RepositorySkills.ReadSkill(name))));

    [Theory]
    [MemberData(nameof(FinishedSkillNames))]
    public void SkillFile_FinishedSkill_HasNoSkeletonBannerOrTodo(string skillName)
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(skillName);

        // Act
        var (bannerLines, todoCount) = FindUnfinishedMarkers(content);

        // Assert
        AssertHasNoUnfinishedMarkers(bannerLines, todoCount);
    }

    [Theory]
    [Trait("Requirement", "skill-diagnose-bug:FR-1")]
    [MemberData(nameof(FinishedSkillNames))]
    public void SkillFile_FinishedSkill_StaysBelowThePreloadLimitOfAntigravity(string skillName)
    {
        // Act
        var size = RepositorySkills.ReadSkillFileBytes(skillName + "/SKILL.md").Length;

        // Assert
        size.Should().BeLessThan(24_000,
            "Google Antigravity cuts a preloaded skill after 24,000 bytes (docs/agent-capabilities.md, row 1)");
    }

    [Fact]
    [Trait("Requirement", "skill-review:FR-32")]
    public void SkillFile_ReviewHelper_HasNoSkeletonBannerOrTodo()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-review");

        // Act
        var (bannerLines, todoCount) = FindUnfinishedMarkers(content);

        // Assert
        AssertHasNoUnfinishedMarkers(bannerLines, todoCount);
    }

    [Fact]
    [Trait("Requirement", "skill-new:FR-1")]
    public void SkillFile_NewSkill_HasNoSkeletonBannerOrTodo()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-new");

        // Act
        var (bannerLines, todoCount) = FindUnfinishedMarkers(content);

        // Assert
        AssertHasNoUnfinishedMarkers(bannerLines, todoCount);
    }

    [Fact]
    [Trait("Requirement", "skill-status:FR-13")]
    public void SkillFile_StatusSkill_HasNoSkeletonBannerOrTodo()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-status");

        // Act
        var (bannerLines, todoCount) = FindUnfinishedMarkers(content);

        // Assert
        AssertHasNoUnfinishedMarkers(bannerLines, todoCount);
    }

    [Fact]
    [Trait("Requirement", "skill-research:FR-20")]
    public void EndSection_ResearchSkill_NamesRefineBeforeSpec()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-research");

        // Act
        var end = RepositorySkills.ExtractSection(content, "End") ?? string.Empty;
        var refineIndex = end.IndexOf("`/shade-kit-refine`", StringComparison.Ordinal);
        var specIndex = end.IndexOf("`/shade-kit-spec`", StringComparison.Ordinal);

        // Assert
        refineIndex.Should().BeGreaterThanOrEqualTo(0, "End names /shade-kit-refine");
        specIndex.Should().BeGreaterThan(refineIndex, "End names /shade-kit-spec after the recommended /shade-kit-refine");
    }

    [Fact]
    [Trait("Requirement", "skill-refine:FR-22")]
    public void EndSection_RefineSkill_NamesSpecAsRecommendedThenRefine()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-refine");

        // Act
        var end = RepositorySkills.ExtractSection(content, "End") ?? string.Empty;
        var specLine = end.Split('\n').FirstOrDefault(line => line.Contains("`/shade-kit-spec`", StringComparison.Ordinal));
        var specIndex = end.IndexOf("`/shade-kit-spec`", StringComparison.Ordinal);
        var refineIndex = end.IndexOf("`/shade-kit-refine`", StringComparison.Ordinal);

        // Assert
        specLine.Should().NotBeNull("End names /shade-kit-spec as the next step");
        specLine.Should().Contain("(recommended)", "/shade-kit-spec is the recommended next skill");
        refineIndex.Should().BeGreaterThan(specIndex, "End names /shade-kit-refine for another round after /shade-kit-spec");
    }

    [Fact]
    [Trait("Requirement", "skill-create-spec:FR-24")]
    public void EndSection_SpecSkill_NamesPlanAsRecommendedThenRefineDiagnoseBugAndSpec()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-spec");

        // Act
        var end = RepositorySkills.ExtractSection(content, "End") ?? string.Empty;
        var planLine = end.Split('\n').FirstOrDefault(line => line.Contains("`/shade-kit-plan`", StringComparison.Ordinal));
        var planIndex = end.IndexOf("`/shade-kit-plan`", StringComparison.Ordinal);

        // Assert
        planLine.Should().NotBeNull("End names /shade-kit-plan, which checks the Definition of Ready");
        planLine.Should().Contain("(recommended", "/shade-kit-plan is the recommended next skill when the self-check passes");
        end.IndexOf("`/shade-kit-refine`", StringComparison.Ordinal).Should().BeGreaterThan(planIndex,
            "End names /shade-kit-refine (profile feature) for open questions and unconfirmed assumptions");
        end.IndexOf("`/shade-kit-diagnose-bug`", StringComparison.Ordinal).Should().BeGreaterThan(planIndex,
            "End names /shade-kit-diagnose-bug (profile bugfix) for open questions, assumptions, and a new diagnosis");
        end.IndexOf("`/shade-kit-spec`", StringComparison.Ordinal).Should().BeGreaterThan(planIndex,
            "End names /shade-kit-spec for another run after new decisions");
    }

    [Fact]
    [Trait("Requirement", "skill-diagnose-bug:FR-23")]
    public void EndSection_DiagnoseBugSkill_NamesSpecAsRecommendedThenDiagnoseBug()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-diagnose-bug");

        // Act
        var end = RepositorySkills.ExtractSection(content, "End") ?? string.Empty;
        var specLine = end.Split('\n').FirstOrDefault(line => line.Contains("`/shade-kit-spec`", StringComparison.Ordinal));
        var specIndex = end.IndexOf("`/shade-kit-spec`", StringComparison.Ordinal);
        var diagnoseIndex = end.IndexOf("`/shade-kit-diagnose-bug`", StringComparison.Ordinal);

        // Assert
        specLine.Should().NotBeNull("End names /shade-kit-spec as the next step");
        specLine.Should().Contain("(recommended", "/shade-kit-spec is the recommended next skill after a recorded step");
        diagnoseIndex.Should().BeGreaterThan(specIndex, "End names /shade-kit-diagnose-bug for another round");
    }

    [Fact]
    [Trait("Requirement", "skill-diagnose-bug:FR-27")]
    public void StepsSection_SpecSkill_TakesOverDecisionsOfDiagnosis()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-spec");

        // Act
        var steps = RepositorySkills.ExtractSection(content, "Steps") ?? string.Empty;

        // Assert
        steps.Should().Contain("`bugfix`: take over \"Decisions\" of `diagnosis.md`",
            "the answers the human gave in Diagnose Bug reach the spec");
        steps.Should().Contain("accepted as an assumption").And.Contain("status `risk`",
            "an accepted suspected cause stays visible as a risk (Definition of Ready, DOR-07)");
        steps.Should().NotContain("a bug fix has no step that asks them yet",
            "/shade-kit-diagnose-bug asks the open questions of a bug fix spec");
        NormalizeWhitespace(steps).Should().Contain(
            "A `DQ-n` line that accepts a suspected cause never goes into \"Decisions\"",
            "the acceptance is a risk about the cause, not a decision about the behaviour");
        steps.Should().Contain("that `/shade-kit-diagnose-bug` asks them",
            "the report names the step that settles the open points of a bug fix");
    }

    [Fact]
    [Trait("Requirement", "skill-diagnose-bug:FR-27")]
    public void EndSection_SpecSkill_SaysThatDiagnoseBugAsksOpenQuestions()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-spec");

        // Act
        var end = NormalizeWhitespace(RepositorySkills.ExtractSection(content, "End") ?? string.Empty);

        // Assert
        end.Should().Contain(
            "`/shade-kit-diagnose-bug` (profile `bugfix`): asks the open questions and unconfirmed assumptions");
    }

    [Theory]
    [Trait("Requirement", "skill-diagnose-bug:FR-8")]
    [InlineData("shade-kit-diagnose-bug", "`diagnosis.md` is complete when ")]
    [InlineData("shade-kit-spec", "when `diagnosis.md` does not exist, or one of its sections ")]
    public void SkillFile_CompleteDiagnosis_NamesTheFourSectionsOfTheTemplate(string skillName, string ruleStart)
    {
        // Arrange
        string[] requiredSections =
            ["Reproduction", "Observed and expected behaviour", "Root cause", "Affected code"];
        var templateLines = RepositorySkills.ReadRepositoryFile("src", "CreativeCoders.ShadeKit.Core", "Templates",
            "Resources", "diagnosis.md").Split('\n');
        var content = NormalizeWhitespace(RepositorySkills.ReadSkill(skillName));

        // Act
        var start = content.IndexOf(ruleStart, StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, "the skill says when a diagnosis is complete");
        var rule = content[start..content.IndexOf('.', start + ruleStart.Length)];
        var namedSections = QuotedTextRegex().Matches(rule).Select(match => match.Groups["text"].Value).ToList();

        // Assert
        namedSections.Should().Equal(requiredSections,
            "both skills must agree on the sections that keep Create Spec from starting");
        templateLines.Should().Contain(requiredSections.Select(section => "## " + section),
            "the template has a heading for every required section");
    }

    [Theory]
    [Trait("Requirement", "skill-diagnose-bug:FR-25")]
    [InlineData("`### Attempts`")]
    [InlineData("### Suspected cause")]
    [InlineData("`Suspected cause, accepted as an assumption (DQ-<n>): <cause>.")]
    public void StepsSection_DiagnoseBugSkill_UsesTheFormsOfTheTemplateGuidance(string form)
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-diagnose-bug");

        // Act
        var steps = NormalizeWhitespace(RepositorySkills.ExtractSection(content, "Steps") ?? string.Empty);

        // Assert
        steps.Should().Contain(form, "the guidance of the template names the same form");
    }

    [Fact]
    [Trait("Requirement", "skill-diagnose-bug:FR-28")]
    public void UsedBySection_InterviewSkill_NamesDiagnoseBug()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-interview");

        // Act
        var usedBy = RepositorySkills.ExtractSection(content, "Used by") ?? string.Empty;
        var frontmatter = RepositorySkills.ExtractFrontmatter(content) ?? string.Empty;

        // Assert
        usedBy.Should().Contain("`shade-kit-diagnose-bug`");
        frontmatter.Should().Contain("shade-kit-diagnose-bug",
            "the description says that only the named skills load the helper");
    }

    [Fact]
    [Trait("Requirement", "skill-simplify:FR-22")]
    public void UsedBySection_SimplifyHelper_NamesImplement()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-simplify");

        // Act
        var usedBy = RepositorySkills.ExtractSection(content, "Used by") ?? string.Empty;
        var frontmatter = RepositorySkills.ExtractFrontmatter(content) ?? string.Empty;

        // Assert
        usedBy.Should().Contain("`shade-kit-implement`");
        frontmatter.Should().Contain("shade-kit-implement",
            "the description says that only the named skill loads the helper");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-41")]
    public void UsedBySection_InterviewSkill_NamesImplement()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-interview");

        // Act
        var usedBy = RepositorySkills.ExtractSection(content, "Used by") ?? string.Empty;
        var frontmatter = RepositorySkills.ExtractFrontmatter(content) ?? string.Empty;

        // Assert
        usedBy.Should().Contain("`shade-kit-implement`",
            "a spec change found during Implement is decided through the interview (spec skill-implement FR-20)");
        frontmatter.Should().Contain("shade-kit-implement",
            "the description says that only the named skills load the helper");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-37")]
    public void EndSection_ImplementSkill_NamesDoneAsRecommendedThenImplement()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-implement");

        // Act
        var end = RepositorySkills.ExtractSection(content, "End") ?? string.Empty;
        var doneLine = end.Split('\n')
            .FirstOrDefault(line => line.Contains("`/shade-kit-done`", StringComparison.Ordinal));
        var doneIndex = end.IndexOf("`/shade-kit-done`", StringComparison.Ordinal);
        var implementIndex = end.IndexOf("`/shade-kit-implement`", StringComparison.Ordinal);

        // Assert
        doneLine.Should().NotBeNull("End names /shade-kit-done, the gate into Done");
        doneLine.Should().Contain("(recommended", "/shade-kit-done follows a recorded implement-dev-plan step");
        implementIndex.Should().BeGreaterThan(doneIndex,
            "End names /shade-kit-implement for open tasks or rounds after the recommended /shade-kit-done");
        end.IndexOf("`/shade-kit-plan`", StringComparison.Ordinal).Should().BeGreaterThan(doneIndex,
            "End names /shade-kit-plan for a change of the plan");
        end.IndexOf("`/shade-kit-review`", StringComparison.Ordinal).Should().BeGreaterThan(doneIndex,
            "End names /shade-kit-review for a review outside the loop");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-23")]
    [Trait("Requirement", "skill-implement:FR-24")]
    public void StepsSection_ImplementSkill_LoadsSimplifyBeforeReview()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-implement");

        // Act
        var steps = RepositorySkills.ExtractSection(content, "Steps") ?? string.Empty;
        var simplifyIndex = steps.IndexOf("`shade-kit-simplify`", StringComparison.Ordinal);
        var reviewIndex = steps.IndexOf("`shade-kit-review`", StringComparison.Ordinal);

        // Assert
        simplifyIndex.Should().BeGreaterThanOrEqualTo(0, "every round loads the helper shade-kit-simplify");
        reviewIndex.Should().BeGreaterThan(simplifyIndex,
            "a round is implement → simplify → review, so the review sees the simplified code");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-27")]
    public void EndSection_PlanSkill_NamesImplementAsRecommendedThenPlan()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-plan");

        // Act
        var end = RepositorySkills.ExtractSection(content, "End") ?? string.Empty;
        var implementLine = end.Split('\n')
            .FirstOrDefault(line => line.Contains("`/shade-kit-implement`", StringComparison.Ordinal));
        var implementIndex = end.IndexOf("`/shade-kit-implement`", StringComparison.Ordinal);
        var planIndex = end.IndexOf("`/shade-kit-plan`", StringComparison.Ordinal);

        // Assert
        implementLine.Should().NotBeNull("End names /shade-kit-implement as the next step");
        implementLine.Should().Contain("(recommended", "/shade-kit-implement follows an approved plan");
        planIndex.Should().BeGreaterThan(implementIndex,
            "End names /shade-kit-plan for a missing approval or a change of the plan");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-8")]
    [Trait("Requirement", "skill-plan:FR-24")]
    public void StepsSection_PlanSkill_AsksForEachApprovalBeforeItsCall()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-plan");

        // Act
        var steps = RepositorySkills.ExtractSection(content, "Steps") ?? string.Empty;
        int[] positions =
        [
            steps.IndexOf("**Ask for the transition.**", StringComparison.Ordinal),
            steps.IndexOf("`shade-kit phase enter implement --json`", StringComparison.Ordinal),
            steps.IndexOf("Write `plan.md` as in", StringComparison.Ordinal),
            steps.IndexOf("`shade-kit step done create-dev-plan --json`", StringComparison.Ordinal),
            steps.IndexOf("**Ask for the plan approval.**", StringComparison.Ordinal),
            steps.IndexOf("`shade-kit plan approve --json`", StringComparison.Ordinal)
        ];

        // Assert
        positions.Should().OnlyContain(position => position >= 0, "the steps name both questions, the write of the plan, and all three calls");
        positions.Should().BeInAscendingOrder("each question comes before the call that records its answer (P3), and the plan is written before its step is done");
    }

    [Theory]
    [Trait("Requirement", "skill-plan:FR-18")]
    [InlineData("Decided by")]
    [InlineData("Not done: <reason>")]
    [InlineData("Baseline")]
    [InlineData("Change in progress: ")]
    public void SkillFile_PlanSkill_UsesTheFormsOfThePlanTemplate(string form)
    {
        // Arrange
        var template = RepositorySkills.ReadRepositoryFile("src", "CreativeCoders.ShadeKit.Core", "Templates",
            "Resources", "plan.md");

        // Act
        var steps = RepositorySkills.ExtractSection(RepositorySkills.ReadSkill("shade-kit-plan"), "Steps")
                    ?? string.Empty;

        // Assert
        steps.Should().Contain(form, "the skill writes the form the template names");
        template.Should().Contain(form, "the template names the form the skill writes");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-26")]
    public void StepsSection_PlanSkill_ExplainsResetOfAnApprovedPlan()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-plan");

        // Act
        var steps = RepositorySkills.ExtractSection(content, "Steps") ?? string.Empty;
        const string Heading = "\n### Change an approved plan\n";
        var start = steps.IndexOf(Heading, StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, "the steps have a part for an approved plan");
        var end = steps.IndexOf("\n### ", start + Heading.Length, StringComparison.Ordinal);
        var part = NormalizeWhitespace(steps[start..end]);
        int[] positions =
        [
            part.IndexOf("say what a changed plan resets", StringComparison.Ordinal),
            part.IndexOf("Ask whether to keep the plan or to change it", StringComparison.Ordinal),
            part.IndexOf("before the first write, run `shade-kit step done create-dev-plan --json`", StringComparison.Ordinal),
            part.IndexOf("`plan-approval-reset`", StringComparison.Ordinal),
            part.IndexOf("do what the change needs of steps 4 to 10", StringComparison.Ordinal)
        ];

        // Assert
        part.Should().Contain("`implement-dev-plan`", "a changed plan resets this step too");
        positions.Should().OnlyContain(position => position >= 0, "the part names every action");
        positions.Should().BeInAscendingOrder(
            "the human learns of the reset before the choice, and the approval is gone before the plan changes (P3)");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-27")]
    public void EndSection_PlanSkill_NamesDoneForAFinishedImplementation()
    {
        // Act
        var end = RepositorySkills.ExtractSection(RepositorySkills.ReadSkill("shade-kit-plan"), "End") ?? string.Empty;

        // Assert
        end.Should().Contain("`/shade-kit-done`",
            "after a kept plan with step implement-dev-plan done, status recommends the gate into Done");
    }

    [Theory]
    [Trait("Requirement", "skill-plan:FR-1")]
    [MemberData(nameof(StepSkillNames))]
    public void Frontmatter_StepSkill_DescriptionEndsWithTheCallByNameRule(string skillName)
    {
        // Act
        var frontmatter = RepositorySkills.ExtractFrontmatter(RepositorySkills.ReadSkill(skillName)) ?? string.Empty;
        var description = frontmatter.Split('\n')
            .Single(line => line.StartsWith("description: ", StringComparison.Ordinal));

        // Assert
        description.Should().EndWith($"Use only when the user calls it by name (/{skillName}). Never start it from another skill.",
            "only the human starts a step (P1)");
    }

    [Fact]
    [Trait("Requirement", "skill-refine:FR-25")]
    public void StepsSection_ResearchSkill_CarriesDecidedFindingsLikeDismissed()
    {
        // Arrange
        var content = RepositorySkills.ReadSkill("shade-kit-research");

        // Act
        var steps = RepositorySkills.ExtractSection(content, "Steps") ?? string.Empty;

        // Assert
        RepositorySkills.CountOccurrences(steps, "a `Dismissed:` or `Decided:` note").Should().BeGreaterThanOrEqualTo(2,
            "the subagent rule and the carry rule both cover decided findings (spec skill-refine FR-25)");
        steps.Should().Contain("says the same as a dismissed or decided one",
            "a returned finding that repeats a decided one is dropped like one that repeats a dismissed one");
        steps.Should().NotContain("has a `Dismissed:` note stays",
            "the carry rule covers decided findings too, not only dismissed ones");
    }

    // The skills wrap their lines, so a sentence is compared with every run of whitespace as one space.
    private static string NormalizeWhitespace(string text)
    {
        return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    [GeneratedRegex("\"(?<text>[^\"]+)\"")]
    private static partial Regex QuotedTextRegex();

    private static (List<string> BannerLines, int TodoCount) FindUnfinishedMarkers(string content)
    {
        var bannerLines = content.Split('\n')
            .Where(line => line.StartsWith(SkeletonBannerLinePrefix, StringComparison.Ordinal))
            .ToList();

        return (bannerLines, RepositorySkills.CountOccurrences(content, TodoMarker));
    }

    private static void AssertHasNoUnfinishedMarkers(List<string> bannerLines, int todoCount)
    {
        bannerLines.Should().BeEmpty("a finished skill has no skeleton banner");
        todoCount.Should().Be(0, "a finished skill has no unwritten part marked TODO");
    }
}
