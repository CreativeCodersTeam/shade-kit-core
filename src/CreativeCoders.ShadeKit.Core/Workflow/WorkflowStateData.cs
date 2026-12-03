using System.Text.Json.Nodes;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Represents the <c>data</c> payload of the envelopes of the writing commands <c>step done</c>, <c>plan approve</c>,
/// and <c>phase enter</c>.
/// </summary>
/// <param name="Id">The ID of the feature that was changed.</param>
/// <param name="Phase">The phase of the feature after the call.</param>
/// <param name="CompletedSteps">The completed step IDs of the feature after the call, in the order of
/// <c>completedSteps</c>.</param>
/// <param name="PlanApproved">
/// <see langword="true" /> if the development plan of the feature is approved after the call; otherwise,
/// <see langword="false" />.
/// </param>
/// <param name="History">
/// Only the <c>history</c> entries that this call appended, in order, exactly as they were written to
/// <c>feature.json</c>.
/// </param>
public sealed record WorkflowStateData(
    string Id,
    string Phase,
    IReadOnlyList<string> CompletedSteps,
    bool PlanApproved,
    IReadOnlyList<JsonObject> History);
