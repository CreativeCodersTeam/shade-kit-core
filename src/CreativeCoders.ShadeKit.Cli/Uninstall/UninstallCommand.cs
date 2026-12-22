using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Uninstall;

/// <summary>
/// Implements <c>shade-kit uninstall</c>, which removes the installed skills for the named agents.
/// </summary>
/// <remarks>
/// The command runs <see cref="ISkillUninstallService.Uninstall" /> with the version from <see cref="ICliInfo" />. It
/// needs no repository and never reads input. With <see cref="UninstallOptions.Json" /> it writes only the JSON
/// envelope; otherwise it writes the result as text.
/// </remarks>
/// <param name="cliInfo">The information about the running CLI, which supplies its version.</param>
/// <param name="skillUninstallService">The service that removes the installed skills for the named agents.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["uninstall"], Description = "Removes the SHADE Kit skills for the named agents.")]
public sealed class UninstallCommand(
    ICliInfo cliInfo,
    ISkillUninstallService skillUninstallService,
    IJsonOutput jsonOutput,
    IAnsiConsole console)
    : ICliCommand<UninstallOptions>
{
    /// <summary>
    /// Removes the installed skills for the named agents and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public Task<CommandResult> ExecuteAsync(UninstallOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var envelope = skillUninstallService.Uninstall(
            new SkillUninstallRequest(options.Agent, options.Force, cliInfo.Version));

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
