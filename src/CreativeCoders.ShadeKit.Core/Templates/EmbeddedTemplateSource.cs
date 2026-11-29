using System.Reflection;

namespace CreativeCoders.ShadeKit.Core.Templates;

/// <summary>
/// Provides the shipped templates from the embedded resources of the Core assembly.
/// </summary>
/// <remarks>
/// Every embedded resource whose name starts with <c>ShadeKit.Templates/</c> is a template; the rest of the name is
/// its relative path. The templates are returned in the order of the shipped template set: <c>spec.md</c>,
/// <c>research.md</c>, <c>diagnosis.md</c>, <c>plan.md</c>, <c>review.md</c>, <c>verification.md</c>,
/// <c>report.md</c>, <c>discussion.md</c>, <c>checks/definition-of-ready.md</c>,
/// <c>checks/definition-of-done.md</c>. A template that is not part of that list follows them, ordered by its
/// relative path.
/// </remarks>
public sealed class EmbeddedTemplateSource : ITemplateSource
{
    // Must match the LogicalName prefix of the EmbeddedResource items in the project file.
    private const string ResourcePrefix = "ShadeKit.Templates/";

    private static readonly string[] ShippedTemplateOrder =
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

    private static readonly Assembly ResourceAssembly = typeof(EmbeddedTemplateSource).Assembly;

    /// <inheritdoc />
    public IReadOnlyList<ShippedTemplate> GetTemplates()
    {
        var templates = ResourceAssembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .Select(ReadTemplate);

        return OrderByShippedSet(templates);
    }

    internal static string ToRelativePath(string resourceName)
    {
        // %(RecursiveDir) in the LogicalName uses '\' as separator on Windows.
        return resourceName[ResourcePrefix.Length..].Replace('\\', '/');
    }

    internal static IReadOnlyList<ShippedTemplate> OrderByShippedSet(IEnumerable<ShippedTemplate> templates)
    {
        return templates
            .OrderBy(template => GetOrderIndex(template.RelativePath))
            .ThenBy(template => template.RelativePath, StringComparer.Ordinal)
            .ToArray();
    }

    private static ShippedTemplate ReadTemplate(string resourceName)
    {
        var relativePath = ToRelativePath(resourceName);

        using var stream = ResourceAssembly.GetManifestResourceStream(resourceName)
                           ?? throw new InvalidOperationException(
                               $"The embedded template resource '{resourceName}' cannot be read.");
        using var content = new MemoryStream();
        stream.CopyTo(content);

        return new ShippedTemplate(relativePath, content.ToArray());
    }

    private static int GetOrderIndex(string relativePath)
    {
        var index = Array.IndexOf(ShippedTemplateOrder, relativePath);

        return index >= 0 ? index : ShippedTemplateOrder.Length;
    }
}
