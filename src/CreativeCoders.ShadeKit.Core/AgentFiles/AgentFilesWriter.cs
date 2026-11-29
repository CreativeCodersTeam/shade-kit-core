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
/// Files are read and written through <see cref="RepositoryFiles" />, so a symbolic link that leads outside the
/// repository root is never followed and every IO failure names the file. A missing file is created as UTF-8 without
/// BOM; if its content cannot be written completely, it is removed again. In an
/// existing file the managed section is applied with
/// <see cref="ManagedSectionEditor.Apply" />: the file is written only if its content changes, a UTF-8 BOM at its
/// start is kept, and a file with malformed markers is left untouched and reported with the warning
/// <see cref="ShadeKitCodes.ManagedSectionMalformed" />. A <c>CLAUDE.md</c> that imports <c>AGENTS.md</c> with an
/// <see cref="AgentsMdImport" /> line gets no managed section, because it already receives it through the import. An
/// existing file that is not valid UTF-8 is left untouched and reported as a <see cref="FileOperationException" />.
/// </remarks>
/// <param name="fileSystem">The file system to read from and write to.</param>
internal sealed class AgentFilesWriter(IFileSystem fileSystem)
{
    /// <summary>
    /// The line with which <c>CLAUDE.md</c> imports <c>AGENTS.md</c>.
    /// </summary>
    public const string AgentsMdImport = "@AGENTS.md";

    private const string AgentsMdFile = "AGENTS.md";

    private const string ClaudeMdFile = "CLAUDE.md";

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
    /// <exception cref="FileOperationException">
    /// The file cannot be read, created, or written; the existing file is not valid UTF-8 and is left untouched; or the
    /// file or a directory on its way is a symbolic link that leads outside <paramref name="root" />.
    /// </exception>
    public AgentFileResult WriteAgentsMd(string root)
    {
        ArgumentNullException.ThrowIfNull(root);

        return Write(root, AgentsMdFile, ManagedSection.Text + "\n", skipExisting: _ => false);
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
    /// <exception cref="FileOperationException">
    /// The file cannot be read, created, or written; the existing file is not valid UTF-8 and is left untouched; or the
    /// file or a directory on its way is a symbolic link that leads outside <paramref name="root" />.
    /// </exception>
    public AgentFileResult WriteClaudeMd(string root)
    {
        ArgumentNullException.ThrowIfNull(root);

        return Write(root, ClaudeMdFile, AgentsMdImport + "\n", skipExisting: ContainsAgentsMdImport);
    }

    private static bool ContainsAgentsMdImport(string content)
    {
        return content.Split('\n').Any(line => string.Equals(line.Trim(), AgentsMdImport, StringComparison.Ordinal));
    }

    // Creates a missing file with its initial content; otherwise applies the managed section, unless the decoded
    // content of the existing file is to be skipped.
    private AgentFileResult Write(string root, string relativePath, string newFileContent,
        Func<string, bool> skipExisting)
    {
        var files = new RepositoryFiles(fileSystem, root);

        if (!files.FileExists(relativePath))
        {
            files.CreateNew(relativePath, Utf8.WithoutBom.GetBytes(newFileContent));

            return CreateResult(relativePath, EntryResult.Created);
        }

        var existingFile = ReadExistingFile(files, relativePath);

        return skipExisting(existingFile.Content)
            ? CreateResult(relativePath, EntryResult.Skipped)
            : ApplySection(files, relativePath, existingFile);
    }

    private static ExistingFile ReadExistingFile(RepositoryFiles files, string relativePath)
    {
        var bytes = files.ReadAllBytes(relativePath);
        var hasBom = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
        var content = bytes.AsSpan(hasBom ? Encoding.UTF8.Preamble.Length : 0);

        try
        {
            return new ExistingFile(hasBom, Utf8.WithoutBom.GetString(content));
        }
        catch (DecoderFallbackException exception)
        {
            // Strict decoding keeps the bytes outside the section identical; a file it cannot decode stays untouched.
            throw new FileOperationException(relativePath,
                new IOException($"{relativePath} is not valid UTF-8, so its managed section cannot be updated.",
                    exception));
        }
    }

    private static AgentFileResult ApplySection(RepositoryFiles files, string relativePath, ExistingFile existingFile)
    {
        var edit = ManagedSectionEditor.Apply(existingFile.Content);

        return edit switch
        {
            { NewContent: { } newContent } => UpdateFile(files, relativePath, existingFile.HasBom, newContent),
            { Change: ManagedSectionChange.Unchanged } => CreateResult(relativePath, EntryResult.Unchanged),
            { Change: ManagedSectionChange.Malformed } => CreateMalformedResult(relativePath),
            _ => throw new UnreachableException($"Unknown managed section change '{edit.Change}'.")
        };
    }

    private static AgentFileResult UpdateFile(RepositoryFiles files, string relativePath, bool hasBom,
        string newContent)
    {
        var encodedContent = Utf8.WithoutBom.GetBytes(newContent);
        files.WriteAllBytes(relativePath, hasBom ? [.. Encoding.UTF8.Preamble, .. encodedContent] : encodedContent);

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

    // The decoded text of an existing file, and whether it starts with a UTF-8 BOM.
    private sealed record ExistingFile(bool HasBom, string Content);
}
