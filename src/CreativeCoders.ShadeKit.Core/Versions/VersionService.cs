using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Versions;

/// <summary>
/// Runs the <c>version</c> command, which reports the version of the CLI and the number of its CLI contract.
/// </summary>
/// <remarks>
/// The service needs no repository, reads and writes no files, and never runs git, so <c>version</c> works in any
/// directory. It has no domain error: the envelope is always a success without warnings.
/// </remarks>
public sealed class VersionService : IVersionService
{
    /// <inheritdoc />
    public Envelope<VersionData> GetVersion(string cliVersion)
    {
        ArgumentNullException.ThrowIfNull(cliVersion);

        var data = new VersionData(cliVersion, CliContract.Current);

        return Envelope<VersionData>.Success(data, []);
    }
}
