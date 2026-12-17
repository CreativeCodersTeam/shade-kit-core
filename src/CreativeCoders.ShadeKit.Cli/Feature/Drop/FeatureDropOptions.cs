using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Feature.Drop;

/// <summary>
/// Represents the command-line options of <c>shade-kit feature drop</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option or a second positional value makes the parser fail. A
/// missing ID also makes the parser fail.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class FeatureDropOptions
{
    /// <summary>
    /// Gets or sets the ID of the feature to delete.
    /// </summary>
    /// <value>The first positional value. The default is <see cref="string.Empty" />.</value>
    [OptionValue(0, IsRequired = true, HelpText = "The ID of the feature to delete.")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value that indicates whether the command deletes the feature without asking.
    /// </summary>
    /// <value>
    /// <see langword="true" /> if <c>--yes</c> was passed; otherwise, <see langword="false" />. The default is
    /// <see langword="false" />.
    /// </value>
    [OptionParameter("yes", HelpText = "Deletes the feature without asking for confirmation.")]
    public bool Yes { get; set; }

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
