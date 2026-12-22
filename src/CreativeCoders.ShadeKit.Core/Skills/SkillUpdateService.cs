using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.Skills.Planning;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Updates the skills in the user folder for every agent the manifest names.
/// </summary>
/// <param name="userFolder">The user folder that holds the skills folders and the manifest.</param>
/// <param name="fileSystem">The file system that holds the user folder.</param>
/// <param name="skillSource">The skills the running CLI ships with.</param>
public sealed class SkillUpdateService(IUserFolder userFolder, IFileSystem fileSystem, ISkillSource skillSource)
    : ISkillUpdateService
{
    private readonly SkillRunner _runner = new SkillRunner(userFolder, fileSystem, skillSource);

    /// <inheritdoc />
    public Envelope<SkillInstallationData> Update(SkillUpdateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.CliVersion);

        return _runner.Run(SkillOperation.Install, request.Force, request.CliVersion, SelectInstalledAgents);
    }

    private static SkillAgentSelection SelectInstalledAgents(SkillManifest manifest)
    {
        return new SkillAgentSelection(manifest.Agents, manifest.Agents.Count > 0
            ? []
            :
            [
                new ShadeKitWarning(ShadeKitCodes.NothingInstalled,
                    "No skills are installed. Install them with 'shade-kit install --agent <agent>'.")
            ]);
    }
}
