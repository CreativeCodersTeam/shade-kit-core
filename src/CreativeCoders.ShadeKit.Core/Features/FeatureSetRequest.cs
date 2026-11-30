namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the input of <c>feature set</c>.
/// </summary>
/// <param name="StartDirectory">
/// The directory to start from, usually the current directory. The repository is located from it.
/// </param>
/// <param name="Id">
/// The feature ID exactly as given on the command line. It must match the ID pattern before it is used as a folder name.
/// </param>
public sealed record FeatureSetRequest(string StartDirectory, string Id);
