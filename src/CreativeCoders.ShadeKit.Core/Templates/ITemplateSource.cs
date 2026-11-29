namespace CreativeCoders.ShadeKit.Core.Templates;

/// <summary>
/// Provides the templates that SHADE Kit ships with.
/// </summary>
public interface ITemplateSource
{
    /// <summary>
    /// Gets all shipped templates.
    /// </summary>
    /// <returns>The shipped templates with their relative paths and exact content.</returns>
    IReadOnlyList<ShippedTemplate> GetTemplates();
}
