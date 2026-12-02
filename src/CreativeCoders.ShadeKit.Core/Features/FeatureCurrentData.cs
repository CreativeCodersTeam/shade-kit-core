using System.Diagnostics.CodeAnalysis;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Specifies how the current feature was resolved.
/// </summary>
public enum ResolvedBy
{
    /// <summary>
    /// The part of the current branch name after the last <c>/</c> names a valid feature.
    /// </summary>
    Branch,

    /// <summary>
    /// The branch names no valid feature, and the pointer file names a valid feature.
    /// </summary>
    [SuppressMessage("Naming", "CA1720:Identifier contains type name",
        Justification = "The value names the pointer file and is written as 'pointer' to JSON (spec §6.4).")]
    Pointer,

    /// <summary>
    /// Neither the branch nor the pointer file names a valid feature; there is no current feature.
    /// </summary>
    None
}

/// <summary>
/// Represents the identifying fields of a feature.
/// </summary>
/// <param name="Id">The ID of the feature.</param>
/// <param name="Title">The title of the feature.</param>
/// <param name="Profile">The workflow profile of the feature.</param>
/// <param name="Phase">The phase of the feature.</param>
public sealed record FeatureSummary(string Id, string Title, string Profile, string Phase);

/// <summary>
/// Represents the <c>data</c> payload of the <c>feature current</c> envelope.
/// </summary>
/// <param name="Feature">The current feature, or <see langword="null" /> if there is no current feature.</param>
/// <param name="ResolvedBy">
/// One of the enumeration values that specifies how the current feature was resolved; <see cref="Features.ResolvedBy.None" />
/// if <paramref name="Feature" /> is <see langword="null" />.
/// </param>
public sealed record FeatureCurrentData(FeatureSummary? Feature, ResolvedBy ResolvedBy);
