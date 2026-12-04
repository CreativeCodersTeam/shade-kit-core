using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Phase.Enter;

/// <summary>
/// Implements <c>shade-kit phase enter</c>, which moves the current feature into its next phase.
/// </summary>
/// <remarks>
/// The command runs <see cref="IWorkflowService.EnterPhaseAsync" /> for the current directory and never reads input. It
/// passes the phase on unchanged, so the service decides whether it is valid. With
/// <see cref="PhaseEnterOptions.Json" /> it writes only the JSON envelope; otherwise it writes the result as text.
/// </remarks>
/// <param name="workflowService">The service that changes the phase.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["phase", "enter"], Description = "Moves the current feature into the specified next phase.")]
public sealed class PhaseEnterCommand(IWorkflowService workflowService, IJsonOutput jsonOutput, IAnsiConsole console)
    : ICliCommand<PhaseEnterOptions>
{
    /// <summary>
    /// Moves the current feature into the phase that the specified options name and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(PhaseEnterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var request = new PhaseEnterRequest(Environment.CurrentDirectory, options.Phase);
        var envelope = await workflowService.EnterPhaseAsync(request).ConfigureAwait(false);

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
