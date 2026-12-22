using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;

namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Reads from the disk what the plan needs to know about the skill folders of a run.
/// </summary>
/// <remarks>
/// It writes nothing and decides nothing, so a folder that cannot be read ends the run before the first write.
/// </remarks>
/// <param name="fileSystem">The file system that holds the skills folders.</param>
internal sealed class SkillFolderFactsReader(IFileSystem fileSystem)
{
    /// <summary>
    /// Reads the facts of the specified skill folders.
    /// </summary>
    /// <param name="folders">The skill folders the run works on.</param>
    /// <returns>The facts by the full path of the skill folder.</returns>
    /// <exception cref="FileOperationException">A skill folder or a file in it cannot be read.</exception>
    public IReadOnlyDictionary<string, SkillFolderFacts> Read(IEnumerable<SkillFolderWork> folders)
    {
        return folders.ToDictionary(folder => folder.SkillFolder, ReadFolder, SkillPathComparer.Current);
    }

    private SkillFolderFacts ReadFolder(SkillFolderWork folder)
    {
        var files = new SkillFiles(fileSystem, folder.SkillsFolder);
        var kind = files.GetFolderKind(folder.SkillName);
        IReadOnlyList<string> relevantFiles = kind == SkillFolderKind.Folder ? folder.GetRelevantFiles() : [];

        return new SkillFolderFacts(kind, relevantFiles.ToDictionary(
            file => file,
            file => ReadFile(files, $"{folder.SkillName}/{file}"),
            StringComparer.Ordinal));
    }

    private static SkillFileFacts ReadFile(SkillFiles files, string relativePath)
    {
        // The cast keeps null as null: a null array would be converted to an empty content.
        return new SkillFileFacts(files.FindOccupant(relativePath),
            files.ReadFile(relativePath) is { } content ? (ReadOnlyMemory<byte>?)content : null);
    }
}
