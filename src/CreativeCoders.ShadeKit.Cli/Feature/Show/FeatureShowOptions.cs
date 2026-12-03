using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Feature.Show;

/// <summary>
/// Represents the command-line options of <c>shade-kit feature show</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option or a second positional value makes the parser fail.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class FeatureShowOptions
{
    /// <summary>
    /// Gets or sets the ID of the feature to show.
    /// </summary>
    /// <value>
    /// The first positional value, or <see langword="null" /> if it was not passed, in which case the current feature
    /// is shown.
    /// </value>
    [OptionValue(0, HelpText = "The ID of the feature to show; the current feature if it is left out.")]
    public string? Id { get; set; }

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
