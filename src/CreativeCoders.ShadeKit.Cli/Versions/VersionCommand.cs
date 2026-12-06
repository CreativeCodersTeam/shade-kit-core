using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Versions;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Versions;

/// <summary>
/// Implements <c>shade-kit version</c>, which shows the version of the CLI and the number of its CLI contract.
/// </summary>
/// <remarks>
/// The command runs <see cref="IVersionService" /> with the version from <see cref="ICliInfo" />. It needs no
/// repository, changes nothing, and never reads input. With <see cref="VersionOptions.Json" /> it writes only the
/// JSON envelope; otherwise it writes the result as text.
/// </remarks>
/// <param name="cliInfo">The information about the running CLI, which supplies its version.</param>
/// <param name="versionService">The service that builds the version envelope.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["version"], Description = "Shows the version of the CLI and the number of the CLI contract.")]
public sealed class VersionCommand(
    ICliInfo cliInfo,
    IVersionService versionService,
    IJsonOutput jsonOutput,
    IAnsiConsole console)
    : ICliCommand<VersionOptions>
{
    /// <summary>
    /// Builds the version envelope and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope, which is always
    /// <see cref="ShadeKitExitCodes.Success" /> because the envelope has no error.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public Task<CommandResult> ExecuteAsync(VersionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var envelope = versionService.GetVersion(cliInfo.Version);

        if (options.Json)
        {
            jsonOutput.Write(ShadeKitJson.Serialize(envelope));
        }
        else
        {
            VersionTextRenderer.Render(envelope, console);
        }

        return Task.FromResult(new CommandResult(ShadeKitExitCodes.For(envelope.Error)));
    }
}
