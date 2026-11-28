using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.AgentFiles;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Templates;

namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Sets up the SHADE Kit structure in the repository that contains a start directory.
/// </summary>
/// <remarks>
/// All precondition checks run before the first write, so a failed precondition leaves the file system unchanged.
/// After the checks, every missing file of the <c>.shadekit/</c> structure is created at the repository root; existing
/// files are skipped without being read. Then the managed section is written into <c>AGENTS.md</c> and
/// <c>CLAUDE.md</c> at the repository root, where a <c>CLAUDE.md</c> that imports <c>AGENTS.md</c> is left untouched;
/// malformed markers leave the file untouched and add a warning without failing <c>init</c>.
/// <para>
/// An <see cref="IOException" /> or <see cref="UnauthorizedAccessException" /> while reading or writing any of these
/// files stops <c>init</c> at the failing path with the error <see cref="ShadeKitCodes.IoError" />. There is no
/// rollback: what has been written before stays, and a later <c>init</c> adds the rest. Other exceptions are not
/// handled.
/// </para>
/// </remarks>
/// <param name="git">The git client used to locate the repository root.</param>
/// <param name="fileSystem">The file system that <c>init</c> writes to.</param>
/// <param name="templates">The source of the shipped templates.</param>
public sealed class InitService(IGitClient git, IFileSystem fileSystem, ITemplateSource templates)
{
    private readonly RepositoryLocator _locator = new RepositoryLocator(git);

    private readonly ShadeKitStructureWriter _structureWriter = new ShadeKitStructureWriter(fileSystem);

    private readonly AgentFilesWriter _agentFilesWriter = new AgentFilesWriter(fileSystem);

    /// <summary>
    /// Runs <c>init</c> for the repository that contains the start directory of the specified request.
    /// </summary>
    /// <param name="request">The input of <c>init</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the outcome: on success the
    /// repository root, the processed entries (the <c>.shadekit/</c> structure, then <c>AGENTS.md</c>, then
    /// <c>CLAUDE.md</c>), and the warnings in the same order; otherwise, no data and the error of the first
    /// precondition that failed, or an <see cref="ShadeKitCodes.IoError" /> error whose message ends with the
    /// root-relative failing path in parentheses, together with the warnings reported before the failure.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="request" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    /// A shipped template path leaves <c>.shadekit/templates/</c>; nothing has been written.
    /// </exception>
    public async Task<InitOutcome> InitializeAsync(InitRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var location = await _locator.LocateAsync(request.StartDirectory, cancellationToken).ConfigureAwait(false);

        if (location.Error is not null)
        {
            return new InitOutcome(Data: null, Warnings: [], location.Error);
        }

        var root = location.Root
                   ?? throw new InvalidOperationException("The repository location has neither a root nor an error.");

        var entries = new List<InitEntry>();
        var warnings = new List<ShadeKitWarning>();

        try
        {
            entries.AddRange(_structureWriter.Write(root, templates.GetTemplates(), request.CliInformationalVersion));
            AddAgentFile(WriteAgentFile(AgentFilesWriter.AgentsMdFile, () => _agentFilesWriter.WriteAgentsMd(root)),
                entries, warnings);
            AddAgentFile(WriteAgentFile(AgentFilesWriter.ClaudeMdFile, () => _agentFilesWriter.WriteClaudeMd(root)),
                entries, warnings);
        }
        catch (FileOperationException exception)
        {
            // No rollback: what has been written stays, and a later init adds the rest.
            return new InitOutcome(Data: null, warnings, CreateIoError(exception));
        }

        return new InitOutcome(new InitData(root, entries), warnings, Error: null);
    }

    private static AgentFileResult WriteAgentFile(string relativePath, Func<AgentFileResult> write)
    {
        try
        {
            return write();
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            throw new FileOperationException(relativePath, exception);
        }
    }

    private static void AddAgentFile(AgentFileResult agentFile, List<InitEntry> entries,
        List<ShadeKitWarning> warnings)
    {
        entries.Add(agentFile.Entry);

        if (agentFile.Warning is not null)
        {
            warnings.Add(agentFile.Warning);
        }
    }

    private static ShadeKitError CreateIoError(FileOperationException exception)
    {
        var cause = exception.InnerException ?? exception;

        return new ShadeKitError(ShadeKitCodes.IoError, $"{cause.Message} ({exception.RelativePath})");
    }
}
