using System.IO.Abstractions;

namespace CreativeCoders.ShadeKit.Core.Files;

/// <summary>
/// Reads and writes files below one repository root by their root-relative paths.
/// </summary>
/// <remarks>
/// Every path is resolved with <see cref="RepositoryPath.Resolve" />. Before a file is read, created, or written, the
/// symbolic links on its way are checked with <see cref="RepositoryLinkGuard" />, so a link that leads outside the root
/// is never followed; the existence checks do not check links. Every <see cref="IOException" /> or
/// <see cref="UnauthorizedAccessException" />, including a link that leads outside the root, is rethrown as a
/// <see cref="FileOperationException" /> that names the relative path.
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
