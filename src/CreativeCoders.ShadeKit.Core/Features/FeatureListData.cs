namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents one feature in the <c>data</c> payload of the <c>feature list</c> envelope.
/// </summary>
/// <param name="Id">The ID of the feature.</param>
/// <param name="Title">The title of the feature.</param>
/// <param name="Profile">The workflow profile of the feature.</param>
/// <param name="Phase">The phase of the feature.</param>
/// <param name="CreatedAt">The value of <c>createdAt</c> exactly as it is written in <c>feature.json</c>.</param>
/// <param name="IsCurrent">
/// <see langword="true" /> if the feature is the current feature, whether the branch or the pointer file names it;
/// otherwise, <see langword="false" />.
/// </param>
public sealed record FeatureListItem(
    string Id,
    string Title,
    string Profile,
    string Phase,
    string CreatedAt,
    bool IsCurrent);

/// <summary>
/// Represents the <c>data</c> payload of the <c>feature list</c> envelope.
/// </summary>
/// <param name="Features">
/// The valid features that match the filter, sorted by the point in time of <c>createdAt</c> ascending, then by ID
/// (ordinal).
/// </param>
public sealed record FeatureListData(IReadOnlyList<FeatureListItem> Features);
