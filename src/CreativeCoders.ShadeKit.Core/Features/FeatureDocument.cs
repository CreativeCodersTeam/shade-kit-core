using System.Text.Json;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the content of the <c>feature.json</c> file of a feature.
/// </summary>
/// <remarks>
/// Serialized with <see cref="ShadeKitJson" />, the properties are written in declaration order with camelCase names,
/// which is the shape of <c>feature.json</c>. <see cref="CreatedAt" /> is written in ISO 8601 with its offset, for
/// example <c>2026-11-29T14:15:00+01:00</c>.
/// </remarks>
/// <param name="SchemaVersion">The version of the <c>feature.json</c> format.</param>
/// <param name="Id">The ID of the feature, which is also the name of its folder.</param>
/// <param name="Title">The title of the feature.</param>
/// <param name="Profile">The workflow profile of the feature.</param>
/// <param name="Source">The source from which the feature was created.</param>
/// <param name="CreatedAt">The local time at which the feature was created.</param>
/// <param name="CreatedBy">The git user who created the feature.</param>
/// <param name="Phase">The phase of the feature.</param>
/// <param name="CompletedSteps">The IDs of the workflow steps that are completed.</param>
/// <param name="PlanApproved">A value that indicates whether the development plan is approved.</param>
/// <param name="History">The history entries of the feature.</param>
public sealed record FeatureDocument(
    int SchemaVersion,
    string Id,
    string Title,
    string Profile,
    FeatureSourceRecord Source,
    DateTimeOffset CreatedAt,
    FeatureActor CreatedBy,
    string Phase,
    IReadOnlyList<string> CompletedSteps,
    bool PlanApproved,
    IReadOnlyList<JsonElement> History)
{
    /// <summary>
    /// The version of the <c>feature.json</c> format that this version of SHADE Kit writes and reads.
    /// </summary>
    internal const int CurrentSchemaVersion = 1;

    /// <summary>
    /// The phase of a feature that was just created.
    /// </summary>
    internal const string InitialPhase = "new";

    /// <summary>
    /// Creates the document of a new feature.
    /// </summary>
    /// <remarks>
    /// The new feature has schema version 1, the phase <c>new</c>, no completed steps, no approved plan, and an empty
    /// history. <paramref name="createdAt" /> is cut to whole seconds and keeps its offset.
    /// </remarks>
    /// <param name="id">The ID of the feature.</param>
    /// <param name="title">The title of the feature.</param>
    /// <param name="profile">The workflow profile of the feature.</param>
    /// <param name="kind">The kind of the source.</param>
    /// <param name="sourceValue">
    /// <see langword="null" /> for a text source, the path as given for a file source, or the canonical issue URL for
    /// an issue source.
    /// </param>
    /// <param name="createdAt">The local time at which the feature is created.</param>
    /// <param name="createdBy">The git user who creates the feature.</param>
    /// <returns>The document of the new feature.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="title" />, <paramref name="profile" />, or <paramref name="createdBy" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="id" /> does not match the ID pattern, or <paramref name="sourceValue" /> is not
    /// <see langword="null" /> for a text source or is <see langword="null" /> for a file or issue source.
    /// </exception>
    public static FeatureDocument CreateNew(string id, string title, string profile, FeatureSourceKind kind,
        string? sourceValue, DateTimeOffset createdAt, FeatureActor createdBy)
    {
        if (!FeatureIds.IsValid(id))
        {
            throw new ArgumentException($"The feature ID '{id}' does not match the ID pattern.", nameof(id));
        }

        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(createdBy);

        if ((kind == FeatureSourceKind.Text) != (sourceValue is null))
        {
            throw new ArgumentException(
                "The source value must be null for a text source and must be set for a file or issue source.",
                nameof(sourceValue));
        }

        return new FeatureDocument(
            CurrentSchemaVersion,
            id,
            title,
            profile,
            new FeatureSourceRecord(ShadeKitJson.ToOutputName(kind), sourceValue),
            ToWholeSeconds(createdAt),
            createdBy,
            InitialPhase,
            CompletedSteps: [],
            PlanApproved: false,
            History: []);
    }

    /// <summary>
    /// Cuts the specified time to whole seconds, as <c>feature.json</c> stores every time.
    /// </summary>
    /// <param name="value">The time to cut.</param>
    /// <returns><paramref name="value" /> without the fraction of its second, with the same offset.</returns>
    internal static DateTimeOffset ToWholeSeconds(DateTimeOffset value)
    {
        return value.AddTicks(-(value.Ticks % TimeSpan.TicksPerSecond));
    }
}

/// <summary>
/// Represents the source of a feature in <c>feature.json</c>.
/// </summary>
/// <param name="Kind">The camelCase name of the source kind: <c>text</c>, <c>file</c>, or <c>issue</c>.</param>
/// <param name="Value">
/// <see langword="null" /> for a text source, the path as given for a file source, or the canonical issue URL for an
/// issue source.
/// </param>
public sealed record FeatureSourceRecord(string Kind, string? Value);

/// <summary>
/// Represents a person in <c>feature.json</c>, as git knows them.
/// </summary>
/// <param name="Name">The value of the git setting <c>user.name</c>.</param>
/// <param name="Email">The value of the git setting <c>user.email</c>.</param>
public sealed record FeatureActor(string Name, string Email);
