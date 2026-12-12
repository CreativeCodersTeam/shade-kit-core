using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class FinishedSkillTests
{
    // The banner that marks an unfinished skill (CLAUDE.md, section Skills): a block quote line that starts with it.
    private const string SkeletonBannerLinePrefix = "> **Skeleton.**";

    private const string TodoMarker = "TODO";

    public static TheoryData<string> FinishedSkillNames =>
        new TheoryData<string>("shade-kit-interview", "shade-kit-checklist", "shade-kit-review", "shade-kit-new",
            "shade-kit-status");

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
