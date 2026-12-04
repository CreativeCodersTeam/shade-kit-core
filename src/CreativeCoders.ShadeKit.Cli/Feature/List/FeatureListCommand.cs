using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Feature.List;

/// <summary>
/// Implements <c>shade-kit feature list</c>, which lists the features of the repository.
/// </summary>
/// <remarks>
/// The command runs <see cref="IFeatureListService" /> for the current directory and never reads input. With
/// <see cref="FeatureListOptions.Json" /> it writes only the JSON envelope; otherwise it writes the result as text.
/// </remarks>
/// <param name="featureListService">The service that lists the features.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["feature", "list"], Description = "Lists the features of the repository.")]
public sealed class FeatureListCommand(
    IFeatureListService featureListService,
    IJsonOutput jsonOutput,
    IAnsiConsole console)
    : ICliCommand<FeatureListOptions>
{
    /// <summary>
    /// Lists the features that the specified options select and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(FeatureListOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var request = new FeatureListRequest(Environment.CurrentDirectory, options.Phase, options.Active);
        var envelope = await featureListService.ListAsync(request).ConfigureAwait(false);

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
