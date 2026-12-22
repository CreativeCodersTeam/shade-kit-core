using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Transformation;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Transformation;

public class SkillPipelineTests
{
    private const string SkillName = "shade-kit-new";

    private const string CliVersion = "1.2.0";

    public static TheoryData<string, SkillTarget> ShippedSkillsAndTargets
    {
        get
        {
            var data = new TheoryData<string, SkillTarget>();

            foreach (var skillName in RepositorySkills.DiscoverSkillNames())
            {
                foreach (var target in Enum.GetValues<SkillTarget>())
                {
                    data.Add(skillName, target);
                }
            }

            return data;
        }
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-2")]
    public void Run_SeveralSteps_AppliesThemInOrder()
    {
        // Arrange
        var pipeline = new SkillPipeline([AppendText(" first"), AppendText(" second"), AppendText(" third")]);

        // Act
        var files = pipeline.Run(CreateSkill(CreateFile("SKILL.md", "text")), SkillTarget.Claude, CliVersion);

        // Assert
        files.Select(ReadText).Should().Equal("text first second third");
    }

    [Theory]
    [InlineData(SkillTarget.Claude, "text")]
    [InlineData(SkillTarget.Agents, "text for agents")]
    [InlineData(SkillTarget.Gemini, "text")]
    [Trait("Requirement", "cli-skill-install:FR-2")]
    public void Run_StepChecksTarget_ChangesOnlyThatTarget(SkillTarget target, string expectedText)
    {
        // Arrange
        var append = AppendText(" for agents");
        var pipeline = new SkillPipeline(
        [
            new DelegateTransformation((context, files) =>
                context.Target == SkillTarget.Agents ? append.Apply(context, files) : files)
        ]);

        // Act
        var files = pipeline.Run(CreateSkill(CreateFile("SKILL.md", "text")), target, CliVersion);

        // Assert
        files.Select(ReadText).Should().Equal(expectedText);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-2")]
    public void Run_StepAddsAndRemovesFiles_ReturnsResultingFiles()
    {
        // Arrange
        var pipeline = new SkillPipeline(
        [
            new DelegateTransformation((_, files) => [.. files, CreateFile("agents/openai.yaml", "added")]),
            new DelegateTransformation((_, files) => files.Where(file => file.RelativePath != "notes.md").ToList())
        ]);
        var skill = CreateSkill(CreateFile("SKILL.md", "text"), CreateFile("notes.md", "notes"));

        // Act
        var files = pipeline.Run(skill, SkillTarget.Agents, CliVersion);

        // Assert
        files.Select(file => file.RelativePath).Should().Equal("SKILL.md", "agents/openai.yaml");
        skill.Files.Select(file => file.RelativePath).Should().Equal("SKILL.md", "notes.md");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-2")]
    public void Run_Step_ReceivesSkillNameTargetAndCliVersion()
    {
        // Arrange
        SkillTransformationContext? received = null;
        var pipeline = new SkillPipeline(
        [
            new DelegateTransformation((context, files) =>
            {
                received = context;

                return files;
            })
        ]);

        // Act
        pipeline.Run(CreateSkill(CreateFile("SKILL.md", "text")), SkillTarget.Gemini, CliVersion);

        // Assert
        received.Should().Be(new SkillTransformationContext(SkillName, SkillTarget.Gemini, CliVersion));
    }

    [Fact]
    public void Run_NullArgument_ThrowsArgumentNullException()
    {
        // Arrange
        var pipeline = new SkillPipeline([]);

        // Act
        var runWithoutSkill = () => pipeline.Run(null!, SkillTarget.Claude, CliVersion);
        var runWithoutVersion = () => pipeline.Run(CreateSkill(), SkillTarget.Claude, null!);

        // Assert
        runWithoutSkill.Should().Throw<ArgumentNullException>().WithParameterName("skill");
        runWithoutVersion.Should().Throw<ArgumentNullException>().WithParameterName("cliVersion");
    }

    [Theory]
    [MemberData(nameof(ShippedSkillsAndTargets))]
    [Trait("Requirement", "cli-skill-install:FR-4")]
    public void Run_ShippedSkills_ReturnsFilesUnchanged(string skillName, SkillTarget target)
    {
        // Arrange
        var skill = GetShippedSkill(skillName);

        // Act
        var files = SkillPipeline.Shipped.Run(skill, target, CliVersion);

        // Assert
        files.Should().Equal(skill.Files);
    }

    [Theory]
    [MemberData(nameof(ShippedSkillsAndTargets))]
    [Trait("Requirement", "cli-skill-install:FR-3")]
    public void Run_ShippedSkills_KeepNameFolderAndStartCheckBlock(string skillName, SkillTarget target)
    {
        // Arrange
        var skill = GetShippedSkill(skillName);
        var canonicalBlock = RepositorySkills.ExtractBlock(RepositorySkills.ReadStartCheckSpec());

        // Act
        var files = SkillPipeline.Shipped.Run(skill, target, CliVersion);

        // Assert
        var skillFile = files.Should().ContainSingle(file => file.RelativePath == "SKILL.md",
            "the skill file stays directly in the skill folder").Subject;
        var frontmatter = RepositorySkills.ExtractFrontmatter(ReadText(skillFile)) ?? string.Empty;
        frontmatter.Split('\n').Should().Contain($"name: {skillName}");
        canonicalBlock.Should().NotBeNullOrWhiteSpace();
        RepositorySkills.ExtractBlock(ReadText(skillFile)).Should().Be(canonicalBlock);
    }

    [Theory]
    [MemberData(nameof(ShippedSkillsAndTargets))]
    [Trait("Requirement", "cli-skill-install:FR-3")]
    public void Run_ShippedSkills_AreUtf8WithLf(string skillName, SkillTarget target)
    {
        // Arrange
        var skill = GetShippedSkill(skillName);

        // Act
        var files = SkillPipeline.Shipped.Run(skill, target, CliVersion);

        // Assert
        files.Should().NotBeEmpty();
        files.Should().AllSatisfy(file =>
        {
            file.Invoking(ReadText).Should().NotThrow($"{file.RelativePath} must be valid UTF-8");
            file.Content.Span.StartsWith(Encoding.UTF8.Preamble).Should()
                .BeFalse($"{file.RelativePath} must have no BOM");
            file.Content.Span.IndexOf((byte)'\r').Should().Be(-1, $"{file.RelativePath} must use LF only");
        });
    }

    private static ShippedSkill GetShippedSkill(string skillName)
    {
        return new EmbeddedSkillSource().GetSkills().Single(skill => skill.Name == skillName);
    }

    private static ShippedSkill CreateSkill(params SkillFile[] files)
    {
        return new ShippedSkill(SkillName, files);
    }

    private static SkillFile CreateFile(string relativePath, string text)
    {
        return new SkillFile(relativePath, Utf8.StrictWithoutBom.GetBytes(text));
    }

    private static string ReadText(SkillFile file)
    {
        return Utf8.StrictWithoutBom.GetString(file.Content.Span);
    }

    private static DelegateTransformation AppendText(string text)
    {
        return new DelegateTransformation((_, files) => files
            .Select(file => CreateFile(file.RelativePath, ReadText(file) + text))
            .ToList());
    }

    private sealed class DelegateTransformation(
        Func<SkillTransformationContext, IReadOnlyList<SkillFile>, IReadOnlyList<SkillFile>> apply)
        : ISkillTransformation
    {
        public IReadOnlyList<SkillFile> Apply(SkillTransformationContext context, IReadOnlyList<SkillFile> files)
        {
            return apply(context, files);
        }
    }
}
