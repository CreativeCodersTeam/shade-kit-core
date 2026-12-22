using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Skills;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public class SkillHashTests
{
    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Compute_KnownFiles_ReturnsSpecifiedHash()
    {
        // Arrange — the expected value was computed with Python (hashlib, struct ">Q") from the format of the spec
        SkillFile[] files = [File("SKILL.md", "# Skill\n"), File("references/a.md", "ä\n")];

        // Act
        var hash = SkillHash.Compute(files);

        // Assert
        hash.Should().Be("sha256:a594786c703a5f9ddc12344a7ec1f8d55a6406b5091b23378cfedb7c6584d52f");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Compute_FilesInAnyOrder_ReturnsSameHash()
    {
        // Arrange
        SkillFile[] files = [File("a.md", "a"), File("SKILL.md", "s"), File("references/b.md", "b")];

        // Act
        var hash = SkillHash.Compute(files);
        var reversedHash = SkillHash.Compute(files.Reverse());

        // Assert
        reversedHash.Should().Be(hash);
    }

    [Theory]
    [InlineData("SKILL.md", "other")]
    [InlineData("SKILL.md", "")]
    [InlineData("skill.md", "text")]
    [InlineData("references/SKILL.md", "text")]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Compute_ChangedPathOrContent_ReturnsOtherHash(string relativePath, string content)
    {
        // Arrange
        var original = SkillHash.Compute([File("SKILL.md", "text")]);

        // Act
        var hash = SkillHash.Compute([File(relativePath, content)]);

        // Assert
        hash.Should().NotBe(original);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-23")]
    public void Compute_SameBytesSplitDifferently_ReturnsOtherHash()
    {
        // Arrange — without the length, the content of one file could stand for the start of the next one
        SkillFile[] oneFile = [File("a", "xb\0y")];
        SkillFile[] twoFiles = [File("a", "x"), File("b", "y")];

        // Act
        var hashOfOne = SkillHash.Compute(oneFile);
        var hashOfTwo = SkillHash.Compute(twoFiles);

        // Assert
        hashOfOne.Should().NotBe(hashOfTwo);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    public void IsValid_ComputedHash_ReturnsTrue()
    {
        // Arrange
        var hash = SkillHash.Compute([]);

        // Act
        var isValid = SkillHash.IsValid(hash);

        // Assert
        isValid.Should().BeTrue();
    }

    private static SkillFile File(string relativePath, string content)
    {
        return new SkillFile(relativePath, Encoding.UTF8.GetBytes(content));
    }
}
