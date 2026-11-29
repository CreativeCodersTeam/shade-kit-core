using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Templates;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Templates;

public class EmbeddedTemplateSourceTests
{
    // The shipped template set in the order of spec FR-7.
    private static readonly string[] ShippedTemplatePaths =
    [
        "spec.md",
        "research.md",
        "diagnosis.md",
        "plan.md",
        "review.md",
        "verification.md",
        "report.md",
        "discussion.md",
        "checks/definition-of-ready.md",
        "checks/definition-of-done.md"
    ];

    private static readonly string[] ExpectedMixedOrder =
        ["spec.md", "checks/definition-of-done.md", "Alpha.md", "alpha.md", "zeta.md"];

    public static TheoryData<string> ShippedTemplatePathData => new TheoryData<string>(ShippedTemplatePaths);

    [Fact]
    [Trait("Requirement", "FR-7")]
    public void GetTemplates_Embedded_ReturnsExactlyTheTenShippedTemplates()
    {
        // Arrange
        var source = new EmbeddedTemplateSource();

        // Act
        var templates = source.GetTemplates();

        // Assert
        templates.Select(template => template.RelativePath).Should().Equal(ShippedTemplatePaths);
    }

    [Theory]
    [Trait("Requirement", "FR-8")]
    [MemberData(nameof(ShippedTemplatePathData))]
    public void GetTemplates_Embedded_ContentIsByteIdenticalToSourceFile(string relativePath)
    {
        // Arrange
        var source = new EmbeddedTemplateSource();
        var expectedContent = File.ReadAllBytes(
            Path.Combine(AppContext.BaseDirectory, "ShippedTemplateSources", relativePath));

        // Act
        var template = source.GetTemplates().Single(template => template.RelativePath == relativePath);

        // Assert
        template.Content.ToArray().Should().Equal(expectedContent);
    }

    [Fact]
    [Trait("Requirement", "FR-7")]
    public void GetTemplates_Embedded_MatchTheTemplateSourceFiles()
    {
        // Arrange
        var source = new EmbeddedTemplateSource();
        var sourceDirectory = Path.Combine(AppContext.BaseDirectory, "ShippedTemplateSources");
        var sourceFilePaths = Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(sourceDirectory, path).Replace('\\', '/'));

        // Act
        var templates = source.GetTemplates();

        // Assert
        templates.Select(template => template.RelativePath).Should().BeEquivalentTo(sourceFilePaths);
    }

    [Theory]
    [InlineData("ShadeKit.Templates/spec.md", "spec.md")]
    [InlineData("ShadeKit.Templates/checks/definition-of-ready.md", "checks/definition-of-ready.md")]
    [InlineData("ShadeKit.Templates/checks\\definition-of-done.md", "checks/definition-of-done.md")]
    public void ToRelativePath_ResourceName_StripsPrefixAndUsesForwardSlashes(string resourceName,
        string expectedRelativePath)
    {
        // Arrange — the resource name is given by the theory data

        // Act
        var relativePath = EmbeddedTemplateSource.ToRelativePath(resourceName);

        // Assert
        relativePath.Should().Be(expectedRelativePath);
    }

    [Fact]
    public void OrderByShippedSet_UnknownTemplates_FollowShippedSetInOrdinalOrder()
    {
        // Arrange
        string[] relativePaths = ["zeta.md", "checks/definition-of-done.md", "Alpha.md", "alpha.md", "spec.md"];
        var templates = relativePaths.Select(path => new ShippedTemplate(path, ReadOnlyMemory<byte>.Empty));

        // Act
        var ordered = EmbeddedTemplateSource.OrderByShippedSet(templates);

        // Assert
        ordered.Select(template => template.RelativePath).Should().Equal(ExpectedMixedOrder);
    }

    [Fact]
    [Trait("Requirement", "NFR-4")]
    public void GetTemplates_Embedded_ContainNoCarriageReturnAndNoBom()
    {
        // Arrange
        var source = new EmbeddedTemplateSource();

        // Act
        var templates = source.GetTemplates();

        // Assert
        templates.Should().NotBeEmpty();
        templates.Should().AllSatisfy(template =>
        {
            template.Content.Span.IndexOf((byte)'\r').Should().Be(-1, $"{template.RelativePath} must use LF only");
            template.Content.Span.StartsWith(Encoding.UTF8.Preamble).Should()
                .BeFalse($"{template.RelativePath} must have no BOM");
        });
    }
}
