namespace CreativeCoders.ShadeKit.Cli;

/// <summary>
/// Represents information about the running CLI that commands need.
/// </summary>
/// <param name="Version">
/// The SemVer version of the CLI without build metadata, for example <c>1.2.0-beta.1</c>.
/// </param>
public sealed record CliInfo(string Version) : ICliInfo;
