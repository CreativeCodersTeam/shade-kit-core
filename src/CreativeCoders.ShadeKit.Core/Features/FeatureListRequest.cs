namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the input of <c>feature list</c>.
/// </summary>
/// <param name="StartDirectory">
/// The directory to start from, usually the current directory. The repository is located from it.
/// </param>
/// <param name="Phases">
/// The value of <c>--phase</c> exactly as given on the command line, a comma-separated list of phases; or
/// <see langword="null" /> if the option is not given.
/// </param>
/// <param name="Active">
/// <see langword="true" /> if <c>--active</c> is given, which leaves out features in the phase <c>done</c>; otherwise,
/// <see langword="false" />.
/// </param>
public sealed record FeatureListRequest(string StartDirectory, string? Phases, bool Active);
