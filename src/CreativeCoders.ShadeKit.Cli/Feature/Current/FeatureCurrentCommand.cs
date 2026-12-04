using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Feature.Current;

/// <summary>
/// Implements <c>shade-kit feature current</c>, which shows the current feature and how it was resolved.
/// </summary>
/// <remarks>
/// The command runs <see cref="IFeatureCurrentService.GetCurrentAsync" /> for the current directory and never reads
/// input. With <see cref="FeatureCurrentOptions.Json" /> it writes only the JSON envelope; otherwise it writes the
/// result as text.
/// </remarks>
/// <param name="featureCurrentService">The service that resolves the current feature.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["feature", "current"], Description = "Shows the current feature and how it was resolved.")]
public sealed class FeatureCurrentCommand(
    IFeatureCurrentService featureCurrentService,
    IJsonOutput jsonOutput,
    IAnsiConsole console)
    : ICliCommand<FeatureCurrentOptions>
{
    /// <summary>
    /// Resolves the current feature and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(FeatureCurrentOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var envelope = await featureCurrentService.GetCurrentAsync(Environment.CurrentDirectory).ConfigureAwait(false);

        if (options.Json)
        {
            jsonOutput.Write(ShadeKitJson.Serialize(envelope));
        }
        else
        {
            FeatureTextRenderer.Render(envelope, console);
        }

        return new CommandResult(ShadeKitExitCodes.For(envelope.Error));
    }
}
