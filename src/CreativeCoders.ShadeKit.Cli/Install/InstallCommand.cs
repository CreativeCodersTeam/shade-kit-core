using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Install;

/// <summary>
/// Implements <c>shade-kit install</c>, which installs the skills for the named agents.
/// </summary>
/// <remarks>
/// The command runs <see cref="ISkillInstallService.Install" /> with the version from <see cref="ICliInfo" />. It needs
/// no repository and never reads input. With <see cref="InstallOptions.Json" /> it writes only the JSON envelope;
/// otherwise it writes the result as text.
/// </remarks>
/// <param name="cliInfo">The information about the running CLI, which supplies its version.</param>
/// <param name="skillInstallService">The service that installs the shipped skills for the named agents.</param>
/// <param name="jsonOutput">The channel for the JSON envelope.</param>
/// <param name="console">The console for the text result.</param>
[CliCommand(["install"], Description = "Installs the SHADE Kit skills for the named agents.")]
public sealed class InstallCommand(
    ICliInfo cliInfo,
    ISkillInstallService skillInstallService,
    IJsonOutput jsonOutput,
    IAnsiConsole console)
    : ICliCommand<InstallOptions>
{
    /// <summary>
    /// Installs the shipped skills for the named agents and writes the result.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result carries the exit code that
    /// <see cref="ShadeKitExitCodes.For" /> returns for the error of the envelope.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    public Task<CommandResult> ExecuteAsync(InstallOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var envelope = skillInstallService.Install(
            new SkillInstallRequest(options.Agent, options.Force, cliInfo.Version));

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
