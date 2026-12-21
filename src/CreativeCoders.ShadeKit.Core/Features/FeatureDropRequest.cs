namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the input of <c>feature drop</c>.
/// </summary>
/// <param name="StartDirectory">
/// The directory to start from, usually the current directory. The repository is located from it.
/// </param>
/// <param name="Id">
/// The feature ID exactly as given on the command line. It must match the ID pattern before it is used as a folder name.
/// </param>
/// <param name="Confirmed">
/// <see langword="true" /> to delete without asking (<c>--yes</c>); otherwise, <see langword="false" />.
/// </param>
/// <param name="AllowPrompt">
/// <see langword="true" /> to ask the human when <paramref name="Confirmed" /> is <see langword="false" />; otherwise,
/// <see langword="false" />, which makes a run that is not confirmed fail without a question.
/// </param>
public sealed record FeatureDropRequest(string StartDirectory, string Id, bool Confirmed, bool AllowPrompt);
