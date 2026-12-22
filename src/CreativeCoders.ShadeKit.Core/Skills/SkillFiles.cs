using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Specifies what stands at the path of a skill folder.
/// </summary>
internal enum SkillFolderKind
{
    /// <summary>
    /// Nothing exists at the path, or it is a folder without any file or link in it.
    /// </summary>
    Missing,

    /// <summary>
    /// A real folder with at least one file or link in it.
    /// </summary>
    Folder,

    /// <summary>
    /// A symbolic link, also a broken one, or a file.
    /// </summary>
    LinkOrFile
}

/// <summary>
/// Specifies the kind of what stands at a path.
/// </summary>
internal enum SkillPathKind
{
    /// <summary>
    /// A file that is not a link.
    /// </summary>
    File,

    /// <summary>
    /// A folder that is not a link.
    /// </summary>
    Folder,

    /// <summary>
    /// A symbolic link to a file or a folder, also a broken one.
    /// </summary>
    Link
}

/// <summary>
/// Represents what stands at a path, or in the way to it.
/// </summary>
/// <param name="RelativePath">
/// The path at which it stands, relative to the root, with <c>/</c> as separator. It differs from the path that was
/// asked for when a link or a file stands above that path.
/// </param>
/// <param name="Kind">One of the enumeration values that specifies what stands there.</param>
internal sealed record SkillPathOccupant(string RelativePath, SkillPathKind Kind);

/// <summary>
/// Reads, writes, and deletes files on disk below one root: a skills folder, or the folder of the manifest.
/// </summary>
/// <remarks>
/// The root itself and the folders above it may be symbolic links and are followed. A link below the root is never
/// followed: it is neither read nor written through, and only <see cref="RemoveLinkOrFile" /> removes it. Every
/// <see cref="IOException" /> or <see cref="UnauthorizedAccessException" /> is rethrown as a
/// <see cref="FileOperationException" /> that names the full path. The class works on the disk; the content of one file
/// of a skill in memory is a <see cref="SkillFile" />. A file that is read-only on Windows is replaced and deleted like
/// any other.
/// </remarks>
internal sealed class SkillFiles
{
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Initializes a new instance of the <see cref="SkillFiles" /> class for the specified root.
    /// </summary>
    /// <param name="fileSystem">The file system that holds the root.</param>
    /// <param name="root">The absolute path of the root, which does not need to exist.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="fileSystem" /> or <paramref name="root" /> is <see langword="null" />.
    /// </exception>
    public SkillFiles(IFileSystem fileSystem, string root)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(root);

        _fileSystem = fileSystem;
        Root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
    }

    /// <summary>
    /// Gets the absolute path of the root.
    /// </summary>
    /// <value>The normalised path, without a separator at its end; links in it are not resolved.</value>
    public string Root { get; }

    /// <summary>
    /// Gets what stands at the path of the specified skill folder.
    /// </summary>
    /// <param name="skillFolder">The path of the skill folder relative to the root, which is its name.</param>
    /// <returns>One of the enumeration values that specifies what stands at the path.</returns>
    /// <exception cref="InvalidOperationException">The path is not below the root.</exception>
    /// <exception cref="FileOperationException">The folder or a folder in it cannot be read.</exception>
    public SkillFolderKind GetFolderKind(string skillFolder)
    {
        return Run(skillFolder, fullPath => Find(fullPath) switch
        {
            null => SkillFolderKind.Missing,
            { Kind: SkillPathKind.Folder } => HoldsFileOrLink(fullPath)
                ? SkillFolderKind.Folder
                : SkillFolderKind.Missing,
            _ => SkillFolderKind.LinkOrFile
        });
    }

    /// <summary>
    /// Finds what stands at the specified path, or above it where a folder is needed.
    /// </summary>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <returns>
    /// The first link or file on the way from the root to the path, otherwise what stands at the path itself; or
    /// <see langword="null" /> if the path is free.
    /// </returns>
    /// <exception cref="InvalidOperationException">The path is not below the root.</exception>
    /// <exception cref="FileOperationException">A part of the path cannot be read.</exception>
    public SkillPathOccupant? FindOccupant(string relativePath)
    {
        return Run(relativePath, fullPath => Find(fullPath) is { } occupant
            ? new SkillPathOccupant(
                Path.GetRelativePath(Root, occupant.FullPath).Replace(Path.DirectorySeparatorChar, '/'), occupant.Kind)
            : null);
    }

    /// <summary>
    /// Reads all bytes of the file at the specified path.
    /// </summary>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <returns>
    /// The content of the file, or <see langword="null" /> if nothing or a folder stands at the path, or if the path is
    /// or leads through a link.
    /// </returns>
    /// <exception cref="InvalidOperationException">The path is not below the root.</exception>
    /// <exception cref="FileOperationException">The file cannot be read.</exception>
    public byte[]? ReadFile(string relativePath)
    {
        return Run(relativePath,
            fullPath => IsRegularFile(fullPath) ? _fileSystem.File.ReadAllBytes(fullPath) : null);
    }

    /// <summary>
    /// Writes the file at the specified path atomically, replacing a file that stands there.
    /// </summary>
    /// <remarks>
    /// The folders above the path are created as needed. The content is written to a temporary file in the same folder,
    /// which is then renamed over the path. If writing or renaming fails, the temporary file is deleted, and an
    /// existing file keeps its content. A folder at the path that holds no file and no link is replaced.
    /// </remarks>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <param name="content">The complete content of the file.</param>
    /// <exception cref="InvalidOperationException">The path is not below the root.</exception>
    /// <exception cref="FileOperationException">
    /// The file cannot be written, a link or a folder with content stands at the path, or a link or a file stands above
    /// it.
    /// </exception>
    public void WriteFile(string relativePath, ReadOnlyMemory<byte> content)
    {
        Run(relativePath, fullPath =>
        {
            MakeWayForFile(fullPath);

            var folder = Path.GetDirectoryName(fullPath)!;
            var temporaryPath = Path.Combine(folder, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

            _fileSystem.Directory.CreateDirectory(folder);
            NewFile.Create(_fileSystem, temporaryPath, content.Span);
            MoveOver(temporaryPath, fullPath);
        });
    }

    /// <summary>
    /// Removes the link or the file at the specified path; the target of a link stays as it is.
    /// </summary>
    /// <remarks>
    /// Nothing happens if nothing stands at the path. To make way for a file, pass the
    /// <see cref="SkillPathOccupant.RelativePath" /> that <see cref="FindOccupant" /> returns for it.
    /// </remarks>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <exception cref="InvalidOperationException">The path is not below the root.</exception>
    /// <exception cref="FileOperationException">
    /// The link or file cannot be removed, a folder stands at the path, or a link or a file stands above it.
    /// </exception>
    public void RemoveLinkOrFile(string relativePath)
    {
        Run(relativePath, fullPath =>
        {
            if (Find(fullPath) is not { } occupant)
            {
                return;
            }

            if (occupant.FullPath != fullPath || occupant.Kind == SkillPathKind.Folder)
            {
                throw InTheWay(occupant);
            }

            DeleteLinkOrFile(fullPath);
        });
    }

    /// <summary>
    /// Deletes the specified files of a skill and then the folders that became empty, up to the skill folder.
    /// </summary>
    /// <remarks>
    /// Files that do not exist are skipped, and so is a path that is or leads through a link. A folder is deleted only
    /// if nothing is left in it, so other files keep their folders. The root is never deleted.
    /// </remarks>
    /// <param name="skillFolder">The path of the skill folder relative to the root, which is its name.</param>
    /// <param name="files">The paths of the files relative to the skill folder, with <c>/</c> as separator.</param>
    /// <exception cref="InvalidOperationException">A path is not below the root.</exception>
    /// <exception cref="FileOperationException">A file or a folder cannot be deleted.</exception>
    public void DeleteFiles(string skillFolder, IReadOnlyCollection<string> files)
    {
        foreach (var file in files)
        {
            Run($"{skillFolder}/{file}", fullPath =>
            {
                if (IsRegularFile(fullPath))
                {
                    ClearReadOnlyAttribute(fullPath);
                    _fileSystem.File.Delete(fullPath);
                }
            });
        }

        foreach (var folder in GetFoldersDeepestFirst(skillFolder, files))
        {
            Run(folder, DeleteFolderIfEmpty);
        }
    }

    private static IEnumerable<string> GetFoldersDeepestFirst(string skillFolder, IEnumerable<string> files)
    {
        var folders = new HashSet<string>(StringComparer.Ordinal) { skillFolder };

        foreach (var file in files)
        {
            for (var end = file.LastIndexOf('/'); end > 0; end = file.LastIndexOf('/', end - 1))
            {
                folders.Add($"{skillFolder}/{file[..end]}");
            }
        }

        // A folder is a prefix of its subfolders, so it sorts before them.
        return folders.OrderDescending(StringComparer.Ordinal);
    }

    private (string FullPath, SkillPathKind Kind)? Find(string fullPath)
    {
        var current = Root;
        SkillPathKind? kind = null;

        foreach (var part in Path.GetRelativePath(Root, fullPath).Split(Path.DirectorySeparatorChar))
        {
            current = Path.Combine(current, part);
            kind = GetKind(current);

            if (kind is not SkillPathKind.Folder)
            {
                break;
            }
        }

        return kind is null ? null : (current, kind.Value);
    }

    private SkillPathKind? GetKind(string fullPath)
    {
        FileAttributes attributes;

        try
        {
            // Unlike the Exists methods, this follows no link and does not report a path without access as missing.
            attributes = _fileSystem.File.GetAttributes(fullPath);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }

        // On Windows, not every reparse point is a link, for example a file that OneDrive has not downloaded yet.
        if (attributes.HasFlag(FileAttributes.ReparsePoint)
            && _fileSystem.FileInfo.New(fullPath).LinkTarget is not null)
        {
            return SkillPathKind.Link;
        }

        return attributes.HasFlag(FileAttributes.Directory) ? SkillPathKind.Folder : SkillPathKind.File;
    }

    private bool IsRegularFile(string fullPath)
    {
        return Find(fullPath) is { Kind: SkillPathKind.File } occupant && occupant.FullPath == fullPath;
    }

    private bool HoldsFileOrLink(string fullFolder)
    {
        return _fileSystem.Directory.EnumerateFileSystemEntries(fullFolder)
            .Any(entry => GetKind(entry) != SkillPathKind.Folder || HoldsFileOrLink(entry));
    }

    private void MakeWayForFile(string fullPath)
    {
        if (IsRegularFile(fullPath) || Find(fullPath) is not { } occupant)
        {
            return;
        }

        if (occupant.Kind != SkillPathKind.Folder || HoldsFileOrLink(fullPath))
        {
            throw InTheWay(occupant);
        }

        // Holds only empty folders.
        _fileSystem.Directory.Delete(fullPath, recursive: true);
    }

    private void MoveOver(string temporaryPath, string fullPath)
    {
        try
        {
            ClearReadOnlyAttribute(fullPath);
            _fileSystem.File.Move(temporaryPath, fullPath, overwrite: true);
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            DeleteTemporaryFile(temporaryPath);
            throw;
        }
    }

    private void DeleteTemporaryFile(string temporaryPath)
    {
        try
        {
            _fileSystem.File.Delete(temporaryPath);
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            // Best effort: the failed rename is the failure to report.
        }
    }

    private void DeleteLinkOrFile(string fullPath)
    {
        // Windows removes a link to a folder only as a folder; a broken link on Linux and macOS counts as a file.
        if (_fileSystem.File.GetAttributes(fullPath).HasFlag(FileAttributes.Directory))
        {
            _fileSystem.Directory.Delete(fullPath, recursive: false);
        }
        else
        {
            ClearReadOnlyAttribute(fullPath);
            _fileSystem.File.Delete(fullPath);
        }
    }

    // Windows neither replaces nor deletes a read-only file; Linux and macOS ask for access to its folder only.
    private void ClearReadOnlyAttribute(string fullPath)
    {
        // Links are never touched.
        if (!OperatingSystem.IsWindows() || !IsRegularFile(fullPath))
        {
            return;
        }

        var attributes = _fileSystem.File.GetAttributes(fullPath);

        if (attributes.HasFlag(FileAttributes.ReadOnly))
        {
            _fileSystem.File.SetAttributes(fullPath, attributes & ~FileAttributes.ReadOnly);
        }
    }

    private void DeleteFolderIfEmpty(string fullPath)
    {
        if (Find(fullPath) is { Kind: SkillPathKind.Folder }
            && !_fileSystem.Directory.EnumerateFileSystemEntries(fullPath).Any())
        {
            _fileSystem.Directory.Delete(fullPath, recursive: false);
        }
    }

    private static IOException InTheWay((string FullPath, SkillPathKind Kind) occupant)
    {
        var kind = occupant.Kind switch
        {
            SkillPathKind.File => "file",
            SkillPathKind.Folder => "folder",
            _ => "symbolic link"
        };

        return new IOException($"The {kind} '{occupant.FullPath}' is in the way.");
    }

    private string Resolve(string relativePath)
    {
        var fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(Root, relativePath)));

        return RepositoryPath.IsBelow(Root, fullPath)
            ? fullPath
            : throw new InvalidOperationException($"The path '{relativePath}' is not below '{Root}'.");
    }

    private void Run(string relativePath, Action<string> operation)
    {
        Run(relativePath, fullPath =>
        {
            operation(fullPath);

            return true;
        });
    }

    private T Run<T>(string relativePath, Func<string, T> operation)
    {
        var fullPath = Resolve(relativePath);

        try
        {
            return operation(fullPath);
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            throw new FileOperationException(fullPath, exception);
        }
    }
}
