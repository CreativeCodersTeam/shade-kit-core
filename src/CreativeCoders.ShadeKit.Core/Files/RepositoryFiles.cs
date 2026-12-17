using System.IO.Abstractions;

namespace CreativeCoders.ShadeKit.Core.Files;

/// <summary>
/// Reads, writes, and lists files and directories below one repository root by their root-relative paths.
/// </summary>
/// <remarks>
/// Every path is resolved with <see cref="RepositoryPath.Resolve" />. Before a file is read, created, written, or
/// deleted, or a directory is listed or deleted, the symbolic links on its way are checked with
/// <see cref="RepositoryLinkGuard" />, so a link that leads outside the root is never followed; the existence checks
/// do not check links. Every <see cref="IOException" /> or <see cref="UnauthorizedAccessException" />, including a
/// link that leads outside the root, is rethrown as a <see cref="FileOperationException" /> that names the relative
/// path.
/// </remarks>
internal sealed class RepositoryFiles
{
    private readonly IFileSystem _fileSystem;

    private readonly RepositoryLinkGuard _linkGuard;

    /// <summary>
    /// Initializes a new instance of the <see cref="RepositoryFiles" /> class for the specified repository root.
    /// </summary>
    /// <param name="fileSystem">The file system that holds the repository.</param>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="fileSystem" /> or <paramref name="root" /> is <see langword="null" />.
    /// </exception>
    public RepositoryFiles(IFileSystem fileSystem, string root)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(root);

        _fileSystem = fileSystem;
        _linkGuard = new RepositoryLinkGuard(fileSystem);
        Root = root;
    }

    /// <summary>
    /// Gets the absolute path of the repository root.
    /// </summary>
    public string Root { get; }

    /// <summary>
    /// Determines whether a file exists at the specified path.
    /// </summary>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <returns><see langword="true" /> if a file exists at the path; otherwise, <see langword="false" />.</returns>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    public bool FileExists(string relativePath)
    {
        return _fileSystem.File.Exists(Resolve(relativePath));
    }

    /// <summary>
    /// Determines whether a file or a directory exists at the specified path.
    /// </summary>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <returns>
    /// <see langword="true" /> if a file or a directory exists at the path; otherwise, <see langword="false" />.
    /// </returns>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    public bool FileOrDirectoryExists(string relativePath)
    {
        var fullPath = Resolve(relativePath);

        return _fileSystem.File.Exists(fullPath) || _fileSystem.Directory.Exists(fullPath);
    }

    /// <summary>
    /// Determines whether a directory exists at the specified path.
    /// </summary>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <returns><see langword="true" /> if a directory exists at the path; otherwise, <see langword="false" />.</returns>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    public bool DirectoryExists(string relativePath)
    {
        return _fileSystem.Directory.Exists(Resolve(relativePath));
    }

    /// <summary>
    /// Lists the names of the subdirectories of the directory at the specified path.
    /// </summary>
    /// <remarks>
    /// Only the direct subdirectories are listed, including hidden ones; files are left out.
    /// </remarks>
    /// <param name="relativePath">The path of the directory relative to the root, with <c>/</c> as separator.</param>
    /// <returns>The names of the subdirectories, sorted ordinal.</returns>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    /// <exception cref="FileOperationException">
    /// The directory does not exist or cannot be read, or a link on its way leads outside the root.
    /// </exception>
    public IReadOnlyList<string> ListDirectories(string relativePath)
    {
        return Run(relativePath, fullPath => _fileSystem.Directory.EnumerateDirectories(fullPath)
            .Select(directory => _fileSystem.Path.GetFileName(directory))
            .Order(StringComparer.Ordinal)
            .ToList());
    }

    /// <summary>
    /// Lists every file below the directory at the specified path, recursively.
    /// </summary>
    /// <remarks>
    /// Hidden files are included. A subdirectory that is a symbolic link is not followed, so a link can neither lead
    /// the listing outside the root nor into a loop; a file that is a symbolic link is listed by its own path.
    /// </remarks>
    /// <param name="relativePath">The path of the directory relative to the root, with <c>/</c> as separator.</param>
    /// <returns>The paths of the files relative to the root, with <c>/</c> as separator, sorted ordinal.</returns>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    /// <exception cref="FileOperationException">
    /// The directory does not exist or cannot be read, or a link on its way leads outside the root.
    /// </exception>
    public IReadOnlyList<string> ListFiles(string relativePath)
    {
        return Run(relativePath, fullPath =>
        {
            var files = new List<string>();
            CollectFiles(fullPath, files);

            return files.Order(StringComparer.Ordinal).ToList();
        });
    }

    /// <summary>
    /// Deletes the directory at the specified path together with everything below it, including read-only files.
    /// </summary>
    /// <remarks>
    /// Symbolic links are deleted themselves; their targets stay as they are.
    /// </remarks>
    /// <param name="relativePath">The path of the directory relative to the root, with <c>/</c> as separator.</param>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    /// <exception cref="FileOperationException">
    /// The directory does not exist or cannot be deleted completely, or a link on its way leads outside the root.
    /// </exception>
    public void DeleteDirectory(string relativePath)
    {
        Run(relativePath, fullPath =>
        {
            // Only Windows refuses to delete a read-only file; elsewhere the permissions of its directory decide.
            if (OperatingSystem.IsWindows())
            {
                ClearReadOnlyAttributes(_fileSystem.DirectoryInfo.New(fullPath));
            }

            _fileSystem.Directory.Delete(fullPath, recursive: true);
        });
    }

    /// <summary>
    /// Deletes the file at the specified path.
    /// </summary>
    /// <remarks>
    /// A symbolic link to a file inside the root is deleted itself; its target stays.
    /// </remarks>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    /// <exception cref="FileOperationException">
    /// The file cannot be deleted, or a link on its way leads outside the root.
    /// </exception>
    public void DeleteFile(string relativePath)
    {
        Run(relativePath, fullPath => _fileSystem.File.Delete(fullPath));
    }

    /// <summary>
    /// Reads all bytes of the file at the specified path.
    /// </summary>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <returns>The content of the file.</returns>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    /// <exception cref="FileOperationException">
    /// The file cannot be read, or a link on its way leads outside the root.
    /// </exception>
    public byte[] ReadAllBytes(string relativePath)
    {
        return Run(relativePath, fullPath => _fileSystem.File.ReadAllBytes(fullPath));
    }

    /// <summary>
    /// Gets the length of the regular file at the specified path.
    /// </summary>
    /// <remarks>
    /// A symbolic link to a file inside the root counts with the length of its final target; a link that leads outside
    /// the root is never followed.
    /// </remarks>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <returns>
    /// The length of the file in bytes, or <see langword="null" /> if nothing or a directory exists at the path.
    /// </returns>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    /// <exception cref="FileOperationException">
    /// The file cannot be read, or a link on its way leads outside the root.
    /// </exception>
    public long? GetFileLength(string relativePath)
    {
        return Run(relativePath, fullPath =>
        {
            var file = _fileSystem.FileInfo.New(fullPath);
            var target = file.LinkTarget is null ? file : file.ResolveLinkTarget(returnFinalTarget: true);

            return target is IFileInfo { Exists: true } regularFile ? regularFile.Length : (long?)null;
        });
    }

    /// <summary>
    /// Creates the file at the specified path with the specified content, creating its directory as needed.
    /// </summary>
    /// <remarks>
    /// The file is created with <see cref="NewFile.Create" />, so an existing file is never overwritten.
    /// </remarks>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <param name="content">The complete content of the file.</param>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    /// <exception cref="FileOperationException">
    /// The file already exists or cannot be created or written, or a link on its way leads outside the root.
    /// </exception>
    public void CreateNew(string relativePath, ReadOnlyMemory<byte> content)
    {
        Run(relativePath, fullPath =>
        {
            var directory = _fileSystem.Path.GetDirectoryName(fullPath)
                            ?? throw new InvalidOperationException($"The path '{fullPath}' has no parent directory.");
            _fileSystem.Directory.CreateDirectory(directory);
            NewFile.Create(_fileSystem, fullPath, content.Span);
        });
    }

    /// <summary>
    /// Replaces the content of the file at the specified path.
    /// </summary>
    /// <param name="relativePath">The path relative to the root, with <c>/</c> as separator.</param>
    /// <param name="content">The complete new content of the file.</param>
    /// <exception cref="InvalidOperationException">The path leaves the root.</exception>
    /// <exception cref="FileOperationException">
    /// The file cannot be written, or a link on its way leads outside the root.
    /// </exception>
    public void WriteAllBytes(string relativePath, byte[] content)
    {
        Run(relativePath, fullPath => _fileSystem.File.WriteAllBytes(fullPath, content));
    }

    private string Resolve(string relativePath)
    {
        return RepositoryPath.Resolve(Root, relativePath);
    }

    private void CollectFiles(string fullDirectory, List<string> files)
    {
        files.AddRange(_fileSystem.Directory.EnumerateFiles(fullDirectory).Select(ToRelativePath));

        var subdirectories = _fileSystem.Directory.EnumerateDirectories(fullDirectory)
            .Where(subdirectory => _fileSystem.DirectoryInfo.New(subdirectory).LinkTarget is null);

        foreach (var subdirectory in subdirectories)
        {
            CollectFiles(subdirectory, files);
        }
    }

    // Skips links, so nothing outside the directory changes.
    private static void ClearReadOnlyAttributes(IFileSystemInfo entry)
    {
        if (entry.LinkTarget is not null)
        {
            return;
        }

        if (entry.Attributes.HasFlag(FileAttributes.ReadOnly))
        {
            entry.Attributes &= ~FileAttributes.ReadOnly;
        }

        if (entry is IDirectoryInfo directory)
        {
            foreach (var child in directory.EnumerateFileSystemInfos())
            {
                ClearReadOnlyAttributes(child);
            }
        }
    }

    private string ToRelativePath(string fullPath)
    {
        return _fileSystem.Path.GetRelativePath(_fileSystem.Path.GetFullPath(Root), fullPath)
            .Replace(_fileSystem.Path.DirectorySeparatorChar, '/');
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
            _linkGuard.EnsureInsideRoot(Root, fullPath);

            return operation(fullPath);
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            throw new FileOperationException(relativePath, exception);
        }
    }
}
