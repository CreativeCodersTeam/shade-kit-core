using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Init;

/// <summary>
/// Implements <c>shade-kit init</c>, which sets up the SHADE Kit structure in the current git repository.
/// </summary>
/// <remarks>
/// The command runs <see cref="IInitService" /> for the current directory and never reads input. With
/// <see cref="InitOptions.Json" /> it writes only the JSON envelope; otherwise it writes the result as text.
/// </remarks>
/// <param name="initService">The service that runs <c>init</c>.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
/// <param name="cliInfo">The information about the running CLI.</param>
[CliCommand(["init"], Description = "Sets up the SHADE Kit structure in the current git repository.")]
public sealed class InitCommand(
    IInitService initService,
    IJsonOutput jsonOutput,
    IAnsiConsole console,
    ICliInfo cliInfo)
    : ICliCommand<InitOptions>
{
    /// <summary>
    /// Runs <c>init</c> for the current directory and writes its result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code:
    /// <see cref="ShadeKitExitCodes.Success" /> if <c>init</c> succeeded; otherwise,
    /// <see cref="ShadeKitExitCodes.Failure" />.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(InitOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var request = new InitRequest(Environment.CurrentDirectory, cliInfo.Version);
        var envelope = await initService.InitializeAsync(request).ConfigureAwait(false);

        if (options.Json)
        {
            jsonOutput.Write(ShadeKitJson.Serialize(envelope));
        }
        else
        {
            InitTextRenderer.Render(envelope, console);
        }

        return new CommandResult(envelope.Ok ? ShadeKitExitCodes.Success : ShadeKitExitCodes.Failure);
    }
}
