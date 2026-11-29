namespace CreativeCoders.ShadeKit.Cli;

/// <summary>
/// Represents information about the running CLI that commands need.
/// </summary>
/// <param name="InformationalVersion">
/// The informational version of the CLI assembly, which may carry build metadata after a <c>+</c>.
/// </param>
public sealed record CliInfo(string InformationalVersion);
