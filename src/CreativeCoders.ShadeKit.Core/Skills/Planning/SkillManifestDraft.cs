using CreativeCoders.ShadeKit.Core.Skills.Manifest;

namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Holds the manifest while a plan is made, and gives a copy for each point at which it is saved.
/// </summary>
/// <param name="manifest">The manifest to start with, with resolved paths.</param>
internal sealed class SkillManifestDraft(SkillManifest manifest)
{
    private readonly SortedSet<string> _agents = new SortedSet<string>(manifest.Agents, StringComparer.Ordinal);

    private readonly List<(string SkillName, SkillManifestEntry Entry)> _entries = manifest.Skills
        .SelectMany(skill => skill.Value.Select(entry => (skill.Key, entry)))
        .ToList();

    /// <summary>
    /// Adds the specified agents to the top-level agents.
    /// </summary>
    /// <param name="agents">The agents to add.</param>
    public void AddAgents(IEnumerable<string> agents)
    {
        _agents.UnionWith(agents);
    }

    /// <summary>
    /// Removes the specified agents from the top-level agents.
    /// </summary>
    /// <param name="agents">The agents to remove.</param>
    public void RemoveAgents(IEnumerable<string> agents)
    {
        _agents.ExceptWith(agents);
    }

    /// <summary>
    /// Replaces the entry of a skill folder.
    /// </summary>
    /// <param name="skillName">The name of the skill.</param>
    /// <param name="entry">The new entry; an entry without agents is dropped.</param>
    public void Set(string skillName, SkillManifestEntry entry)
    {
        // The path ends with the name of the skill, so it identifies the entry.
        _entries.RemoveAll(known => SkillPathComparer.Current.Equals(known.Entry.Directory, entry.Directory));

        if (entry.Agents.Count > 0)
        {
            _entries.Add((skillName, entry));
        }
    }

    /// <summary>
    /// Gets the agents that use the specified skills folder for at least one skill.
    /// </summary>
    /// <param name="skillsFolder">The resolved path of the skills folder.</param>
    /// <returns>The agents in ordinal order.</returns>
    public IReadOnlyList<string> GetAgentsOf(string skillsFolder)
    {
        return _entries
            .Select(known => known.Entry)
            .Where(entry => SkillPathComparer.Current.Equals(SkillPlanRequest.GetSkillsFolder(entry), skillsFolder))
            .SelectMany(entry => entry.Agents)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Creates a copy of the current state.
    /// </summary>
    /// <returns>The manifest, without skills that have no entry.</returns>
    public SkillManifest ToManifest()
    {
        var skills = _entries
            .GroupBy(known => known.SkillName, StringComparer.Ordinal)
            .ToDictionary(
                skill => skill.Key,
                IReadOnlyList<SkillManifestEntry> (skill) => skill.Select(known => known.Entry)
                    .OrderBy(entry => entry.Directory, StringComparer.Ordinal).ToList(),
                StringComparer.Ordinal);

        return new SkillManifest(_agents.ToList(), skills);
    }
}
