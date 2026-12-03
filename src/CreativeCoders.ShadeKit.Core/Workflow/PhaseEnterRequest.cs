namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Represents the input of <c>phase enter</c>.
/// </summary>
/// <param name="StartDirectory">
/// The directory to start from, usually the current directory. The repository is located from it.
/// </param>
/// <param name="Phase">
/// The phase to enter exactly as given on the command line; only <c>spec</c>, <c>implement</c>, and <c>done</c> are
/// valid.
/// </param>
public sealed record PhaseEnterRequest(string StartDirectory, string Phase);
