using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Plan.Approve;

/// <summary>
/// Implements <c>shade-kit plan approve</c>, which records the approval of the development plan of the current
/// feature.
/// </summary>
/// <remarks>
/// The command runs <see cref="IWorkflowService.ApprovePlanAsync" /> for the current directory and never reads input.
/// With <see cref="PlanApproveOptions.Json" /> it writes only the JSON envelope; otherwise it writes the result as
/// text.
/// </remarks>
/// <param name="workflowService">The service that records the approval.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["plan", "approve"],
    Description = "Records the approval of the development plan of the current feature.")]
public sealed class PlanApproveCommand(IWorkflowService workflowService, IJsonOutput jsonOutput, IAnsiConsole console)
    : ICliCommand<PlanApproveOptions>
{
    /// <summary>
    /// Records the approval of the development plan of the current feature and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(PlanApproveOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var envelope = await workflowService.ApprovePlanAsync(Environment.CurrentDirectory).ConfigureAwait(false);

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
