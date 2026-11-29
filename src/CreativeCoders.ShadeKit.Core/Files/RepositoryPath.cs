namespace CreativeCoders.ShadeKit.Core.Files;

/// <summary>
/// Resolves root-relative paths to full paths below a repository root.
/// </summary>
/// <remarks>
/// Every relative path uses <c>/</c> as separator and is relative to the repository root, which is the form used in
/// the output and in the envelope.
/// </remarks>
internal static class RepositoryPath
{
    private const char RelativeSeparator = '/';

    /// <summary>
    /// Resolves the specified relative path to a full path below the specified repository root.
    /// </summary>
    /// <remarks>
    /// The path is normalised before the check, so <c>..</c> segments cannot move it out of the root. Symbolic links
    /// are not resolved here; <see cref="RepositoryLinkGuard" /> checks where they lead before a path is read or
    /// written.
    /// </remarks>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <param name="relativePath">The path relative to <paramref name="root" />, with <c>/</c> as separator.</param>
    /// <returns>The normalised full path of <paramref name="relativePath" />.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="root" /> or <paramref name="relativePath" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">The full path is not below <paramref name="root" />.</exception>
    public static string Resolve(string root, string relativePath)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(relativePath);

        var fullRoot = Path.GetFullPath(root);
        var platformPath = relativePath.Replace(RelativeSeparator, Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(fullRoot, platformPath));

        if (!IsBelow(fullRoot, fullPath))
        {
            throw new InvalidOperationException(
                $"The path '{relativePath}' leaves the repository root '{fullRoot}'.");
        }

        return fullPath;
    }

    /// <summary>
    /// Determines whether the specified full path lies below the specified full directory path.
    /// </summary>
    /// <remarks>The comparison is lexical; symbolic links are not resolved.</remarks>
    /// <param name="fullDirectory">The normalised full path of the directory.</param>
    /// <param name="fullPath">The normalised full path to check.</param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="fullPath" /> is inside <paramref name="fullDirectory" /> and not the
    /// directory itself; otherwise, <see langword="false" />.
    /// </returns>
    public static bool IsBelow(string fullDirectory, string fullPath)
    {
        var relative = Path.GetRelativePath(fullDirectory, fullPath);

        return relative != "."
               && relative != ".."
               && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
               && !Path.IsPathRooted(relative);
    }
}
