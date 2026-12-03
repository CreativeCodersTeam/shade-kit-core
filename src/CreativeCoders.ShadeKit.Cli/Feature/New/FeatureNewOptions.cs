using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.Feature.New;

/// <summary>
/// Represents the command-line options of <c>shade-kit feature new</c>.
/// </summary>
/// <remarks>
/// Every argument must match an option, so an unknown option makes the parser fail. A missing <c>--source</c> also
/// makes the parser fail; an empty value reaches the service, which reports it as a usage error.
/// </remarks>
[Options(AllArgsMustMatch = true)]
public sealed class FeatureNewOptions
{
    /// <summary>
    /// Gets or sets the source of the feature: a text, the path of a file, or the URL of a GitHub issue.
    /// </summary>
    /// <value>
    /// The value of <c>--source</c>, or <see langword="null" /> if <c>--source</c> was passed without a value.
    /// </value>
    [OptionParameter("source", IsRequired = true,
        HelpText = "The source of the feature: a text, a file path, or a GitHub issue URL.")]
    public string? Source { get; set; }

    /// <summary>
    /// Gets or sets the title that replaces the title derived from the source.
    /// </summary>
    /// <value>The value of <c>--title</c>, or <see langword="null" /> if it was not passed.</value>
    [OptionParameter("title", HelpText = "The title of the feature instead of the one derived from the source.")]
    public string? Title { get; set; }

    /// <summary>
    /// Gets or sets the slug that replaces the slug derived from the title.
    /// </summary>
    /// <value>The value of <c>--slug</c>, or <see langword="null" /> if it was not passed.</value>
    [OptionParameter("slug", HelpText = "The slug of the feature ID instead of the one derived from the title.")]
    public string? Slug { get; set; }

    /// <summary>
    /// Gets or sets the profile of the feature.
    /// </summary>
    /// <value>
    /// The value of <c>--profile</c>, or <see langword="null" /> if it was not passed, in which case the default
    /// profile of the configuration applies.
    /// </value>
    [OptionParameter("profile", HelpText = "The profile of the feature: feature or bugfix.")]
    public string? Profile { get; set; }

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
