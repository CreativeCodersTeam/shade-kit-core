using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Update;

/// <summary>
/// Represents the command-line options of <c>shade-kit update</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option, such as <c>--agent</c>, or a positional value makes the
/// parser fail.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class UpdateOptions
{
    /// <summary>
    /// Gets or sets a value that indicates whether the command overwrites skills that were changed by hand or not
    /// installed by shade-kit.
    /// </summary>
    /// <value>
    /// <see langword="true" /> if <c>--force</c> was passed; otherwise, <see langword="false" />. The default is
    /// <see langword="false" />.
    /// </value>
    [OptionParameter("force",
        HelpText = "Overwrites skills that were changed by hand or not installed by shade-kit, without a backup.")]
    public bool Force { get; set; }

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
