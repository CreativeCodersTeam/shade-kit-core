using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Feature.Drop;

/// <summary>
/// Implements <c>shade-kit feature drop</c>, which deletes the folder of an unwanted feature.
/// </summary>
/// <remarks>
/// The command runs <see cref="IFeatureDropService.DropAsync" /> for the current directory. With
/// <see cref="FeatureDropOptions.Json" /> it writes only the JSON envelope and never asks; otherwise it writes the
/// result as text, and the human can confirm the deletion at the terminal.
/// </remarks>
/// <param name="featureDropService">The service that deletes the feature.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["feature", "drop"], Description = "Deletes the folder of an unwanted feature.")]
public sealed class FeatureDropCommand(
    IFeatureDropService featureDropService,
    IJsonOutput jsonOutput,
    IAnsiConsole console)
    : ICliCommand<FeatureDropOptions>
{
    /// <summary>
    /// Deletes the feature that the specified options name and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(FeatureDropOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var request = new FeatureDropRequest(Environment.CurrentDirectory, options.Id, Confirmed: options.Yes,
            AllowPrompt: !options.Json);
        var envelope = await featureDropService.DropAsync(request).ConfigureAwait(false);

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
