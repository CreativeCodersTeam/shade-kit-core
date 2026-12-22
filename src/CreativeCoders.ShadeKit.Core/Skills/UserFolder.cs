namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Provides the profile folder of the current user as .NET reports it.
/// </summary>
/// <remarks>
/// On Linux and macOS, .NET takes the folder from the environment variable <c>HOME</c>. On Windows, it asks the system
/// and ignores environment variables.
/// </remarks>
public sealed class UserFolder : IUserFolder
{
    // What .NET reports on Linux and macOS when the user has no home folder.
    private const string UnixRoot = "/";

    /// <inheritdoc />
    public string? GetPath()
    {
        return ToUsablePath(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    }

    /// <summary>
    /// Checks the path that .NET reports for the user folder.
    /// </summary>
    /// <param name="reportedPath">The path that .NET reports.</param>
    /// <returns>
    /// <paramref name="reportedPath" />, or <see langword="null" /> if it is empty, <c>/</c>, or not absolute and
    /// therefore names no user folder.
    /// </returns>
    internal static string? ToUsablePath(string reportedPath)
    {
        return reportedPath == UnixRoot || !Path.IsPathFullyQualified(reportedPath) ? null : reportedPath;
    }
}
