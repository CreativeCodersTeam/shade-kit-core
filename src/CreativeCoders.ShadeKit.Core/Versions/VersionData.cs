namespace CreativeCoders.ShadeKit.Core.Versions;

/// <summary>
/// Represents the <c>data</c> payload of the <c>version</c> envelope.
/// </summary>
/// <remarks>
/// The order of the parameters is the order of the fields in the JSON output: <c>version</c>, then <c>contract</c>.
/// </remarks>
/// <param name="Version">The SemVer version of the CLI, without build metadata, for example <c>1.2.0</c>.</param>
/// <param name="Contract">The number of the CLI contract that the CLI implements (<see cref="CliContract.Current" />).</param>
public sealed record VersionData(string Version, int Contract);
