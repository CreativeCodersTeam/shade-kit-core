using System.IO.Abstractions;
using System.Text;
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
/// first write. Before a missing file is created, the symbolic links on its way are checked with
/// <see cref="RepositoryLinkGuard" />, so no file is created outside the repository root. A file is created only if it
/// does not exist when it is opened, so a file that appears after the existence check is not overwritten either; a
/// file whose content cannot be written completely is removed again. Created files are written as they are: text is
/// UTF-8 without BOM with LF line endings, templates keep their shipped bytes.
/// </remarks>
/// <param name="fileSystem">The file system to write to.</param>
internal sealed class ShadeKitStructureWriter(IFileSystem fileSystem)
{
    private const string GitIgnoreContent = "features/current-feature.json\n";

    private static readonly UTF8Encoding Utf8WithoutBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private readonly RepositoryLinkGuard _linkGuard = new RepositoryLinkGuard(fileSystem);

    /// <summary>
    /// Creates every missing file of the <c>.shadekit/</c> structure below the specified repository root.
    /// </summary>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <param name="templates">The shipped templates, in the order of the shipped template set.</param>
    /// <param name="cliInformationalVersion">
    /// The informational version of the CLI, written without build metadata into a newly created <c>config.json</c>.
    /// </param>
    /// <returns>
    /// One entry per file of <see cref="ShadeKitPaths.StructureFiles" />, in that order, with a path relative to
    /// <paramref name="root" /> and the result <see cref="EntryResult.Created" /> or
    /// <see cref="EntryResult.Skipped" />.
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

        var contents = CreateContents(templates, cliInformationalVersion);
        var files = ShadeKitPaths.StructureFiles(templates)
            .Select(path => (RelativePath: path, FullPath: ShadeKitPaths.Resolve(root, path)))
            .ToArray();

        return files
            .Select(file => new InitEntry(file.RelativePath,
                WriteIfMissing(root, file.RelativePath, file.FullPath, contents[file.RelativePath])))
            .ToArray();
    }

    private static Dictionary<string, ReadOnlyMemory<byte>> CreateContents(IReadOnlyList<ShippedTemplate> templates,
        string cliInformationalVersion)
    {
        var config = ShadeKitJson.Serialize(ShadeKitConfig.CreateDefault(cliInformationalVersion));

        var contents = new Dictionary<string, ReadOnlyMemory<byte>>(StringComparer.Ordinal)
        {
            [ShadeKitPaths.ConfigFile] = Utf8WithoutBom.GetBytes(config),
            [ShadeKitPaths.GitIgnoreFile] = Utf8WithoutBom.GetBytes(GitIgnoreContent),
            [ShadeKitPaths.FeaturesKeepFile] = ReadOnlyMemory<byte>.Empty,
            [ShadeKitPaths.DiscussionsKeepFile] = ReadOnlyMemory<byte>.Empty
        };

        foreach (var template in templates)
        {
            contents[ShadeKitPaths.TemplateFile(template)] = template.Content;
        }

        return contents;
    }

    private EntryResult WriteIfMissing(string root, string relativePath, string fullPath, ReadOnlyMemory<byte> content)
    {
        try
        {
            return CreateIfMissing(root, fullPath, content);
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            throw new FileOperationException(relativePath, exception);
        }
    }

    private EntryResult CreateIfMissing(string root, string fullPath, ReadOnlyMemory<byte> content)
    {
        if (fileSystem.File.Exists(fullPath) || fileSystem.Directory.Exists(fullPath))
        {
            return EntryResult.Skipped;
        }

        _linkGuard.EnsureInsideRoot(root, fullPath);

        var directory = fileSystem.Path.GetDirectoryName(fullPath)
                        ?? throw new InvalidOperationException($"The path '{fullPath}' has no parent directory.");
        fileSystem.Directory.CreateDirectory(directory);
        NewFile.Create(fileSystem, fullPath, content.Span);

        return EntryResult.Created;
    }
}
