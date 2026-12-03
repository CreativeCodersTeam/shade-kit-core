using System.Text.Json.Nodes;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Writes a new workflow state into the content of a <c>feature.json</c> file.
/// </summary>
/// <remarks>
/// Only <c>phase</c>, <c>completedSteps</c>, <c>planApproved</c>, and <c>history</c> are changed. All other fields,
/// including fields that SHADE Kit does not know, keep their values, and every existing field keeps its position.
/// </remarks>
internal static class FeatureStateUpdate
{
    /// <summary>
    /// Applies the specified workflow state and history entries to the specified <c>feature.json</c> content in place.
    /// </summary>
    /// <remarks>
    /// <c>phase</c> and <c>planApproved</c> are set from <paramref name="newState" />, <c>completedSteps</c> is replaced
    /// by a new array of <see cref="FeatureState.CompletedSteps" />, and <paramref name="newEntries" /> are appended to
    /// <c>history</c> after its existing entries. <see cref="FeatureState.Id" /> and <see cref="FeatureState.Profile" />
    /// are not written. A missing or broken <c>history</c> is detected before anything is changed; an entry that already
    /// has a parent is detected only when it is appended, so the content is then partly changed and must be discarded.
    /// </remarks>
    /// <param name="content">
    /// The content of <c>feature.json</c>, in a state that <see cref="FeatureStateReader" /> accepted, so <c>history</c>
    /// is an array.
    /// </param>
    /// <param name="newState">The new workflow state.</param>
    /// <param name="newEntries">
    /// The history entries to append, in order, as <see cref="HistoryEntry.ToJson" /> creates them; they are added
    /// themselves, not copies.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="content" />, <paramref name="newState" />, or <paramref name="newEntries" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// <c>history</c> is missing or is not an array, or an entry of <paramref name="newEntries" /> already has a parent.
    /// </exception>
    public static void Apply(JsonObject content, FeatureState newState, IReadOnlyList<JsonObject> newEntries)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(newState);
        ArgumentNullException.ThrowIfNull(newEntries);

        var history = content["history"] as JsonArray
                      ?? throw new InvalidOperationException("The field 'history' is missing or is not an array.");

        content["phase"] = newState.Phase;
        content["completedSteps"] = new JsonArray(newState.CompletedSteps.Select(step => (JsonNode?)step).ToArray());
        content["planApproved"] = newState.PlanApproved;

        foreach (var entry in newEntries)
        {
            history.Add(entry);
        }
    }
}
