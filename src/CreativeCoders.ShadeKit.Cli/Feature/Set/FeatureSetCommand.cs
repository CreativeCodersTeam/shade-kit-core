using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Feature.Set;

/// <summary>
/// Implements <c>shade-kit feature set</c>, which makes a feature the current feature.
/// </summary>
/// <remarks>
/// The command runs <see cref="IFeatureCurrentService.SetAsync" /> for the current directory and never reads input.
/// With <see cref="FeatureSetOptions.Json" /> it writes only the JSON envelope; otherwise it writes the result as
/// text.
/// </remarks>
/// <param name="featureCurrentService">The service that writes the current-feature pointer.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["feature", "set"], Description = "Makes a feature the current feature.")]
public sealed class FeatureSetCommand(
    IFeatureCurrentService featureCurrentService,
    IJsonOutput jsonOutput,
    IAnsiConsole console)
    : ICliCommand<FeatureSetOptions>
{
    /// <summary>
    /// Makes the feature that the specified options name the current feature and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(FeatureSetOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var request = new FeatureSetRequest(Environment.CurrentDirectory, options.Id);
        var envelope = await featureCurrentService.SetAsync(request).ConfigureAwait(false);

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
