using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Feature.List;

/// <summary>
/// Represents the command-line options of <c>shade-kit feature list</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option or any positional value makes the parser fail. The
/// service checks the phases and that <c>--phase</c> and <c>--active</c> are not used together.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class FeatureListOptions
{
    /// <summary>
    /// Gets or sets the comma-separated phases whose features are listed.
    /// </summary>
    /// <value>The value of <c>--phase</c>, or <see langword="null" /> if it was not passed.</value>
    [OptionParameter("phase", HelpText = "Lists only features in one of the comma-separated phases.")]
    public string? Phase { get; set; }

    /// <summary>
    /// Gets or sets a value that indicates whether only features that are not done are listed.
    /// </summary>
    /// <value>
    /// <see langword="true" /> if <c>--active</c> was passed; otherwise, <see langword="false" />. The default is
    /// <see langword="false" />.
    /// </value>
    [OptionParameter("active", HelpText = "Lists only features whose phase is not done.")]
    public bool Active { get; set; }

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
