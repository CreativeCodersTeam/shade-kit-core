using System.Diagnostics;
using System.IO.Abstractions;
using System.Text;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.AgentFiles;

/// <summary>
/// Represents what <c>init</c> did with one agent instruction file.
/// </summary>
/// <param name="Entry">The entry of the file, with a path relative to the repository root.</param>
/// <param name="Warning">The warning reported for the file, or <see langword="null" /> if there is none.</param>
public sealed record AgentFileResult(InitEntry Entry, ShadeKitWarning? Warning);

/// <summary>
/// Writes the managed section into the agent instruction files at a repository root.
/// </summary>
/// <remarks>
/// Before a file is read or created, the symbolic links on its way are checked with
/// <see cref="RepositoryLinkGuard" />, so a link that leads outside the repository root is never followed. A missing
/// file is created as UTF-8 without BOM; if its content cannot be written completely, it is removed again. In an
/// existing file the managed section is applied with
/// <see cref="ManagedSectionEditor.Apply" />: the file is written only if its content changes, a UTF-8 BOM at its
/// start is kept, and a file with malformed markers is left untouched and reported with the warning
/// <see cref="ShadeKitCodes.ManagedSectionMalformed" />. A <c>CLAUDE.md</c> that imports <c>AGENTS.md</c> with an
/// <see cref="AgentsMdImport" /> line gets no managed section, because it already receives it through the import. An
/// existing file that is not valid UTF-8 is left untouched and reported as an <see cref="IOException" />.
/// </remarks>
/// <param name="fileSystem">The file system to read from and write to.</param>
internal sealed class AgentFilesWriter(IFileSystem fileSystem)
{
    /// <summary>
    /// The path of the shared agent instruction file, relative to the repository root.
    /// </summary>
    public const string AgentsMdFile = "AGENTS.md";

    /// <summary>
    /// The path of the Claude Code instruction file, relative to the repository root.
    /// </summary>
    public const string ClaudeMdFile = "CLAUDE.md";

    /// <summary>
    /// The line with which <c>CLAUDE.md</c> imports <c>AGENTS.md</c>.
    /// </summary>
    public const string AgentsMdImport = "@AGENTS.md";

    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    // Invalid UTF-8 throws instead of being replaced, so bytes outside the section are never changed silently.
    private static readonly UTF8Encoding StrictUtf8WithoutBom =
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly RepositoryLinkGuard _linkGuard = new RepositoryLinkGuard(fileSystem);

    /// <summary>
    /// Writes the managed section into <c>AGENTS.md</c> at the specified repository root.
    /// </summary>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <returns>
    /// The result for <c>AGENTS.md</c>: <see cref="EntryResult.Created" /> if the file did not exist and now contains
    /// only the managed section; <see cref="EntryResult.Updated" /> if the section was replaced or appended;
    /// <see cref="EntryResult.Unchanged" /> if the section was already current; or <see cref="EntryResult.Skipped" />
    /// with a <see cref="ShadeKitCodes.ManagedSectionMalformed" /> warning if the markers are malformed.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="root" /> is <see langword="null" />.</exception>
    /// <exception cref="IOException">
    /// The file cannot be read, created, or written; the existing file is not valid UTF-8 and is left untouched; or the
    /// file or a directory on its way is a symbolic link that leads outside <paramref name="root" />.
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">Access to the file is denied.</exception>
    public AgentFileResult WriteAgentsMd(string root)
    {
        ArgumentNullException.ThrowIfNull(root);

        var fullPath = ResolveCheckedPath(root, AgentsMdFile);

        return fileSystem.File.Exists(fullPath)
            ? ApplySection(AgentsMdFile, fullPath, ReadExistingFile(AgentsMdFile, fullPath))
            : CreateFile(AgentsMdFile, fullPath, ManagedSection.Text + "\n");
    }

    /// <summary>
    /// Writes <c>CLAUDE.md</c> at the specified repository root so that it carries the managed section, either
    /// through an import of <c>AGENTS.md</c> or directly.
    /// </summary>
    /// <remarks>
    /// The import check runs before the markers are inspected: a file with an <see cref="AgentsMdImport" /> line is
    /// skipped even if its markers are malformed. A line counts as the import if it equals
    /// <see cref="AgentsMdImport" /> by ordinal comparison after leading and trailing whitespace, including a CR of a
    /// CRLF line ending, is removed; a UTF-8 BOM at the start of the file is ignored.
    /// </remarks>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <returns>
    /// The result for <c>CLAUDE.md</c>: <see cref="EntryResult.Created" /> if the file did not exist and now contains
    /// only the line <see cref="AgentsMdImport" />; <see cref="EntryResult.Skipped" /> without a warning if the file
    /// contains the import line and was left untouched; otherwise, the same results as
    /// <see cref="WriteAgentsMd" />.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="root" /> is <see langword="null" />.</exception>
    /// <exception cref="IOException">
    /// The file cannot be read, created, or written; the existing file is not valid UTF-8 and is left untouched; or the
    /// file or a directory on its way is a symbolic link that leads outside <paramref name="root" />.
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">Access to the file is denied.</exception>
    public AgentFileResult WriteClaudeMd(string root)
    {
        ArgumentNullException.ThrowIfNull(root);

        var fullPath = ResolveCheckedPath(root, ClaudeMdFile);

        if (!fileSystem.File.Exists(fullPath))
        {
            return CreateFile(ClaudeMdFile, fullPath, AgentsMdImport + "\n");
        }

        var existingFile = ReadExistingFile(ClaudeMdFile, fullPath);

        return ContainsAgentsMdImport(existingFile.Content)
            ? CreateResult(ClaudeMdFile, EntryResult.Skipped)
            : ApplySection(ClaudeMdFile, fullPath, existingFile);
    }

    private static bool ContainsAgentsMdImport(string content)
    {
        return content.Split('\n').Any(line => string.Equals(line.Trim(), AgentsMdImport, StringComparison.Ordinal));
    }

    private string ResolveCheckedPath(string root, string relativePath)
    {
        var fullPath = ShadeKitPaths.Resolve(root, relativePath);
        _linkGuard.EnsureInsideRoot(root, fullPath);

        return fullPath;
    }

    private AgentFileResult CreateFile(string relativePath, string fullPath, string content)
    {
        NewFile.Create(fileSystem, fullPath, StrictUtf8WithoutBom.GetBytes(content));

        return CreateResult(relativePath, EntryResult.Created);
    }

    private ExistingFile ReadExistingFile(string relativePath, string fullPath)
    {
        var bytes = fileSystem.File.ReadAllBytes(fullPath);
        var bom = bytes.AsSpan().StartsWith(Utf8Bom) ? Utf8Bom : [];

        try
        {
            return new ExistingFile(bom, StrictUtf8WithoutBom.GetString(bytes.AsSpan(bom.Length)));
        }
        catch (DecoderFallbackException exception)
        {
            // Strict decoding keeps the bytes outside the section identical; a file it cannot decode stays untouched.
            throw new IOException($"{relativePath} is not valid UTF-8, so its managed section cannot be updated.",
                exception);
        }
    }

    private AgentFileResult ApplySection(string relativePath, string fullPath, ExistingFile existingFile)
    {
        var edit = ManagedSectionEditor.Apply(existingFile.Content);

        return edit.Change switch
        {
            ManagedSectionChange.Replaced or ManagedSectionChange.Appended =>
                UpdateFile(relativePath, fullPath, existingFile.Bom, edit),
            ManagedSectionChange.Unchanged => CreateResult(relativePath, EntryResult.Unchanged),
            ManagedSectionChange.Malformed => CreateMalformedResult(relativePath),
            _ => throw new UnreachableException($"Unknown managed section change '{edit.Change}'.")
        };
    }

    private AgentFileResult UpdateFile(string relativePath, string fullPath, byte[] bom, ManagedSectionEdit edit)
    {
        var newContent = edit.NewContent
                         ?? throw new InvalidOperationException(
                             $"The managed section edit '{edit.Change}' carries no new content.");

        fileSystem.File.WriteAllBytes(fullPath, [.. bom, .. StrictUtf8WithoutBom.GetBytes(newContent)]);

        return CreateResult(relativePath, EntryResult.Updated);
    }

    private static AgentFileResult CreateResult(string relativePath, EntryResult result)
    {
        return new AgentFileResult(new InitEntry(relativePath, result), Warning: null);
    }

    private static AgentFileResult CreateMalformedResult(string relativePath)
    {
        var warning = new ShadeKitWarning(ShadeKitCodes.ManagedSectionMalformed,
            $"{relativePath} has malformed managed section markers (expected one '{ManagedSection.BeginMarker}' " +
            $"followed by one '{ManagedSection.EndMarker}'); the file was left unchanged.");

        return new AgentFileResult(new InitEntry(relativePath, EntryResult.Skipped), warning);
    }

    // The decoded text of an existing file, and the UTF-8 BOM it starts with (empty if there is none).
    private sealed record ExistingFile(byte[] Bom, string Content);
}
