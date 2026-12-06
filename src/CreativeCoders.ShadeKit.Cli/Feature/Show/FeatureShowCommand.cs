using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Feature.Show;

/// <summary>
/// Implements <c>shade-kit feature show</c>, which shows a feature or the current feature.
/// </summary>
/// <remarks>
/// The command runs <see cref="IFeatureShowService" /> for the current directory and never reads input. With
/// <see cref="FeatureShowOptions.Json" /> it writes only the JSON envelope; otherwise it writes the result as text.
/// </remarks>
/// <param name="featureShowService">The service that reads the feature.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["feature", "show"], Description = "Shows a feature, or the current feature if no ID is given.")]
public sealed class FeatureShowCommand(
    IFeatureShowService featureShowService,
    IJsonOutput jsonOutput,
    IAnsiConsole console)
    : ICliCommand<FeatureShowOptions>
{
    /// <summary>
    /// Reads the feature that the specified options name, or the current feature, and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(FeatureShowOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var request = new FeatureShowRequest(Environment.CurrentDirectory, options.Id);
        var envelope = await featureShowService.ShowAsync(request).ConfigureAwait(false);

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
