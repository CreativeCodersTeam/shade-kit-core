using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Plan.Approve;

/// <summary>
/// Represents the command-line options of <c>shade-kit plan approve</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option or a positional value makes the parser fail.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class PlanApproveOptions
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
