using System.Text.Json;
using System.Text.Json.Nodes;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Represents the result of reading the workflow state of a feature.
/// </summary>
/// <param name="State">
/// The workflow state, or <see langword="null" /> if the feature is not in a valid state.
/// </param>
/// <param name="Error">
/// A <see cref="ShadeKitCodes.FeatureInvalid" /> error that names the first broken field, or <see langword="null" /> if
/// the feature is in a valid state.
/// </param>
internal sealed record FeatureStateResult(FeatureState? State, ShadeKitError? Error);

/// <summary>
/// Reads the workflow state of a stored feature and refuses a state that is not valid.
/// </summary>
/// <remarks>
/// A feature is in a valid state if <c>profile</c> is a profile, <c>phase</c> is a phase, <c>completedSteps</c> is an
/// array of strings that are each a step ID of the feature's profile, <c>planApproved</c> is a boolean, and
/// <c>history</c> is an array. The entries of <c>history</c> are not checked. The fields are checked in this order, and
/// the error names the first broken one.
/// </remarks>
internal static class FeatureStateReader
{
    private const string CompletedStepsField = "completedSteps";

    private const string PlanApprovedField = "planApproved";

    private const string HistoryField = "history";

    /// <summary>
    /// Reads the workflow state of the specified feature.
    /// </summary>
    /// <param name="feature">The feature whose workflow state is read.</param>
    /// <returns>
    /// A result with the workflow state if <paramref name="feature" /> is in a valid state; otherwise, a result with a
    /// <see cref="ShadeKitCodes.FeatureInvalid" /> error that names the first broken field.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="feature" /> is <see langword="null" />.</exception>
    public static FeatureStateResult Read(StoredFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);

        if (!WorkflowDefinition.IsProfile(feature.Profile))
        {
            return Invalid(feature, "profile", $"is not one of {Quote(WorkflowDefinition.Profiles)}");
        }

        if (!WorkflowDefinition.IsPhase(feature.Phase))
        {
            return Invalid(feature, "phase", $"is not one of {Quote(WorkflowDefinition.Phases)}");
        }

        var content = feature.Content;

        if (!TryReadCompletedSteps(content, feature.Profile, out var completedSteps, out var stepsProblem))
        {
            return Invalid(feature, CompletedStepsField, stepsProblem);
        }

        if (!TryReadPlanApproved(content, out var planApproved, out var planApprovedProblem))
        {
            return Invalid(feature, PlanApprovedField, planApprovedProblem);
        }

        if (!content.TryGetPropertyValue(HistoryField, out var history))
        {
            return Invalid(feature, HistoryField, "is missing");
        }

        if (history is not JsonArray)
        {
            return Invalid(feature, HistoryField, "is not an array");
        }

        var state = new FeatureState(feature.Id, feature.Profile, feature.Phase, completedSteps, planApproved);

        return new FeatureStateResult(state, null);
    }

    private static bool TryReadCompletedSteps(JsonObject content, string profile,
        out IReadOnlyList<string> completedSteps, out string problem)
    {
        completedSteps = [];
        problem = string.Empty;

        if (!content.TryGetPropertyValue(CompletedStepsField, out var node))
        {
            problem = "is missing";

            return false;
        }

        if (node is not JsonArray entries)
        {
            problem = "is not an array";

            return false;
        }

        var profileSteps = WorkflowDefinition.StepsOf(profile);
        var steps = new List<string>(entries.Count);

        foreach (var entry in entries)
        {
            if (entry is not JsonValue value || value.GetValueKind() != JsonValueKind.String)
            {
                problem = "has an entry that is not a string";

                return false;
            }

            var step = value.GetValue<string>();

            if (!WorkflowDefinition.IsStepId(step))
            {
                problem = $"has the entry '{step}', which is not a step ID";

                return false;
            }

            if (!profileSteps.Any(profileStep => string.Equals(profileStep.Step, step, StringComparison.Ordinal)))
            {
                problem = $"has the entry '{step}', which is not a step of the profile '{profile}'";

                return false;
            }

            steps.Add(step);
        }

        completedSteps = steps.AsReadOnly();

        return true;
    }

    private static bool TryReadPlanApproved(JsonObject content, out bool planApproved, out string problem)
    {
        planApproved = false;
        problem = string.Empty;

        if (!content.TryGetPropertyValue(PlanApprovedField, out var node))
        {
            problem = "is missing";

            return false;
        }

        if (node is not JsonValue value || value.GetValueKind() is not (JsonValueKind.True or JsonValueKind.False))
        {
            problem = "is not a boolean";

            return false;
        }

        planApproved = value.GetValue<bool>();

        return true;
    }

    private static FeatureStateResult Invalid(StoredFeature feature, string field, string problem)
    {
        var error = new ShadeKitError(ShadeKitCodes.FeatureInvalid,
            $"The feature '{feature.Id}' is not in a valid state: the field '{field}' {problem}.");

        return new FeatureStateResult(null, error);
    }

    private static string Quote(IEnumerable<string> values)
    {
        return string.Join(", ", values.Select(value => $"'{value}'"));
    }
}
