using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.Skills.Planning;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Removes the skills in the user folder for the agents named on the command line.
/// </summary>
/// <param name="userFolder">The user folder that holds the skills folders and the manifest.</param>
/// <param name="fileSystem">The file system that holds the user folder.</param>
/// <param name="skillSource">The skills the running CLI ships with.</param>
public sealed class SkillUninstallService(IUserFolder userFolder, IFileSystem fileSystem, ISkillSource skillSource)
    : ISkillUninstallService
{
    private readonly SkillRunner _runner = new SkillRunner(userFolder, fileSystem, skillSource);

    /// <inheritdoc />
    public Envelope<SkillInstallationData> Uninstall(SkillUninstallRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.CliVersion);

        var parse = SkillAgents.Parse(request.Agents);

        return parse.Agents is { } agents
            ? _runner.Run(SkillOperation.Uninstall, request.Force, request.CliVersion,
                manifest => SelectInstalledAgents(manifest, agents))
            : Envelope<SkillInstallationData>.Failure(parse.Error!, []);
    }

    private static SkillAgentSelection SelectInstalledAgents(SkillManifest manifest, IReadOnlyList<string> agents)
    {
        var installed = agents.Intersect(manifest.Agents, StringComparer.Ordinal).ToList();
        var notInstalled = agents.Except(installed, StringComparer.Ordinal).ToList();

        return new SkillAgentSelection(installed, notInstalled.Count == 0
            ? []
            :
            [
                new ShadeKitWarning(ShadeKitCodes.NothingInstalled,
                    $"No skills are installed for: {string.Join(", ", notInstalled)}.")
            ]);
    }
}
