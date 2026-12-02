namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the input of <c>feature new</c>.
/// </summary>
/// <param name="StartDirectory">
/// The directory to start from, usually the current directory. The repository is located from it, and a relative file
/// source is resolved against it.
/// </param>
/// <param name="Source">The <c>--source</c> value exactly as given: text, a file path, or a GitHub issue URL.</param>
/// <param name="Title">The <c>--title</c> value, or <see langword="null" /> if the option is not given.</param>
/// <param name="Slug">The <c>--slug</c> value, or <see langword="null" /> if the option is not given.</param>
/// <param name="Profile">The <c>--profile</c> value, or <see langword="null" /> if the option is not given.</param>
public sealed record FeatureNewRequest(
    string StartDirectory,
    string Source,
    string? Title,
    string? Slug,
    string? Profile);
