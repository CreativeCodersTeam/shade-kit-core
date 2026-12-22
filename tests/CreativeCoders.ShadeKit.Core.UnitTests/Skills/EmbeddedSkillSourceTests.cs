using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Skills;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class EmbeddedSkillSourceTests
{
    public static TheoryData<string> SkillFilePaths =>
        new TheoryData<string>(RepositorySkills.DiscoverSkillFilePaths());

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-1")]
    public void GetSkills_Embedded_MatchTheSkillFolders()
    {
        // Arrange
        var source = new EmbeddedSkillSource();

        // Act
        var skills = source.GetSkills();

        // Assert
        skills.Select(skill => skill.Name).Should().Equal(RepositorySkills.DiscoverSkillNames());
        skills.SelectMany(skill => skill.Files.Select(file => $"{skill.Name}/{file.RelativePath}")).Should()
            .BeEquivalentTo(RepositorySkills.DiscoverSkillFilePaths());
    }

    [Theory]
    [MemberData(nameof(SkillFilePaths))]
    [Trait("Requirement", "cli-skill-install:FR-1")]
    public void GetSkills_Embedded_ContentIsByteIdenticalToSourceFile(string skillFilePath)
    {
        // Arrange
        var source = new EmbeddedSkillSource();
        var parts = skillFilePath.Split('/', 2);

        // Act
        var skill = source.GetSkills().Single(skill => skill.Name == parts[0]);

        // Assert
        skill.Files.Single(file => file.RelativePath == parts[1]).Content.ToArray().Should()
            .Equal(RepositorySkills.ReadSkillFileBytes(skillFilePath));
    }

    [Theory]
    [InlineData("ShadeKit.Skills/shade-kit-new\\SKILL.md", "shade-kit-new", "SKILL.md")]
    [InlineData("ShadeKit.Skills/shade-kit-new\\references\\x.md", "shade-kit-new", "references/x.md")]
    [InlineData("ShadeKit.Skills/shade-kit-new/references/x.md", "shade-kit-new", "references/x.md")]
    [Trait("Requirement", "cli-skill-install:FR-1")]
    public void ToSkillFile_BackslashInResourceName_UsesForwardSlashes(string resourceName, string expectedSkillName,
        string expectedRelativePath)
    {
        // Arrange
        byte[] content = [1, 2, 3];

        // Act
        var (skillName, file) = EmbeddedSkillSource.ToSkillFile(resourceName, content);

        // Assert
        skillName.Should().Be(expectedSkillName);
        file.RelativePath.Should().Be(expectedRelativePath);
        file.Content.ToArray().Should().Equal(content);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-1")]
    public void GroupBySkill_UnorderedFiles_OrdersSkillsAndFilesOrdinally()
    {
        // Arrange
        (string, SkillFile)[] files =
        [
            ("shade-kit-new", CreateFile("references/b.md")),
            ("shade-kit-done", CreateFile("SKILL.md")),
            ("shade-kit-new", CreateFile("a.md")),
            ("shade-kit-new", CreateFile("SKILL.md"))
        ];

        // Act
        var skills = EmbeddedSkillSource.GroupBySkill(files);

        // Assert
        skills.Select(skill => skill.Name).Should().Equal("shade-kit-done", "shade-kit-new");
        skills[1].Files.Select(file => file.RelativePath).Should().Equal("SKILL.md", "a.md", "references/b.md");
    }

    private static SkillFile CreateFile(string relativePath)
    {
        return new SkillFile(relativePath, ReadOnlyMemory<byte>.Empty);
    }
}
