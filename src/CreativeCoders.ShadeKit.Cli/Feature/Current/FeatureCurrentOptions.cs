using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Feature.Current;

/// <summary>
/// Represents the command-line options of <c>shade-kit feature current</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option or any positional value makes the parser fail.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class FeatureCurrentOptions
{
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
