using System.Globalization;
using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Resolves the symbolic links and the spelling in the path of a skills folder, so that folders that lead to the same
/// place get the same path.
/// </summary>
/// <remarks>
/// The path is followed from its root, one part at a time, as the operating system does it: the target of a link can
/// contain links itself, and <c>..</c> in a target leaves the folder to which the parts before it lead. The class takes
/// only skills folders, never a skill folder: a linked skill folder must stay visible as a link.
/// <para>
/// A volume can take several spellings of a name for the same folder, for example names that differ only in case.
/// Therefore, every part that exists gets the spelling that the folder above it lists. A part keeps its spelling if that
/// folder may be entered but not listed.
/// </para>
/// </remarks>
/// <param name="fileSystem">The file system that holds the folders.</param>
internal sealed class SkillFolderResolver(IFileSystem fileSystem)
{
    // The number of links that are followed before the path counts as a link loop, as MAXSYMLINKS on Linux.
    private const int MaxLinksToFollow = 40;

    /// <summary>
    /// Resolves the specified skills folders.
    /// </summary>
    /// <param name="skillsFolders">The absolute paths of the skills folders, each once.</param>
    /// <returns>The resolved path for each of <paramref name="skillsFolders" />.</returns>
    /// <exception cref="FileOperationException">
    /// A part of a path cannot be read, or more than 40 links have to be followed.
    /// </exception>
    public IReadOnlyDictionary<string, string> ResolveAll(IEnumerable<string> skillsFolders)
    {
        return skillsFolders.ToDictionary(folder => folder, Resolve, SkillPathComparer.Current);
    }

    /// <summary>
    /// Resolves the symbolic links and the spelling in the path of the specified skills folder: of the folder itself and
    /// of every folder above it.
    /// </summary>
    /// <param name="skillsFolder">The absolute path of the skills folder, which does not need to exist.</param>
    /// <returns>
    /// The absolute path without links and without a separator at its end. Parts that do not exist are kept as they
    /// are.
    /// </returns>
    /// <exception cref="FileOperationException">
    /// A part of the path cannot be read, or more than 40 links have to be followed.
    /// </exception>
    public string Resolve(string skillsFolder)
    {
        var fullPath = Path.GetFullPath(skillsFolder);
        var root = Path.GetPathRoot(fullPath)!;
        var remainingParts = new Stack<string>();
        PushParts(remainingParts, fullPath[root.Length..]);

        var current = root;
        var followedLinks = 0;

        while (remainingParts.TryPop(out var part))
        {
            // Links before this part are already resolved, so '..' leaves the folder that is really there.
            var candidate = Path.GetFullPath(Path.Combine(current, part));

            var (exists, linkTarget) = Inspect(candidate);

            if (linkTarget is not { } target)
            {
                current = exists ? GetPathOnDisk(candidate) : candidate;
                continue;
            }

            if (++followedLinks > MaxLinksToFollow)
            {
                throw new FileOperationException(fullPath, new IOException("Too many levels of symbolic links."));
            }

            if (Path.IsPathRooted(target))
            {
                current = Path.GetPathRoot(Path.GetFullPath(target, current))!;
                target = target[Path.GetPathRoot(target)!.Length..];
            }

            PushParts(remainingParts, target);
        }

        return Path.TrimEndingDirectorySeparator(current);
    }

    private static void PushParts(Stack<string> remainingParts, string path)
    {
        var parts = path.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.RemoveEmptyEntries);

        foreach (var part in parts.Reverse())
        {
            remainingParts.Push(part);
        }
    }

    private (bool Exists, string? LinkTarget) Inspect(string fullPath)
    {
        try
        {
            // Fails when access is denied, unlike LinkTarget, which then reports no link.
            _ = fileSystem.File.GetAttributes(fullPath);

            return (Exists: true, fileSystem.FileInfo.New(fullPath).LinkTarget);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return (Exists: false, LinkTarget: null);
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            throw new FileOperationException(fullPath, exception);
        }
    }

    // Only for a path that exists and is no link.
    private string GetPathOnDisk(string fullPath)
    {
        // The root has no folder above it.
        if (Path.GetDirectoryName(fullPath) is not { } folder)
        {
            return fullPath;
        }

        try
        {
            var names = fileSystem.Directory.EnumerateFileSystemEntries(folder)
                .Select(entry => Path.GetFileName(entry))
                .ToList();

            return Path.Combine(folder, FindSpelling(names, Path.GetFileName(fullPath)));
        }
        catch (UnauthorizedAccessException)
        {
            return fullPath;
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            throw new FileOperationException(folder, exception);
        }
    }

    private static string FindSpelling(List<string> names, string name)
    {
        if (names.Contains(name, StringComparer.Ordinal))
        {
            return name;
        }

        // The culture comparison also takes a composed and a decomposed letter as equal, as macOS does.
        var otherSpellings = names.FindAll(other =>
            CultureInfo.InvariantCulture.CompareInfo.Compare(other, name, CompareOptions.IgnoreCase) == 0);

        // Without exactly one match, it is unknown which entry is meant, for example for a short name on Windows.
        return otherSpellings is [var spelling] ? spelling : name;
    }
}
