namespace CreativeCoders.ShadeKit.Core.Templates;

/// <summary>
/// Represents a template that SHADE Kit ships with.
/// </summary>
/// <param name="RelativePath">
/// The path of the template relative to the <c>templates/</c> directory, with <c>/</c> as separator, for example
/// <c>checks/definition-of-ready.md</c>.
/// </param>
/// <param name="Content">The exact bytes of the template.</param>
public sealed record ShippedTemplate(string RelativePath, ReadOnlyMemory<byte> Content);
