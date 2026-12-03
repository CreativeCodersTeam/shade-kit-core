using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Phase.Enter;

/// <summary>
/// Represents the command-line options of <c>shade-kit phase enter</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option or a second positional value makes the parser fail. A
/// missing phase also makes the parser fail. The value of the phase is not checked here; the Core service checks it.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class PhaseEnterOptions
{
    /// <summary>
    /// Gets or sets the phase that the current feature enters.
    /// </summary>
    /// <value>The first positional value, passed on unchanged. The default is <see cref="string.Empty" />.</value>
    [OptionValue(0, IsRequired = true, HelpText = "The phase that the current feature enters.")]
    public string Phase { get; set; } = string.Empty;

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
