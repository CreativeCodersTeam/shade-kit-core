namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the input of <c>feature show</c>.
/// </summary>
/// <param name="StartDirectory">
/// The directory to start from, usually the current directory. The repository is located from it.
/// </param>
/// <param name="Id">
/// The feature ID exactly as given on the command line, or <see langword="null" /> if it is not given, which shows the
/// current feature.
/// </param>
public sealed record FeatureShowRequest(string StartDirectory, string? Id);
