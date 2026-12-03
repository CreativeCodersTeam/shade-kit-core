using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Step.Done;

/// <summary>
/// Represents the command-line options of <c>shade-kit step done</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option or a second positional value makes the parser fail. A
/// missing step also makes the parser fail. The value of the step is not checked here; the Core service checks it.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class StepDoneOptions
{
    /// <summary>
    /// Gets or sets the ID of the step that is recorded as completed.
    /// </summary>
    /// <value>The first positional value, passed on unchanged. The default is <see cref="string.Empty" />.</value>
    [OptionValue(0, IsRequired = true, HelpText = "The ID of the step that is recorded as completed.")]
    public string Step { get; set; } = string.Empty;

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
