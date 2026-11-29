using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Config;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Templates;

namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Creates the missing files of the <c>.shadekit/</c> structure below a repository root.
/// </summary>
/// <remarks>
/// A path that already exists, as a file or as a directory, is skipped without being opened, so existing content is
/// never read, parsed, or changed. Directories are created as needed. All paths are resolved and checked before the
/// first write. Missing files are created through <see cref="RepositoryFiles" />, so no file is created outside the
/// repository root through a symbolic link, a file that appears after the existence check is not overwritten, and a
/// file whose content cannot be written completely is removed again. Created files are written as they are: text is
/// UTF-8 without BOM with LF line endings, templates keep their shipped bytes.
/// </remarks>
/// <param name="fileSystem">The file system to write to.</param>
internal sealed class ShadeKitStructureWriter(IFileSystem fileSystem)
{
    private const string GitIgnoreContent = "features/current-feature.json\n";

    /// <summary>
    /// Creates every missing file of the <c>.shadekit/</c> structure below the specified repository root.
    /// </summary>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <param name="templates">The shipped templates, in the order of the shipped template set.</param>
    /// <param name="cliInformationalVersion">
    /// The informational version of the CLI, written without build metadata into a newly created <c>config.json</c>.
    /// </param>
    /// <returns>
    /// One entry per file of the structure, with a path relative to <paramref name="root" /> and the result
    /// <see cref="EntryResult.Created" /> or <see cref="EntryResult.Skipped" />, in this order: <c>config.json</c>,
    /// <c>.gitignore</c>, every template in the order of <paramref name="templates" />, <c>features/.gitkeep</c>, and
    /// <c>discussions/.gitkeep</c>. Directories are not part of the list.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="root" />, <paramref name="templates" />, or <paramref name="cliInformationalVersion" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A path leaves the repository root or a template path leaves <c>.shadekit/templates/</c>; nothing has been
    /// written.
    /// </exception>
    /// <exception cref="FileOperationException">
    /// A file or directory cannot be created, for example because a file appeared at a path after its existence check,
    /// because access is denied, because writing its content failed (the incomplete file is removed), or because a
    /// symbolic link on its way leads outside the repository root. <see cref="FileOperationException.RelativePath" />
    /// names the failing path; the paths before it have been processed, the paths after it have not.
    /// </exception>
    public IReadOnlyList<InitEntry> Write(string root, IReadOnlyList<ShippedTemplate> templates,
        string cliInformationalVersion)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(templates);
        ArgumentNullException.ThrowIfNull(cliInformationalVersion);

        var structureFiles = CreateStructureFiles(templates, cliInformationalVersion);

        // Every path is checked before the first write, so an invalid path leaves the file system unchanged.
        foreach (var file in structureFiles)
        {
            _ = ShadeKitPaths.Resolve(root, file.RelativePath);
        }

        var files = new RepositoryFiles(fileSystem, root);

        return structureFiles
            .Select(file => new InitEntry(file.RelativePath, CreateIfMissing(files, file)))
            .ToArray();
    }

    private static StructureFile[] CreateStructureFiles(IReadOnlyList<ShippedTemplate> templates,
        string cliInformationalVersion)
    {
        var config = ShadeKitJson.Serialize(ShadeKitConfig.CreateDefault(cliInformationalVersion));

        return
        [
            new StructureFile(ShadeKitPaths.ConfigFile, Utf8.WithoutBom.GetBytes(config)),
            new StructureFile(ShadeKitPaths.GitIgnoreFile, Utf8.WithoutBom.GetBytes(GitIgnoreContent)),
            .. templates.Select(template => new StructureFile(ShadeKitPaths.TemplateFile(template), template.Content)),
            new StructureFile(ShadeKitPaths.FeaturesKeepFile, ReadOnlyMemory<byte>.Empty),
            new StructureFile(ShadeKitPaths.DiscussionsKeepFile, ReadOnlyMemory<byte>.Empty)
        ];
    }

    private static EntryResult CreateIfMissing(RepositoryFiles files, StructureFile file)
    {
        if (files.FileOrDirectoryExists(file.RelativePath))
        {
            return EntryResult.Skipped;
        }

        files.CreateNew(file.RelativePath, file.Content);

        return EntryResult.Created;
    }

    // One file of the structure: its path relative to the repository root and the content it is created with.
    private sealed record StructureFile(string RelativePath, ReadOnlyMemory<byte> Content);
}
