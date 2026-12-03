using System.Text.Json.Nodes;
using CreativeCoders.ShadeKit.Core.Features;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Represents an entry that a writing workflow command appends to the <c>history</c> of <c>feature.json</c>.
/// </summary>
/// <remarks>
/// Only the fields of the <see cref="Action" /> are written: <see cref="From" /> and <see cref="To" /> for
/// <see cref="ActionEnter" /> and <see cref="ActionApprove" />, <see cref="Step" /> for <see cref="ActionStep" />, and
/// <see cref="RemovedSteps" /> for <see cref="ActionResetPlanApproval" />. The time and the git user are not part of
/// the entry, because all entries of one call share them; <see cref="ToJson" /> takes them.
/// </remarks>
/// <param name="Action">The action of the entry, one of the <c>Action…</c> constants.</param>
/// <param name="From">The phase before the change, for <see cref="ActionEnter" /> and <see cref="ActionApprove" />.</param>
/// <param name="To">The phase after the change, for <see cref="ActionEnter" /> and <see cref="ActionApprove" />.</param>
/// <param name="Step">The completed step ID, for <see cref="ActionStep" />.</param>
/// <param name="RemovedSteps">
/// The step IDs removed from <c>completedSteps</c>, for <see cref="ActionResetPlanApproval" />;
/// <see langword="null" /> is written as an empty array.
/// </param>
internal sealed record HistoryEntry(
    string Action,
    string? From = null,
    string? To = null,
    string? Step = null,
    IReadOnlyList<string>? RemovedSteps = null)
{
    /// <summary>
    /// The action of an entry that records entering phase <see cref="WorkflowDefinition.PhaseSpec" />.
    /// </summary>
    public const string ActionEnter = "enter";

    /// <summary>
    /// The action of an entry that records the human's approval of a phase change to
    /// <see cref="WorkflowDefinition.PhaseImplement" /> or <see cref="WorkflowDefinition.PhaseDone" />.
    /// </summary>
    public const string ActionApprove = "approve";

    /// <summary>
    /// The action of an entry that records a completed step.
    /// </summary>
    public const string ActionStep = "step";

    /// <summary>
    /// The action of an entry that records the approval of the development plan.
    /// </summary>
    public const string ActionApprovePlan = "approve-plan";

    /// <summary>
    /// The action of an entry that records the reset of the plan approval.
    /// </summary>
    public const string ActionResetPlanApproval = "reset-plan-approval";

    /// <summary>
    /// Creates the JSON object of the entry as it is written to <c>history</c>.
    /// </summary>
    /// <remarks>
    /// The properties are <c>at</c>, <c>by</c>, <c>action</c>, and then the fields of the action, in this order.
    /// <c>at</c> is written in ISO 8601 with its offset, for example <c>2026-12-02T10:00:00+01:00</c>.
    /// </remarks>
    /// <param name="at">The local time of the call; it is cut to whole seconds and keeps its offset.</param>
    /// <param name="by">The git user who made the call, or <see langword="null" /> if the git user is not set.</param>
    /// <returns>A new JSON object with the entry.</returns>
    /// <exception cref="InvalidOperationException"><see cref="Action" /> is not one of the <c>Action…</c>
    /// constants.</exception>
    public JsonObject ToJson(DateTimeOffset at, FeatureActor? by)
    {
        var json = new JsonObject
        {
            ["at"] = JsonValue.Create(FeatureDocument.ToWholeSeconds(at)),
            ["by"] = by is null ? null : new JsonObject { ["name"] = by.Name, ["email"] = by.Email },
            ["action"] = Action
        };

        switch (Action)
        {
            case ActionEnter or ActionApprove:
                json["from"] = From;
                json["to"] = To;
                break;
            case ActionStep:
                json["step"] = Step;
                break;
            case ActionApprovePlan:
                break;
            case ActionResetPlanApproval:
                json["removedSteps"] = new JsonArray((RemovedSteps ?? []).Select(step => (JsonNode?)step).ToArray());
                break;
            default:
                throw new InvalidOperationException($"'{Action}' is not a history action.");
        }

        return json;
    }
}
