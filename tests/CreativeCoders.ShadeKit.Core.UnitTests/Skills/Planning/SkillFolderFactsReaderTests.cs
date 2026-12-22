using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Planning;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using static CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning.PlanScenario;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;

public class SkillFolderFactsReaderTests
{
    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Read_FolderWithFiles_ReturnsContentAndOccupantsOfRelevantFiles()
    {
        // Arrange — one file of the entry, one of the result behind a foreign file, one missing, one extra
        var scenario = new PlanScenario()
            .Ship(Skill, ("references/a.md", "a"), ("missing.md", "m"))
            .Install(ClaudeFolder, ["claude"]).Write(ClaudeFolder, Skill, ("references", "mine"), ("extra.md", "e"));

        // Act
        var facts = Read(scenario, scenario.FileSystem)[FolderOf(ClaudeFolder)];

        // Assert
        facts.Kind.Should().Be(SkillFolderKind.Folder);
        facts.Files.Keys.Should().BeEquivalentTo("SKILL.md", "references/a.md", "missing.md");
        facts.Files["SKILL.md"].Content!.Value.ToArray().Should().Equal("old"u8.ToArray());
        facts.Files["references/a.md"].Occupant.Should()
            .Be(new SkillPathOccupant($"{Skill}/references", SkillPathKind.File));
        facts.Files["references/a.md"].Content.Should().BeNull();
        facts.Files["missing.md"].Should().Be(new SkillFileFacts(Occupant: null, Content: null));
    }

    [Theory]
    [InlineData(true, nameof(SkillFolderKind.LinkOrFile))]
    [InlineData(false, nameof(SkillFolderKind.Missing))]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void Read_NoRealFolder_ReturnsKindWithoutFiles(bool isLink, string expectedKind)
    {
        // Arrange
        var scenario = new PlanScenario().Ship();
        if (isLink)
        {
            scenario.Link(FolderOf(ClaudeFolder));
        }

        // Act
        var facts = Read(scenario, scenario.FileSystem)[FolderOf(ClaudeFolder)];

        // Assert
        facts.Kind.ToString().Should().Be(expectedKind);
        facts.Files.Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Read_FileCannotBeRead_ThrowsWithPathAndWritesNothing()
    {
        // Arrange
        var scenario = new PlanScenario().Ship().Install(ClaudeFolder, ["claude"]);
        var before = FileSystemSnapshot.Capture(scenario.FileSystem);
        var path = PathOf(ClaudeFolder, "SKILL.md");

        // Act
        var act = () => Read(scenario, FaultyFileSystem.FailOnReadOf(scenario.FileSystem, path));

        // Assert
        act.Should().Throw<FileOperationException>().WithMessage($"*({path})");
        FileSystemSnapshot.Capture(scenario.FileSystem).Should().BeEquivalentTo(before);
    }

    private static IReadOnlyDictionary<string, SkillFolderFacts> Read(PlanScenario scenario, IFileSystem fileSystem)
    {
        var layout = scenario.CreateLayout(SkillOperation.Install, force: false, ["claude"]);

        return new SkillFolderFactsReader(fileSystem).Read(layout.Folders);
    }
}
