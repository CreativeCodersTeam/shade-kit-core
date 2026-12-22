using CreativeCoders.ShadeKit.Core.Skills.Manifest;

namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Represents which agents use one skill folder before and after a run.
/// </summary>
/// <param name="SkillsFolder">The resolved path of the skills folder that holds the skill folder.</param>
/// <param name="Entry">The entry for the folder, or <see langword="null" /> if there is none.</param>
/// <param name="AgentsBefore">The agents of the entry, in ordinal order.</param>
/// <param name="JoiningAgents">
/// The agents of the run for which this is the new folder, also when they already use it.
/// </param>
/// <param name="AgentsAfter">The agents that use the folder after the run, in ordinal order.</param>
internal sealed record SkillFolderUsage(
    string SkillsFolder,
    SkillManifestEntry? Entry,
    IReadOnlyList<string> AgentsBefore,
    IReadOnlyList<string> JoiningAgents,
    IReadOnlyList<string> AgentsAfter)
{
    /// <summary>
    /// Works out the use of all folders of one skill that a run works on.
    /// </summary>
    /// <param name="entries">The entries of the skill, at most one per folder.</param>
    /// <param name="agents">The agents the run works for.</param>
    /// <param name="newFolders">
    /// The new skills folder per agent of the run; empty if the agents lose the skill.
    /// </param>
    /// <returns>
    /// The new folders and the folders of the entries that name one of <paramref name="agents" />, each once, in
    /// ordinal order of the path.
    /// </returns>
    public static IReadOnlyList<SkillFolderUsage> Create(IReadOnlyList<SkillManifestEntry> entries,
        IReadOnlyList<string> agents, IReadOnlyDictionary<string, string> newFolders)
    {
        var entriesByFolder = entries.ToDictionary(SkillPlanRequest.GetSkillsFolder, SkillPathComparer.Current);

        var recordedFolders = entriesByFolder
            .Where(entry => entry.Value.Agents.Intersect(agents).Any())
            .Select(entry => entry.Key);

        return newFolders.Values
            .Concat(recordedFolders)
            .Distinct(SkillPathComparer.Current)
            .Order(StringComparer.Ordinal)
            .Select(folder => Create(folder, entriesByFolder.GetValueOrDefault(folder), agents, newFolders))
            .ToList();
    }

    /// <summary>
    /// Determines whether the skill moves from the specified folder to this one and leaves no copy behind.
    /// </summary>
    /// <param name="other">The use of another folder of the same skill.</param>
    /// <returns>
    /// <see langword="true" /> if an agent of <paramref name="other" /> has its new folder here and no agent is left
    /// there; otherwise, <see langword="false" />.
    /// </returns>
    public bool TakesOverFrom(SkillFolderUsage other)
    {
        return other.AgentsAfter.Count == 0 && other.AgentsBefore.Intersect(JoiningAgents).Any();
    }

    private static SkillFolderUsage Create(string folder, SkillManifestEntry? entry, IReadOnlyList<string> agents,
        IReadOnlyDictionary<string, string> newFolders)
    {
        var agentsBefore = (entry?.Agents ?? []).Order(StringComparer.Ordinal).ToList();
        var joiningAgents = newFolders
            .Where(newFolder => SkillPathComparer.Current.Equals(newFolder.Value, folder))
            .Select(newFolder => newFolder.Key)
            .ToList();
        var agentsAfter = agentsBefore.Except(agents).Union(joiningAgents).Order(StringComparer.Ordinal).ToList();

        return new SkillFolderUsage(folder, entry, agentsBefore, joiningAgents, agentsAfter);
    }
}
