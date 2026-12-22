using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Update;

/// <summary>
/// Implements <c>shade-kit update</c>, which updates the installed skills.
/// </summary>
/// <remarks>
/// The command runs <see cref="ISkillUpdateService.Update" /> with the version from <see cref="ICliInfo" />. It needs
/// no repository and never reads input. With <see cref="UpdateOptions.Json" /> it writes only the JSON envelope;
/// otherwise it writes the result as text.
/// </remarks>
/// <param name="cliInfo">The information about the running CLI, which supplies its version.</param>
/// <param name="skillUpdateService">The service that updates the skills of every installed agent.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["update"], Description = "Updates the SHADE Kit skills of all installed agents to this CLI.")]
public sealed class UpdateCommand(
    ICliInfo cliInfo,
    ISkillUpdateService skillUpdateService,
    IJsonOutput jsonOutput,
    IAnsiConsole console)
    : ICliCommand<UpdateOptions>
{
    /// <summary>
    /// Updates the skills of every installed agent and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public Task<CommandResult> ExecuteAsync(UpdateOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var envelope = skillUpdateService.Update(
            new SkillUpdateRequest(options.Force, cliInfo.Version));

        if (options.Json)
        {
            jsonOutput.Write(ShadeKitJson.Serialize(envelope));
        }
        else
        {
            SkillInstallationTextRenderer.Render(envelope, console);
        }

        return Task.FromResult(new CommandResult(ShadeKitExitCodes.For(envelope.Error)));
    }
}
