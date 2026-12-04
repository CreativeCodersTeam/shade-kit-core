using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Versions;

/// <summary>
/// Runs <c>version</c>, which reports the version of the CLI and the number of its CLI contract.
/// </summary>
public interface IVersionService
{
    /// <summary>
    /// Creates the <c>version</c> envelope for the specified version of the CLI.
    /// </summary>
    /// <param name="cliVersion">
    /// The SemVer version of the CLI without build metadata, for example <c>1.2.0-beta.1</c>.
    /// </param>
    /// <returns>
    /// A success envelope without warnings whose data holds <paramref name="cliVersion" /> unchanged and
    /// <see cref="CliContract.Current" />.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="cliVersion" /> is <see langword="null" />.
    /// </exception>
    Envelope<VersionData> GetVersion(string cliVersion);
}
