using CreativeCoders.ShadeKit.Core.Features.Sources;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the current feature of a repository by its ID.
/// </summary>
/// <param name="Id">The ID of the current feature, or <see langword="null" /> if there is no current feature.</param>
/// <param name="ResolvedBy">
/// One of the enumeration values that specifies how the current feature was resolved; <see cref="Features.ResolvedBy.None" />
/// if <paramref name="Id" /> is <see langword="null" />.
/// </param>
public sealed record CurrentFeatureRef(string? Id, ResolvedBy ResolvedBy);

/// <summary>
/// Represents the <c>data</c> payload of the <c>feature new</c> envelope.
/// </summary>
/// <param name="Id">The ID of the new feature.</param>
/// <param name="Title">The title of the new feature.</param>
/// <param name="Profile">The workflow profile of the new feature.</param>
/// <param name="SourceKind">One of the enumeration values that specifies the kind of the source.</param>
/// <param name="Path">The folder of the new feature relative to the repository root, for example
/// <c>.shadekit/features/&lt;id&gt;</c>.</param>
/// <param name="Files">The written files relative to the repository root, in the order they were written.</param>
/// <param name="SuggestedBranch">The suggested branch name, <c>feature/&lt;id&gt;</c>.</param>
/// <param name="Current">The current feature after the run.</param>
public sealed record FeatureNewData(
    string Id,
    string Title,
    string Profile,
    FeatureSourceKind SourceKind,
    string Path,
    IReadOnlyList<string> Files,
    string SuggestedBranch,
    CurrentFeatureRef Current);
