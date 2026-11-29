using System.IO.Abstractions.TestingHelpers;

namespace CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

/// <summary>
/// Captures the complete content of a <see cref="MockFileSystem" />, so tests can check that nothing changed.
/// </summary>
internal static class FileSystemSnapshot
{
    /// <summary>
    /// Captures every path of the specified file system.
    /// </summary>
    /// <param name="fileSystem">The file system to capture.</param>
    /// <returns>Every path, mapped to the bytes of the file, or to <see langword="null" /> for a directory.</returns>
    public static Dictionary<string, byte[]?> Capture(MockFileSystem fileSystem)
    {
        return fileSystem.AllPaths.ToDictionary(
            path => path,
            path => fileSystem.FileExists(path) ? fileSystem.GetFile(path).Contents : null,
            StringComparer.Ordinal);
    }
}
