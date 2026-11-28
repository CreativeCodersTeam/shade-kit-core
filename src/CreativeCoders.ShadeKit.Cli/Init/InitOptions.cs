using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Init;

/// <summary>
/// Represents the command-line options of <c>shade-kit init</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option makes the parser fail.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class InitOptions
{
    /// <summary>
    /// Gets or sets a value that indicates whether <c>init</c> writes the JSON envelope instead of text.
    /// </summary>
    /// <value>
    /// <see langword="true" /> if <c>--json</c> was passed; otherwise, <see langword="false" />. The default is
    /// <see langword="false" />.
    /// </value>
    [OptionParameter("json", HelpText = "Writes the result as one JSON envelope to standard output.")]
    public bool Json { get; set; }
}
