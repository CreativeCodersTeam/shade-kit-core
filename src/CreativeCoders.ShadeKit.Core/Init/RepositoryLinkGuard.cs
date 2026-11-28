using System.IO.Abstractions;

namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Checks that a path below a repository root does not lead out of the root through symbolic links.
/// </summary>
/// <remarks>
/// The path is followed from the root, one existing part at a time. Each part that is a link, the file itself or a
/// directory on the way to it, is replaced by its target, and the target path is checked again from the root, so a
/// chain of links and a link below a linked directory are followed to where they really lead. A link may point
/// anywhere inside the root, including the root itself. The root itself is not checked: it is the path that git
/// reports for the working tree.
/// </remarks>
/// <param name="fileSystem">The file system that holds the repository.</param>
internal sealed class RepositoryLinkGuard(IFileSystem fileSystem)
{
    // The number of links that are followed before the path counts as a link loop, as MAXSYMLINKS on Linux.
    private const int MaxLinksToFollow = 40;

    /// <summary>
    /// Ensures that every symbolic link on the way from the specified root to the specified path, including the path
    /// itself, leads to a location inside the root.
    /// </summary>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <param name="fullPath">
    /// The normalised full path below <paramref name="root" />, as <see cref="ShadeKitPaths.Resolve" /> returns it. It
    /// does not need to exist.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="root" /> or <paramref name="fullPath" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="fullPath" /> is not below <paramref name="root" />.</exception>
    /// <exception cref="IOException">
    /// A link leads to a location outside <paramref name="root" />, or more than 40 links have to be followed; the
    /// message names the link by its path relative to <paramref name="root" />.
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">A link cannot be read because access is denied.</exception>
    public void EnsureInsideRoot(string root, string fullPath)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(fullPath);

        var fullRoot = Path.GetFullPath(root);
        if (!ShadeKitPaths.IsBelow(fullRoot, fullPath))
        {
            throw new ArgumentException($"The path '{fullPath}' is not below the root '{fullRoot}'.", nameof(fullPath));
        }

        var remainingParts = new Queue<string>(SplitBelowRoot(fullRoot, fullPath));
        var current = fullRoot;
        var followedLinks = 0;

        while (remainingParts.TryDequeue(out var part))
        {
            var candidate = Path.Combine(current, part);
            var isDirectory = fileSystem.Directory.Exists(candidate);
            var linkTarget = GetLinkTarget(candidate, isDirectory);

            if (linkTarget is null)
            {
                if (!isDirectory)
                {
                    // A file or a missing path: nothing below it exists, so nothing below it can be a link.
                    return;
                }

                current = candidate;
                continue;
            }

            if (++followedLinks > MaxLinksToFollow)
            {
                throw new IOException($"'{ToRelativePath(fullRoot, candidate)}' has too many levels of links.");
            }

            var target = ResolveTarget(fullRoot, current, candidate, linkTarget);

            // Follow the target from the root again, so links in the target path are checked as well.
            remainingParts = new Queue<string>(SplitBelowRoot(fullRoot, target).Concat(remainingParts));
            current = fullRoot;
        }
    }

    private string? GetLinkTarget(string fullPath, bool isDirectory)
    {
        IFileSystemInfo info = isDirectory
            ? fileSystem.DirectoryInfo.New(fullPath)
            : fileSystem.FileInfo.New(fullPath);

        return info.LinkTarget;
    }

    private static string ResolveTarget(string fullRoot, string linkDirectory, string linkPath, string linkTarget)
    {
        // A relative link target is relative to the directory that contains the link.
        var target = Path.GetFullPath(Path.Combine(linkDirectory, linkTarget));

        if (!IsInsideRoot(fullRoot, target))
        {
            throw new IOException(
                $"'{ToRelativePath(fullRoot, linkPath)}' is a link to a path outside the repository root.");
        }

        return target;
    }

    private static bool IsInsideRoot(string fullRoot, string fullPath)
    {
        return Path.GetRelativePath(fullRoot, fullPath) == "." || ShadeKitPaths.IsBelow(fullRoot, fullPath);
    }

    private static string[] SplitBelowRoot(string fullRoot, string fullPath)
    {
        var relativePath = Path.GetRelativePath(fullRoot, fullPath);

        return relativePath == "."
            ? []
            : relativePath.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
    }

    private static string ToRelativePath(string fullRoot, string fullPath)
    {
        return Path.GetRelativePath(fullRoot, fullPath).Replace(Path.DirectorySeparatorChar, '/');
    }
}
