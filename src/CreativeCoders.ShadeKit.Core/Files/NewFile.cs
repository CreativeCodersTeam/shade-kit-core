using System.IO.Abstractions;

namespace CreativeCoders.ShadeKit.Core.Files;

/// <summary>
/// Creates files that must not exist yet and removes them again if their content cannot be written completely.
/// </summary>
internal static class NewFile
{
    /// <summary>
    /// Creates the specified file with the specified content, without overwriting a file that already exists.
    /// </summary>
    /// <remarks>
    /// The file is opened with <see cref="FileMode.CreateNew" />, so a file that appeared after an earlier existence
    /// check is not overwritten. If the file was created but writing or flushing its content fails, the incomplete
    /// file is deleted, so a later run creates it again instead of skipping it; a failing delete does not hide the
    /// original failure. A file that this call did not create is never deleted.
    /// </remarks>
    /// <param name="fileSystem">The file system to write to.</param>
    /// <param name="fullPath">The full path of the file to create; its directory must exist.</param>
    /// <param name="content">The complete content of the file.</param>
    /// <exception cref="IOException">
    /// The file already exists, or it cannot be created or written; the original failure is rethrown.
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">Access to the file is denied.</exception>
    public static void Create(IFileSystem fileSystem, string fullPath, ReadOnlySpan<byte> content)
    {
        var stream = fileSystem.File.Open(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);

        try
        {
            using (stream)
            {
                stream.Write(content);
            }
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            DeleteIncompleteFile(fileSystem, fullPath);
            throw;
        }
    }

    private static void DeleteIncompleteFile(IFileSystem fileSystem, string fullPath)
    {
        try
        {
            fileSystem.File.Delete(fullPath);
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            // Best effort: the failure that made the file incomplete is the one that init reports.
        }
    }
}
