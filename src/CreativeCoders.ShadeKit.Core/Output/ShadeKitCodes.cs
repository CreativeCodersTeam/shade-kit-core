namespace CreativeCoders.ShadeKit.Core.Output;

/// <summary>
/// Provides the kebab-case error and warning codes that commands report in the JSON envelope.
/// </summary>
/// <remarks>
/// Every error code except <see cref="UsageError" /> ends a command with <see cref="ShadeKitExitCodes.Failure" />;
/// <see cref="UsageError" /> ends it with <see cref="ShadeKitExitCodes.Usage" />. The warning code
/// <see cref="ManagedSectionMalformed" /> does not change the exit code.
/// </remarks>
public static class ShadeKitCodes
{
    /// <summary>
    /// The error code reported when the working directory is not inside a git working tree.
    /// </summary>
    public const string NotAGitRepo = "not-a-git-repo";

    /// <summary>
    /// The error code reported when the working directory belongs to a bare repository.
    /// </summary>
    public const string BareRepo = "bare-repo";

    /// <summary>
    /// The error code reported when the working directory is inside the <c>.git</c> directory.
    /// </summary>
    public const string InsideGitDir = "inside-git-dir";

    /// <summary>
    /// The error code reported when the git executable cannot be found or started.
    /// </summary>
    public const string GitNotFound = "git-not-found";

    /// <summary>
    /// The error code reported when a file or directory cannot be read or written.
    /// </summary>
    public const string IoError = "io-error";

    /// <summary>
    /// The error code reported when the command line is invalid.
    /// </summary>
    public const string UsageError = "usage-error";

    /// <summary>
    /// The warning code reported when the markers of a managed section are malformed.
    /// </summary>
    public const string ManagedSectionMalformed = "managed-section-malformed";
}
