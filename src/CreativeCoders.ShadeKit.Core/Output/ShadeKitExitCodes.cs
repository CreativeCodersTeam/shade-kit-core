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

    /// <summary>
    /// Gets the exit code of a command that ended with the specified error.
    /// </summary>
    /// <remarks>
    /// Warnings never change the exit code, so a command that succeeded with warnings passes <see langword="null" />.
    /// </remarks>
    /// <param name="error">The error of the envelope, or <see langword="null" /> if the command succeeded.</param>
    /// <returns>
    /// <see cref="Success" /> if <paramref name="error" /> is <see langword="null" />, <see cref="Usage" /> if its code
    /// is <see cref="ShadeKitCodes.UsageError" />; otherwise, <see cref="Failure" />.
    /// </returns>
    public static int For(ShadeKitError? error)
    {
        return error switch
        {
            null => Success,
            { Code: ShadeKitCodes.UsageError } => Usage,
            _ => Failure
        };
    }
}
