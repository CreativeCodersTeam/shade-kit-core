using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Templates;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Templates;

public class TemplateContentTests
{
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
}
