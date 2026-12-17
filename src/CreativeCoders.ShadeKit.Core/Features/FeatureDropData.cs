namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the <c>data</c> payload of the <c>feature drop</c> envelope.
/// </summary>
/// <param name="Id">The ID of the dropped feature.</param>
/// <param name="Title">
/// The title of the dropped feature, or <see langword="null" /> if its folder did not hold a valid feature.
/// </param>
/// <param name="Phase">
/// The phase of the dropped feature, or <see langword="null" /> if its folder did not hold a valid feature.
/// </param>
/// <param name="Path">The path of the deleted folder relative to the repository root.</param>
/// <param name="Files">
/// The files that the folder held before it was deleted, relative to the repository root and sorted ordinal.
/// </param>
/// <param name="PointerRemoved">
/// <see langword="true" /> if the pointer file named the feature and was deleted; otherwise, <see langword="false" />.
/// </param>
public sealed record FeatureDropData(
    string Id,
    string? Title,
    string? Phase,
    string Path,
    IReadOnlyList<string> Files,
    bool PointerRemoved);
