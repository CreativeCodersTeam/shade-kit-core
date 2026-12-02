namespace CreativeCoders.ShadeKit.Core.Features.Sources;

/// <summary>
/// Specifies the kind of source from which <c>feature new</c> creates a feature.
/// </summary>
public enum FeatureSourceKind
{
    /// <summary>
    /// The source is text given on the command line.
    /// </summary>
    Text,

    /// <summary>
    /// The source is a file whose content becomes the request.
    /// </summary>
    File,

    /// <summary>
    /// The source is an issue on <c>github.com</c>.
    /// </summary>
    Issue
}
