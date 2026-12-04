using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Status;

/// <summary>
/// Implements <c>shade-kit status</c>, which shows the workflow state of the current feature.
/// </summary>
/// <remarks>
/// The command runs <see cref="IStatusService" /> for the current directory, changes nothing, and never reads input.
/// With <see cref="StatusOptions.Json" /> it writes only the JSON envelope; otherwise it writes the result as text.
/// </remarks>
/// <param name="statusService">The service that reads the workflow state.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["status"], Description = "Shows the workflow state of the current feature and the skills to call next.")]
public sealed class StatusCommand(IStatusService statusService, IJsonOutput jsonOutput, IAnsiConsole console)
    : ICliCommand<StatusOptions>
{
    /// <summary>
    /// Reads the workflow state of the current feature and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(StatusOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var envelope = await statusService.GetStatusAsync(Environment.CurrentDirectory).ConfigureAwait(false);

        if (options.Json)
        {
            jsonOutput.Write(ShadeKitJson.Serialize(envelope));
        }
        else
        {
            WorkflowTextRenderer.Render(envelope, console);
        }

        return new CommandResult(ShadeKitExitCodes.For(envelope.Error));
    }
}
