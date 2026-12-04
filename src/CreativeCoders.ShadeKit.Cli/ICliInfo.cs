namespace CreativeCoders.ShadeKit.Cli;

/// <summary>
/// Provides information about the running CLI that commands need.
/// </summary>
public interface ICliInfo
{
    /// <summary>
    /// Gets the version of the CLI.
    /// </summary>
    /// <value>
    /// The SemVer version of the CLI without build metadata, for example <c>1.2.0-beta.1</c>.
    /// </value>
    string Version { get; }
}
