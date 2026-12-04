namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Represents the input of <see cref="InitService.InitializeAsync" />.
/// </summary>
/// <param name="StartDirectory">The directory <c>init</c> was called from; the repository root is resolved from it.</param>
/// <param name="CliVersion">
/// The SemVer version of the CLI without build metadata, for example <c>1.2.0</c>.
/// </param>
public sealed record InitRequest(string StartDirectory, string CliVersion);
