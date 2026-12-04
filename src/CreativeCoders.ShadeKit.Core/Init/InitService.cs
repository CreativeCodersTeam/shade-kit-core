using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;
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
public sealed class InitService(IGitClient git, IFileSystem fileSystem, ITemplateSource templates) : IInitService
{
    private readonly RepositoryLocator _locator = new RepositoryLocator(git);

    /// <inheritdoc />
    public async Task<Envelope<InitData>> InitializeAsync(InitRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var location = await _locator.LocateAsync(request.StartDirectory, cancellationToken).ConfigureAwait(false);

        if (location.Root is not { } root)
        {
            // RepositoryLocation carries an error whenever it has no root.
            return Envelope<InitData>.Failure(location.Error!, []);
        }

        var files = new RepositoryFiles(fileSystem, root);
        var entries = new List<InitEntry>();
        var warnings = new List<ShadeKitWarning>();

        try
        {
            entries.AddRange(ShadeKitStructureWriter.Write(files, templates.GetTemplates(),
                request.CliVersion));
            AddAgentFile(AgentFilesWriter.WriteAgentsMd(files));
            AddAgentFile(AgentFilesWriter.WriteClaudeMd(files));
        }
        catch (FileOperationException exception)
        {
            // No rollback: what has been written stays, and a later init adds the rest.
            return Envelope<InitData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, exception.Message), warnings);
        }

        return Envelope<InitData>.Success(new InitData(root, entries), warnings);

        void AddAgentFile(AgentFileResult agentFile)
        {
            entries.Add(agentFile.Entry);

            if (agentFile.Warning is not null)
            {
                warnings.Add(agentFile.Warning);
            }
        }
    }
}
