namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Represents the input of <see cref="InitService.InitializeAsync" />.
/// </summary>
/// <param name="StartDirectory">The directory <c>init</c> was called from; the repository root is resolved from it.</param>
/// <param name="CliInformationalVersion">
/// The informational version of the CLI, which may carry build metadata after a <c>+</c>.
/// </param>
public sealed record InitRequest(string StartDirectory, string CliInformationalVersion);
