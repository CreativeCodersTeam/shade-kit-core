using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class FinishedSkillTests
{
    // The banner that marks an unfinished skill (CLAUDE.md, section Skills): a block quote line that starts with it.
    private const string SkeletonBannerLinePrefix = "> **Skeleton.**";

    private const string TodoMarker = "TODO";

    public static TheoryData<string> FinishedSkillNames => new TheoryData<string>(RepositorySkills.FinishedSkillNames);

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
            "End names /shade-kit-diagnose-bug (profile bugfix) for a new diagnosis");
        end.IndexOf("`/shade-kit-spec`", StringComparison.Ordinal).Should().BeGreaterThan(planIndex,
            "End names /shade-kit-spec for another run after new decisions");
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
