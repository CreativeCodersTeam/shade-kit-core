using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Step.Done;

/// <summary>
/// Implements <c>shade-kit step done</c>, which records a completed workflow step of the current feature.
/// </summary>
/// <remarks>
/// The command runs <see cref="IWorkflowService.StepDoneAsync" /> for the current directory and never reads input. It
/// passes the step on unchanged, so the service decides whether it is valid. With <see cref="StepDoneOptions.Json" />
/// it writes only the JSON envelope; otherwise it writes the result as text.
/// </remarks>
/// <param name="workflowService">The service that records the step.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["step", "done"], Description = "Records a completed workflow step of the current feature.")]
public sealed class StepDoneCommand(IWorkflowService workflowService, IJsonOutput jsonOutput, IAnsiConsole console)
    : ICliCommand<StepDoneOptions>
{
    /// <summary>
    /// Records the step that the specified options name for the current feature and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(StepDoneOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var request = new StepDoneRequest(Environment.CurrentDirectory, options.Step);
        var envelope = await workflowService.StepDoneAsync(request).ConfigureAwait(false);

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
