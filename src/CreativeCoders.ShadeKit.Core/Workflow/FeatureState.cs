namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Represents the workflow state of a feature that is in a valid state.
/// </summary>
/// <remarks>
/// <see cref="FeatureStateReader" /> creates instances only for a valid state: <see cref="Profile" /> is a profile,
/// <see cref="Phase" /> is a phase, and every entry of <see cref="CompletedSteps" /> is a step of the profile. Record
/// equality compares <see cref="CompletedSteps" /> by reference, not by its entries.
/// </remarks>
/// <param name="Id">The ID of the feature.</param>
/// <param name="Profile">The workflow profile of the feature.</param>
/// <param name="Phase">The phase of the feature.</param>
/// <param name="CompletedSteps">The IDs of the completed steps, in the order of <c>completedSteps</c>.</param>
/// <param name="PlanApproved">A value that indicates whether the development plan is approved.</param>
internal sealed record FeatureState(
    string Id,
    string Profile,
    string Phase,
    IReadOnlyList<string> CompletedSteps,
    bool PlanApproved)
{
    /// <summary>
    /// Determines whether the specified step is completed.
    /// </summary>
    /// <param name="step">The step ID to look for.</param>
    /// <returns><see langword="true" /> if <see cref="CompletedSteps" /> contains <paramref name="step" />, compared
    /// ordinal and case-sensitive; otherwise, <see langword="false" />.</returns>
    public bool IsDone(string step)
    {
        return CompletedSteps.Contains(step, StringComparer.Ordinal);
    }
}
