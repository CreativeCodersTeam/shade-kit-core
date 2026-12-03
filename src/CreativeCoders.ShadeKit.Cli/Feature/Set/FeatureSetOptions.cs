using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Feature.Set;

/// <summary>
/// Represents the command-line options of <c>shade-kit feature set</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option or a second positional value makes the parser fail. A
/// missing ID also makes the parser fail.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class FeatureSetOptions
{
    /// <summary>
    /// Gets or sets the ID of the feature that becomes the current feature.
    /// </summary>
    /// <value>The first positional value. The default is <see cref="string.Empty" />.</value>
    [OptionValue(0, IsRequired = true, HelpText = "The ID of the feature that becomes the current feature.")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value that indicates whether the command writes the JSON envelope instead of text.
    /// </summary>
    /// <value>
    /// <see langword="true" /> if <c>--json</c> was passed; otherwise, <see langword="false" />. The default is
    /// <see langword="false" />.
    /// </value>
    [OptionParameter("json", HelpText = "Writes the result as one JSON envelope to standard output.")]
    public bool Json { get; set; }
}
