using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Templates;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Templates;

public class TemplateContentTests
{
    private const string BugfixMarker = "`bugfix`: ";

    public static TheoryData<string> ChecklistTemplatePaths =>
        new TheoryData<string>("checks/definition-of-ready.md", "checks/definition-of-done.md");

    [Theory]
    [Trait("Requirement", "AC-17")]
    [InlineData("reopen")]
    [InlineData("engine")]
    [InlineData("tasks.md")]
    [InlineData("playbook")]
    [InlineData("quick")]
    [InlineData("finish Implement")]
    public void ShippedTemplates_CaseInsensitiveSearch_FindsNoForbiddenTerm(string forbiddenTerm)
    {
        // Arrange
        var source = new EmbeddedTemplateSource();

        // Act
        var templates = source.GetTemplates();
        var templatesWithTerm = templates
            .Where(template => Encoding.UTF8.GetString(template.Content.Span)
                .Contains(forbiddenTerm, StringComparison.OrdinalIgnoreCase))
            .Select(template => template.RelativePath)
            .ToList();

        // Assert
        templates.Should().NotBeEmpty();
        templatesWithTerm.Should().BeEmpty($"no shipped template may contain \"{forbiddenTerm}\"");
    }

    [Theory]
    [Trait("Requirement", "checklist-copy:FR-9")]
    [MemberData(nameof(ChecklistTemplatePaths))]
    public void ChecklistTemplates_TopComment_SaysAgentCopiesAndReplacesFeatureId(string relativePath)
    {
        // Arrange
        var expectedSentence =
            $"The agent copies this template into the feature folder as {relativePath} when the gate is first " +
            "checked, and replaces the feature-id placeholder with the feature ID. " +
            "An existing copy is never overwritten.";

        // Act
        var topComment = ReadTopComment(relativePath);

        // Assert
        topComment.Should().Contain(expectedSentence);
        topComment.Should().NotContain("is copied into the feature folder");
    }

    [Theory]
    [Trait("Requirement", "checklist-copy:FR-9")]
    [MemberData(nameof(ChecklistTemplatePaths))]
    public void ChecklistTemplates_TopComment_DoesNotContainFeatureIdPlaceholder(string relativePath)
    {
        // Act
        var topComment = ReadTopComment(relativePath);

        // Assert
        topComment.Should().NotContain("{{feature-id}}",
            "the copy replaces every placeholder, so the comment must describe it without writing it");
    }

    [Theory]
    [Trait("Requirement", "checklist-copy:FR-9")]
    [MemberData(nameof(ChecklistTemplatePaths))]
    public void ChecklistTemplates_TopComment_NamesNoSkill(string relativePath)
    {
        // Act
        var topComment = ReadTopComment(relativePath);

        // Assert
        topComment.Should().NotContain("shade-kit-", "the comment names the agent, not a skill");
    }

    [Theory]
    [Trait("Requirement", "checklist-copy:FR-5")]
    [MemberData(nameof(ChecklistTemplatePaths))]
    public void ChecklistTemplates_Heading_EndsWithFeatureIdPlaceholder(string relativePath)
    {
        // Act
        var firstLine = ReadContent(relativePath).Split('\n')[0];

        // Assert
        firstLine.Should().EndWith(": {{feature-id}}",
            "the copy gets the feature ID only where the template has the placeholder");
    }

    [Theory]
    [Trait("Requirement", "skill-checklist:FR-23")]
    [InlineData("checks/definition-of-ready.md", "DOR")]
    [InlineData("checks/definition-of-done.md", "DOD")]
    public void ChecklistTemplates_ItemIds_AreUniqueAndConsecutive(string relativePath, string prefix)
    {
        // Act
        var ids = ReadItems(relativePath).Select(item => item.Id).ToList();

        // Assert
        ids.Should().NotBeEmpty();
        ids.Should().Equal(Enumerable.Range(1, ids.Count).Select(number => $"{prefix}-{number:00}"),
            "the IDs are stable, so a new item gets the next number at the end of the table");
    }

    [Fact]
    [Trait("Requirement", "skill-checklist:FR-23")]
    public void DefinitionOfDone_RegressionTestItem_IsBugfixOnly()
    {
        // Act
        var bugfixItem = ReadItems("checks/definition-of-done.md")
            .Single(item => item.Criterion.StartsWith(BugfixMarker, StringComparison.Ordinal));

        // Assert
        bugfixItem.Id.Should().Be("DOD-10");
        bugfixItem.Criterion.Should().Contain("regression test exists")
            .And.Contain("seen failing for the diagnosed reason")
            .And.Contain("`verification.md`")
            .And.Contain("passes now");
    }

    [Fact]
    [Trait("Requirement", "skill-checklist:FR-23")]
    public void DefinitionOfReady_BugfixItem_RequiresReproductionRootCauseAndAffectedCode()
    {
        // Act
        var bugfixItem = ReadItems("checks/definition-of-ready.md")
            .Single(item => item.Criterion.StartsWith(BugfixMarker, StringComparison.Ordinal));

        // Assert
        bugfixItem.Id.Should().Be("DOR-10");
        bugfixItem.Criterion.Should().Contain("`diagnosis.md`")
            .And.Contain("reproduction")
            .And.Contain("root cause with file and line evidence")
            .And.Contain("affected code");
    }

    private static List<(string Id, string Criterion)> ReadItems(string relativePath)
    {
        return ReadContent(relativePath).Split('\n')
            .Where(line => line.StartsWith("| DO", StringComparison.Ordinal))
            .Select(line => line.Split('|', StringSplitOptions.TrimEntries))
            .Select(cells => (cells[1], cells[2]))
            .ToList();
    }

    private static string ReadContent(string relativePath)
    {
        var template = new EmbeddedTemplateSource().GetTemplates()
            .Single(template => template.RelativePath == relativePath);

        return Encoding.UTF8.GetString(template.Content.Span);
    }

    private static string ReadTopComment(string relativePath)
    {
        var content = ReadContent(relativePath);

        var start = content.IndexOf("<!--", StringComparison.Ordinal);
        var end = content.IndexOf("-->", start + 1, StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, $"{relativePath} starts with a guidance comment");
        end.Should().BeGreaterThan(start, $"the first comment of {relativePath} is closed");

        return content[start..end];
    }
}
