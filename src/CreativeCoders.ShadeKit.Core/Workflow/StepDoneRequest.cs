namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Represents the input of <c>step done</c>.
/// </summary>
/// <param name="StartDirectory">
/// The directory to start from, usually the current directory. The repository is located from it.
/// </param>
/// <param name="Step">
/// The ID of the completed step exactly as given on the command line; only the IDs in
/// <see cref="WorkflowDefinition.StepIds" /> are valid.
/// </param>
public sealed record StepDoneRequest(string StartDirectory, string Step);
