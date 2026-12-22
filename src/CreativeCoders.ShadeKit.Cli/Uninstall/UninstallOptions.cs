using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Uninstall;

/// <summary>
/// Represents the command-line options of <c>shade-kit uninstall</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option or a positional value makes the parser fail. A missing
/// <c>--agent</c> also makes the parser fail; a missing value and unknown agents reach the service, which reports them
/// as a usage error.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class UninstallOptions
{
    /// <summary>
    /// Gets or sets the agents whose skills the command removes.
    /// </summary>
    /// <value>
    /// The value of <c>--agent</c> exactly as given, or <see langword="null" /> if <c>--agent</c> was passed without a
    /// value.
    /// </value>
    [OptionParameter("agent", IsRequired = true,
        HelpText = "The agents, separated by commas: antigravity, claude, codex, copilot.")]
    public string? Agent { get; set; }

    /// <summary>
    /// Gets or sets a value that indicates whether the command removes skills even if they were changed by hand or
    /// replaced.
    /// </summary>
    /// <value>
    /// <see langword="true" /> if <c>--force</c> was passed; otherwise, <see langword="false" />. The default is
    /// <see langword="false" />.
    /// </value>
    [OptionParameter("force",
        HelpText = "Removes skills even if they were changed by hand or replaced, without a backup.")]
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
