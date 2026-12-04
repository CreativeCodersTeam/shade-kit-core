using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Feature.New;

/// <summary>
/// Implements <c>shade-kit feature new</c>, which creates a feature from a text, a file, or a GitHub issue.
/// </summary>
/// <remarks>
/// The command runs <see cref="IFeatureNewService" /> for the current directory and never reads input. With
/// <see cref="FeatureNewOptions.Json" /> it writes only the JSON envelope; otherwise it writes the result as text.
/// </remarks>
/// <param name="featureNewService">The service that creates the feature.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["feature", "new"], Description = "Creates a feature from a text, a file, or a GitHub issue.")]
public sealed class FeatureNewCommand(
    IFeatureNewService featureNewService,
    IJsonOutput jsonOutput,
    IAnsiConsole console)
    : ICliCommand<FeatureNewOptions>
{
    /// <summary>
    /// Creates the feature that the specified options describe and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public async Task<CommandResult> ExecuteAsync(FeatureNewOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var request = new FeatureNewRequest(Environment.CurrentDirectory, options.Source ?? string.Empty,
            options.Title, options.Slug, options.Profile);
        var envelope = await featureNewService.CreateAsync(request).ConfigureAwait(false);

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
