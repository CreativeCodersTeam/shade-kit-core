namespace CreativeCoders.ShadeKit.Core.Skills.Manifest;

/// <summary>
/// Represents the manifest: which skill lies where, for which agents.
/// </summary>
/// <param name="Agents">The agents the skills were installed for.</param>
/// <param name="Skills">The entries per skill, by the name of the skill.</param>
internal sealed record SkillManifest(
    IReadOnlyList<string> Agents,
    IReadOnlyDictionary<string, IReadOnlyList<SkillManifestEntry>> Skills)
{
    /// <summary>
    /// Gets the manifest of a user folder in which nothing is installed.
    /// </summary>
    /// <value>A manifest without agents and without skills.</value>
    public static SkillManifest Empty { get; } =
        new SkillManifest([], new Dictionary<string, IReadOnlyList<SkillManifestEntry>>());
}

/// <summary>
/// Represents what the manifest records for one skill in one skill folder.
/// </summary>
/// <param name="Directory">
/// The absolute path of the skill folder in the form of the operating system; its last part is the name of the skill.
/// </param>
/// <param name="Agents">The agents the skill lies there for.</param>
/// <param name="Version">The version of the CLI that installed the skill.</param>
/// <param name="Hash">The hash of the written files, as <see cref="SkillHash.Compute" /> returns it.</param>
/// <param name="Files">
/// The paths of the written files relative to the skill folder, with <c>/</c> as separator.
/// </param>
internal sealed record SkillManifestEntry(
    string Directory,
    IReadOnlyList<string> Agents,
    string Version,
    string Hash,
    IReadOnlyList<string> Files);
