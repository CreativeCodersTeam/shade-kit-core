using System.Globalization;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Versions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public partial class SkillStartCheckTests
{
    private const string StartChecksHeading = "Start checks";

    private const string AgentNotesHeading = "Agent-specific notes (P8)";

    private const string HelperDirectCallText =
        "Only when the human calls this skill by name. When a step skill loaded it, that skill has already run the\n"
        + "contract check; skip this section.";

    private const string HelperDirectCallFirstSentence = "Only when the human calls this skill by name.";

    // §5.1 names the contract number six times: the expected contract, the pass case, both directions, and the
    // expected contract in each of the two messages.
    private const int ContractMentionsInCanonicalBlock = 6;

    private static readonly string[] ExistingSkillNames =
    [
        "shade-kit-new",
        "shade-kit-research",
        "shade-kit-refine",
        "shade-kit-diagnose-bug",
        "shade-kit-spec",
        "shade-kit-plan",
        "shade-kit-implement",
        "shade-kit-done",
        "shade-kit-interview",
        "shade-kit-review",
        "shade-kit-checklist",
        "shade-kit-simplify",
        "shade-kit-status"
    ];

    private static readonly string[] DecidedSkillNames =
        [.. ExistingSkillNames, "shade-kit-discuss"];

    private static readonly string[] StartCheckTodoMarkers =
    [
        "TODO: expected contract version",
        "TODO: shared start-check block",
        "TODO: contract version this skill expects"
    ];

    public static TheoryData<string> SkillNames => new TheoryData<string>(RepositorySkills.DiscoverSkillNames());

    public static TheoryData<string> HelperSkillNames =>
        new TheoryData<string>(RepositorySkills.DiscoverSkillNames()
            .Where(name => RepositorySkills.IsHelperSkill(RepositorySkills.ReadSkill(name))));

    public static TheoryData<string> StepSkillNames =>
        new TheoryData<string>(RepositorySkills.DiscoverSkillNames()
            .Where(name => !RepositorySkills.IsHelperSkill(RepositorySkills.ReadSkill(name))));

    [Fact]
    [Trait("Requirement", "skill-start-check:FR-1")]
    public void DiscoverSkillNames_Repository_IncludesEveryExistingSkill()
    {
        // Act
        var skillNames = RepositorySkills.DiscoverSkillNames();

        // Assert
        skillNames.Should().Contain(ExistingSkillNames);
    }

    [Fact]
    [Trait("Requirement", "skill-start-check:FR-1")]
    public void DiscoverSkillNames_Repository_ContainsOnlyDecidedNames()
    {
        // Act
        var skillNames = RepositorySkills.DiscoverSkillNames();

        // Assert
        skillNames.Should().BeSubsetOf(DecidedSkillNames);
    }

    [Fact]
    [Trait("Requirement", "skill-start-check:FR-1")]
    public void DiscoverSkillDirectoryNames_Repository_EveryDirectoryHasSkillFile()
    {
        // Act
        var directoryNames = RepositorySkills.DiscoverSkillDirectoryNames();

        // Assert
        directoryNames.Should().BeEquivalentTo(RepositorySkills.DiscoverSkillNames(),
            "every directory under skills/ must contain a SKILL.md, or its skill is never tested");
    }

    [Fact]
    [Trait("Requirement", "skill-start-check:FR-5")]
    [Trait("Requirement", "skill-simplify:FR-25")]
    public void IsHelperSkill_Repository_FindsExactlyTheFourHelpers()
    {
        // Act
        var helperNames = RepositorySkills.DiscoverSkillNames()
            .Where(name => RepositorySkills.IsHelperSkill(RepositorySkills.ReadSkill(name)));

        // Assert
        helperNames.Should().BeEquivalentTo("shade-kit-interview", "shade-kit-review", "shade-kit-checklist",
            "shade-kit-simplify");
    }

    [Theory]
    [MemberData(nameof(SkillNames))]
    [Trait("Requirement", "skill-start-check:FR-1")]
    public void Frontmatter_EverySkill_NameEqualsDirectoryName(string skillName)
    {
        // Arrange
        var frontmatter = RepositorySkills.ExtractFrontmatter(RepositorySkills.ReadSkill(skillName));

        // Act
        var frontmatterName = FrontmatterNameRegex().Match(frontmatter ?? string.Empty);

        // Assert
        frontmatter.Should().NotBeNull("{0} must start with a YAML frontmatter", skillName);
        frontmatterName.Success.Should().BeTrue("the frontmatter of {0} must set name", skillName);
        frontmatterName.Groups["name"].Value.Should().Be(skillName);
    }

    [Theory]
    [MemberData(nameof(SkillNames))]
    [Trait("Requirement", "skill-start-check:FR-3")]
    public void StartCheckBlock_EverySkill_EqualsCanonicalBlockOfSpec(string skillName)
    {
        // Arrange
        var canonicalBlock = RepositorySkills.ExtractBlock(RepositorySkills.ReadStartCheckSpec());
        var content = RepositorySkills.ReadSkill(skillName);

        // Act
        var block = RepositorySkills.ExtractBlock(content);

        // Assert
        canonicalBlock.Should().NotBeNullOrWhiteSpace("the spec must hold the canonical block between the markers");
        block.Should().Be(canonicalBlock, "the block of {0} must be a word-for-word copy of the spec", skillName);
    }

    [Theory]
    [MemberData(nameof(SkillNames))]
    [Trait("Requirement", "skill-start-check:FR-3")]
    public void StartCheckBlock_EverySkill_StandsOnceInStartChecksSection(string skillName)
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(skillName);

        // Act
        var section = RepositorySkills.ExtractSection(content, StartChecksHeading);

        // Assert
        RepositorySkills.CountOccurrences(content, "\n## " + StartChecksHeading + "\n").Should().Be(1);
        RepositorySkills.CountOccurrences(content, RepositorySkills.BeginMarker).Should().Be(1);
        RepositorySkills.CountOccurrences(content, RepositorySkills.EndMarker).Should().Be(1);
        section.Should().NotBeNull("{0} must have a section '## {1}'", skillName, StartChecksHeading);
        section.Should().Contain(RepositorySkills.BeginMarker).And.Contain(RepositorySkills.EndMarker);
    }

    [Theory]
    [MemberData(nameof(SkillNames))]
    [Trait("Requirement", "skill-start-check:FR-3")]
    public void StartCheckBlock_EverySkill_IsNotInsideCodeFence(string skillName)
    {
        // Arrange
        var section = RepositorySkills.ExtractSection(RepositorySkills.ReadSkill(skillName), StartChecksHeading)
                      ?? string.Empty;

        // Act
        var hasCodeFence = section.Contains("```", StringComparison.Ordinal);

        // Assert
        hasCodeFence.Should().BeFalse("an agent reads a fenced block as an example, not as an instruction");
    }

    [Fact]
    [Trait("Requirement", "skill-start-check:FR-3")]
    public void StartCheckBlock_Spec_StandsOnce()
    {
        // Arrange
        var spec = RepositorySkills.ReadStartCheckSpec();

        // Act
        var beginCount = RepositorySkills.CountOccurrences(spec, RepositorySkills.BeginMarker);
        var endCount = RepositorySkills.CountOccurrences(spec, RepositorySkills.EndMarker);

        // Assert
        beginCount.Should().Be(1);
        endCount.Should().Be(1);
    }

    [Theory]
    [MemberData(nameof(StepSkillNames))]
    [Trait("Requirement", "skill-start-check:FR-4")]
    public void StartChecks_StepSkill_StartWithBlock(string skillName)
    {
        // Arrange
        var section = RepositorySkills.ExtractSection(RepositorySkills.ReadSkill(skillName), StartChecksHeading)
                      ?? string.Empty;

        // Act
        var body = section["\n## ".Length..].Split('\n', 2)[^1].TrimStart('\n');

        // Assert
        body.Should().StartWith(RepositorySkills.BeginMarker,
            "a step skill runs the contract check before any other shade-kit call");
        section.Should().NotContain(HelperDirectCallFirstSentence, "a step skill never skips the contract check");
    }

    [Theory]
    [MemberData(nameof(HelperSkillNames))]
    [Trait("Requirement", "skill-start-check:FR-5")]
    public void StartChecks_HelperSkill_RunOnlyOnDirectCall(string skillName)
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(skillName);

        // Act
        var section = RepositorySkills.ExtractSection(content, StartChecksHeading) ?? string.Empty;
        var textIndex = section.IndexOf(HelperDirectCallText, StringComparison.Ordinal);
        var blockIndex = section.IndexOf(RepositorySkills.BeginMarker, StringComparison.Ordinal);

        // Assert
        textIndex.Should().BeGreaterThanOrEqualTo(0, "{0} must say when it runs and when it skips the check",
            skillName);
        textIndex.Should().BeLessThan(blockIndex, "the text stands before the block, outside the markers");
    }

    [Theory]
    [MemberData(nameof(HelperSkillNames))]
    [Trait("Requirement", "skill-start-check:FR-5")]
    public void StartChecks_HelperSkill_StandBetweenInputFromCallerAndSteps(string skillName)
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(skillName);

        // Act
        var input = content.IndexOf("\n## Input from the caller\n", StringComparison.Ordinal);
        var startChecks = content.IndexOf("\n## " + StartChecksHeading + "\n", StringComparison.Ordinal);
        var steps = content.IndexOf("\n## Steps\n", StringComparison.Ordinal);

        // Assert
        input.Should().BeGreaterThanOrEqualTo(0);
        startChecks.Should().BeGreaterThan(input);
        steps.Should().BeGreaterThan(startChecks);
    }

    [Fact]
    [Trait("Requirement", "skill-start-check:FR-9")]
    public void CanonicalBlock_ExpectedContract_EqualsCliContractCurrent()
    {
        // Arrange
        var canonicalBlock = RepositorySkills.ExtractBlock(RepositorySkills.ReadStartCheckSpec()) ?? string.Empty;

        // Act
        var contractNumbers = ContractNumberRegex().Matches(canonicalBlock)
            .Select(match => int.Parse(match.Groups["contract"].Value, CultureInfo.InvariantCulture))
            .ToList();

        // Assert
        contractNumbers.Should().HaveCount(ContractMentionsInCanonicalBlock,
            "every mention of the contract number in the block must be checked; update this test when §5.1 changes");
        contractNumbers.Should().AllBeEquivalentTo(CliContract.Current);
    }

    [Fact]
    [Trait("Requirement", "skill-start-check:FR-6")]
    [Trait("Requirement", "cli-skill-install:FR-27")]
    public void StartCheckBlock_NewerCli_NamesUpdateCommand()
    {
        // Arrange
        var canonicalBlock = RepositorySkills.ExtractBlock(RepositorySkills.ReadStartCheckSpec()) ?? string.Empty;

        // Act
        var newerCliCase = canonicalBlock.Split("\n- ")
            .SingleOrDefault(item => item.StartsWith("`data.contract` is greater than", StringComparison.Ordinal));

        // Assert
        newerCliCase.Should().Contain("`shade-kit update`",
            "the human must learn which command updates the skills when the CLI is newer");
        RepositorySkills.CountOccurrences(canonicalBlock, "shade-kit update").Should().Be(1,
            "the command updates the skills, not the CLI, so no other case may name it");
    }

    [Theory]
    [MemberData(nameof(SkillNames))]
    [Trait("Requirement", "skill-start-check:FR-3")]
    public void SkillFile_EverySkill_HasNoStartCheckTodo(string skillName)
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(skillName);

        // Act
        var todoMarkers = StartCheckTodoMarkers
            .Where(marker => content.Contains(marker, StringComparison.Ordinal))
            .ToList();

        // Assert
        todoMarkers.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(SkillNames))]
    [Trait("Requirement", "skill-start-check:FR-2")]
    [Trait("Requirement", "agent-antigravity-support:FR-3")]
    public void AgentNotes_EverySkill_NameCallFormForEachAgent(string skillName)
    {
        // Arrange
        var content = RepositorySkills.ReadSkill(skillName);
        var section = RepositorySkills.ExtractSection(content, AgentNotesHeading) ?? string.Empty;

        // Act
        var claudeCode = FindAgentLine(section, "Claude Code");
        var copilot = FindAgentLine(section, "GitHub Copilot CLI");
        var codex = FindAgentLine(section, "OpenAI Codex CLI");
        var antigravity = FindAgentLine(section, "Google Antigravity");

        // Assert
        claudeCode.Should().Contain($"`/{skillName}`");
        copilot.Should().Contain($"`/{skillName}`");
        codex.Should().Contain($"`${skillName}`");
        antigravity.Should().Contain($"`/{skillName}`");
    }

    private static string FindAgentLine(string section, string agent)
    {
        var prefix = $"- **{agent}:**";

        return section.Split('\n').FirstOrDefault(line => line.StartsWith(prefix, StringComparison.Ordinal))
               ?? string.Empty;
    }

    [GeneratedRegex(@"^name: (?<name>\S+)$", RegexOptions.Multiline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex FrontmatterNameRegex();

    [GeneratedRegex(
        @"(?:expects CLI contract|the skills expect|`data\.contract` is|greater than|less than) `(?<contract>\d+)`",
        RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ContractNumberRegex();
}
