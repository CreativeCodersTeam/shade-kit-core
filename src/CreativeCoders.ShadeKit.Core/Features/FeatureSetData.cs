using System.Diagnostics.CodeAnalysis;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the <c>data</c> payload of the <c>feature set</c> envelope.
/// </summary>
/// <param name="Id">The ID of the feature that the pointer file now names.</param>
/// <param name="Pointer">
/// The path of the pointer file relative to the repository root, <c>.shadekit/features/current-feature.json</c>.
/// </param>
[SuppressMessage("Naming", "CA1720:Identifier contains type name",
    Justification = "The property names the pointer file and is written as 'pointer' to JSON (spec §6.4).")]
public sealed record FeatureSetData(string Id, string Pointer);
