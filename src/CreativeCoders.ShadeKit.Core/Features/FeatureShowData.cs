using System.Text.Json.Nodes;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the <c>data</c> payload of the <c>feature show</c> envelope.
/// </summary>
/// <param name="Feature">
/// The complete content of <c>feature.json</c>, including fields that SHADE Kit does not know. Its property names are
/// written to JSON exactly as they are stored.
/// </param>
/// <param name="Files">
/// The paths of every file in the feature folder and its subfolders, relative to the repository root, with <c>/</c> as
/// separator, sorted ordinal.
/// </param>
public sealed record FeatureShowData(JsonObject Feature, IReadOnlyList<string> Files);
