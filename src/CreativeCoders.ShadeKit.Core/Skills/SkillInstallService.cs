using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills.Planning;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Installs the shipped skills in the user folder for the agents named on the command line.
/// </summary>
/// <param name="userFolder">The user folder that holds the skills folders and the manifest.</param>
/// <param name="fileSystem">The file system that holds the user folder.</param>
/// <param name="skillSource">The skills the running CLI ships with.</param>
public sealed class SkillInstallService(IUserFolder userFolder, IFileSystem fileSystem, ISkillSource skillSource)
    : ISkillInstallService
{
    private readonly SkillRunner _runner = new SkillRunner(userFolder, fileSystem, skillSource);

    /// <inheritdoc />
    public Envelope<SkillInstallationData> Install(SkillInstallRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.CliVersion);

        var parse = SkillAgents.Parse(request.Agents);

        return parse.Agents is { } agents
            ? _runner.Run(SkillOperation.Install, request.Force, request.CliVersion,
                _ => new SkillAgentSelection(agents, []))
            : Envelope<SkillInstallationData>.Failure(parse.Error!, []);
    }
}
