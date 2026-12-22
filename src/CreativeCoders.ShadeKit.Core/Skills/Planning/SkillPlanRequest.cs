using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.Skills.Transformation;

namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Specifies what a run does for its agents.
/// </summary>
internal enum SkillOperation
{
    /// <summary>
    /// Brings the agents to the skills of the running CLI, as <c>install</c> and <c>update</c> do.
    /// </summary>
    Install,

    /// <summary>
    /// Takes the skills away from the agents, as <c>uninstall</c> does.
    /// </summary>
    Uninstall
}

/// <summary>
/// Represents what a run is to do, before anything but the manifest is read from the disk.
/// </summary>
internal sealed record SkillPlanRequest
{
    /// <summary>
    /// Gets the operation of the run.
    /// </summary>
    /// <value>One of the enumeration values that specifies what the run does for its agents.</value>
    public required SkillOperation Operation { get; init; }

    /// <summary>
    /// Gets the agents the run works for.
    /// </summary>
    /// <value>Known agents, each once: the named ones, or for <c>update</c> all agents of the manifest.</value>
    public required IReadOnlyList<string> Agents { get; init; }

    /// <summary>
    /// Gets a value that indicates whether conflicts are overwritten.
    /// </summary>
    /// <value>
    /// <see langword="true" /> to plan the actions of <c>--force</c>; <see langword="false" /> to report conflicts.
    /// </value>
    public required bool Force { get; init; }

    /// <summary>
    /// Gets the version that is recorded for written skills.
    /// </summary>
    /// <value>The SemVer version of the running CLI without build metadata.</value>
    public required string CliVersion { get; init; }

    /// <summary>
    /// Gets the user folder.
    /// </summary>
    /// <value>The absolute path of the user folder; links in it are not resolved.</value>
    public required string UserFolder { get; init; }

    /// <summary>
    /// Gets the manifest as it was loaded.
    /// </summary>
    /// <value>A valid manifest; links in its paths can be unresolved.</value>
    public required SkillManifest Manifest { get; init; }

    /// <summary>
    /// Gets the skills the running CLI ships with.
    /// </summary>
    /// <value>The skills before the transformation.</value>
    public required IReadOnlyList<ShippedSkill> Skills { get; init; }

    /// <summary>
    /// Gets the target table.
    /// </summary>
    /// <value>A table with a row for every known agent. The default is <see cref="SkillTargets.Shipped" />.</value>
    public SkillTargets Targets { get; init; } = SkillTargets.Shipped;

    /// <summary>
    /// Gets the transformation pipeline.
    /// </summary>
    /// <value>
    /// The pipeline every skill runs through before it is compared or written. The default is
    /// <see cref="SkillPipeline.Shipped" />.
    /// </value>
    public SkillPipeline Pipeline { get; init; } = SkillPipeline.Shipped;

    /// <summary>
    /// Gets every skills folder whose links must be resolved before the run can be planned.
    /// </summary>
    /// <returns>
    /// The unresolved paths, each once: the folders of all entries of the manifest and, for
    /// <see cref="SkillOperation.Install" />, the new folders of <see cref="Agents" />.
    /// </returns>
    public IReadOnlyList<string> GetSkillsFolders()
    {
        var recordedFolders = Manifest.Skills.Values.SelectMany(entries => entries).Select(GetSkillsFolder);
        var newFolders = Operation == SkillOperation.Install ? Agents.Select(GetNewSkillsFolder) : [];

        return recordedFolders.Concat(newFolders).Distinct(SkillPathComparer.Current).ToList();
    }

    /// <summary>
    /// Gets the skills folder that the target table gives for the specified agent.
    /// </summary>
    /// <param name="agent">The name of the agent.</param>
    /// <returns>The absolute path of the skills folder; links in it are not resolved.</returns>
    public string GetNewSkillsFolder(string agent)
    {
        return Targets.ForAgent(agent).GetSkillsFolder(UserFolder);
    }

    /// <summary>
    /// Gets the skills folder that holds the skill folder of the specified entry.
    /// </summary>
    /// <param name="entry">The entry of the manifest.</param>
    /// <returns>The absolute path of the skills folder.</returns>
    public static string GetSkillsFolder(SkillManifestEntry entry)
    {
        // The manifest is valid, so the last part of the path is the name of the skill and there is a folder above it.
        return Path.GetDirectoryName(entry.Directory)!;
    }
}
