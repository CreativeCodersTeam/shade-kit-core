namespace CreativeCoders.ShadeKit.Core.Output;

/// <summary>
/// Provides the process exit codes of SHADE Kit commands.
/// </summary>
public static class ShadeKitExitCodes
{
    /// <summary>
    /// The exit code of a command that succeeded, with or without warnings.
    /// </summary>
    public const int Success = 0;

    /// <summary>
    /// The exit code of a command that failed with an error other than <see cref="ShadeKitCodes.UsageError" />.
    /// </summary>
    public const int Failure = 1;

    /// <summary>
    /// The exit code of a command that failed with <see cref="ShadeKitCodes.UsageError" />.
    /// </summary>
    public const int Usage = 2;
}
