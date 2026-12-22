using System.Text.RegularExpressions;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

public partial class RepositoryDocumentationTests
{
    private const string ClaudeMdOverviewHeading = "What this is";

    private const string SkillInstallHeading = "`shade-kit install`, `update`, `uninstall`";

    public static TheoryData<string> FinishedSkillNames => new TheoryData<string>(RepositorySkills.FinishedSkillNames);

    [Fact]
    [Trait("Requirement", "skill-status:FR-12")]
    public void Readme_WorkflowSection_NamesStatusSkill()
    {
        // Arrange
        var readme = RepositorySkills.ReadRepositoryFile("README.md");

        // Act
        var workflowSection = RepositorySkills.ExtractSection(readme, "Workflow") ?? string.Empty;

        // Assert
        workflowSection.Should().Contain("`/shade-kit-status`");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-15")]
    public void Readme_FeatureSection_NamesDropCommand()
    {
        // Arrange
        var readme = RepositorySkills.ReadRepositoryFile("README.md");

        // Act
        var featureSection = RepositorySkills.ExtractSection(readme, "`shade-kit feature`") ?? string.Empty;

        // Assert
        featureSection.Should().Contain("shade-kit feature drop <id> [--yes] [--json]")
            .And.Contain("`confirmation-required`").And.Contain("`current-feature-dropped`");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-27")]
    public void Readme_SkillInstallSection_NamesCommandsAndCodes()
    {
        // Arrange
        var readme = RepositorySkills.ReadRepositoryFile("README.md");

        // Act
        var installSection = RepositorySkills.ExtractSection(readme, SkillInstallHeading) ?? string.Empty;

        // Assert
        installSection.Should().Contain("shade-kit install --agent <a>[,<a>…] [--force] [--json]")
            .And.Contain("shade-kit update [--force] [--json]")
            .And.Contain("shade-kit uninstall --agent <a>[,<a>…] [--force] [--json]")
            .And.Contain($"`{ShadeKitCodes.SkillConflict}`")
            .And.Contain($"`{ShadeKitCodes.ManifestInvalid}`")
            .And.Contain($"`{ShadeKitCodes.SkillModified}`")
            .And.Contain($"`{ShadeKitCodes.SkillNotManaged}`")
            .And.Contain($"`{ShadeKitCodes.NothingInstalled}`");
    }

    [Theory]
    [Trait("Requirement", "skill-research:FR-22")]
    [MemberData(nameof(FinishedSkillNames))]
    public void ClaudeMd_WhatThisIsSection_NamesFinishedSkill(string skillName)
    {
        // Arrange
        var claudeMd = RepositorySkills.ReadRepositoryFile("CLAUDE.md");

        // Act
        var overview = RepositorySkills.ExtractSection(claudeMd, ClaudeMdOverviewHeading) ?? string.Empty;

        // Assert
        overview.Should().Contain($"`{skillName}`",
            "the overview of CLAUDE.md names every finished skill as an exception to the skeletons");
    }

    [Fact]
    [Trait("Requirement", "skill-research:FR-22")]
    public void ClaudeMd_WhatThisIsSection_NamesOnlyFinishedSkills()
    {
        // Arrange
        var claudeMd = RepositorySkills.ReadRepositoryFile("CLAUDE.md");
        var finishedSkillNames = RepositorySkills.FinishedSkillNames;

        // Act
        var overview = RepositorySkills.ExtractSection(claudeMd, ClaudeMdOverviewHeading) ?? string.Empty;
        var namedSkills = SkillNameRegex().Matches(overview).Select(match => match.Groups["name"].Value).Distinct()
            .ToList();

        // Assert
        overview.Should().NotBeEmpty("CLAUDE.md has the section \"## What this is\"");
        namedSkills.Should().OnlyContain(name => finishedSkillNames.Contains(name),
            "the overview names a skill only as finished; a skeleton skill named there would be stale");
    }

    [GeneratedRegex("`(?<name>shade-kit-[a-z]+(?:-[a-z]+)*)`")]
    private static partial Regex SkillNameRegex();
}
