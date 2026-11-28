namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Represents a uniquely named temporary directory that is deleted recursively when disposed.
/// </summary>
/// <remarks>
/// All temporary directories are created below <see cref="BasePath"/>. The first use of this type sets the
/// <c>GIT_CEILING_DIRECTORIES</c> environment variable of the test process to <see cref="BasePath"/>, so that
/// every git and CLI child process inherits it and git never discovers a repository above the temporary base.
/// </remarks>
internal sealed class TempDirectory : IDisposable
{
    /// <summary>
    /// The name of the environment variable that stops git from searching for a repository above a directory.
    /// </summary>
    public const string GitCeilingDirectoriesVariable = "GIT_CEILING_DIRECTORIES";

    private const string DirectoryNamePrefix = "shade-kit-it-";

    static TempDirectory()
    {
        BasePath = ResolveRealPath(System.IO.Path.GetTempPath());
        Environment.SetEnvironmentVariable(GitCeilingDirectoriesVariable, BasePath);
    }

    private TempDirectory(string path)
    {
        Path = path;
    }

    /// <summary>
    /// Gets the resolved real path of the directory that contains all temporary directories.
    /// </summary>
    /// <value>The temporary base directory, with all symbolic links resolved.</value>
    public static string BasePath { get; }

    /// <summary>
    /// Gets the resolved real path of the temporary directory.
    /// </summary>
    /// <value>The absolute path, with all symbolic links resolved (for example <c>/private/var/...</c> on macOS).</value>
    public string Path { get; }

    /// <summary>
    /// Creates a new, empty temporary directory below <see cref="BasePath"/>.
    /// </summary>
    /// <returns>The created temporary directory.</returns>
    public static TempDirectory Create()
    {
        var path = System.IO.Path.Combine(BasePath, DirectoryNamePrefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);

        return new TempDirectory(path);
    }

    /// <summary>
    /// Deletes the temporary directory and everything in it, including read-only files.
    /// </summary>
    public void Dispose()
    {
        if (!Directory.Exists(Path))
        {
            return;
        }

        ClearReadOnlyAttributes(new DirectoryInfo(Path));
        Directory.Delete(Path, recursive: true);
    }

    private static void ClearReadOnlyAttributes(DirectoryInfo directory)
    {
        foreach (var entry in directory.EnumerateFileSystemInfos("*", SearchOption.AllDirectories))
        {
            if (entry.LinkTarget is null && entry.Attributes.HasFlag(FileAttributes.ReadOnly))
            {
                entry.Attributes &= ~FileAttributes.ReadOnly;
            }
        }
    }

    private static string ResolveRealPath(string path)
    {
        var fullPath = System.IO.Path.GetFullPath(path);
        var root = System.IO.Path.GetPathRoot(fullPath) ?? string.Empty;
        var segments = fullPath[root.Length..]
            .Split(System.IO.Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);

        var current = root;
        foreach (var segment in segments)
        {
            current = System.IO.Path.Combine(current, segment);

            var target = new DirectoryInfo(current).ResolveLinkTarget(returnFinalTarget: true);
            if (target is not null)
            {
                current = ResolveRealPath(target.FullName);
            }
        }

        return current;
    }
}
