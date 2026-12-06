namespace CreativeCoders.ShadeKit.Core.Versions;

/// <summary>
/// Provides the number of the CLI contract that this build of <c>shade-kit</c> implements.
/// </summary>
/// <remarks>
/// The CLI contract is the set of commands, options, JSON envelopes, codes, and exit codes that the skills rely on.
/// <c>shade-kit version</c> reports the number so that a skill can check that the installed CLI fits it. The number
/// changes only when the contract changes in a way that skills written for the old number would break on; it is
/// independent of the SemVer version of the CLI.
/// </remarks>
public static class CliContract
{
    /// <summary>
    /// The number of the CLI contract that this build implements.
    /// </summary>
    public const int Current = 1;
}
