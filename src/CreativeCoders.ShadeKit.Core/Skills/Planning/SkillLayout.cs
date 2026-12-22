using CreativeCoders.ShadeKit.Core.Skills.Manifest;

namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Specifies why a run works on a skill folder.
/// </summary>
internal enum SkillFolderRole
{
    /// <summary>
    /// The folder is the new folder of an agent the run works for, and the skill is shipped.
    /// </summary>
    New,

    /// <summary>
    /// The folder is only a recorded folder: the skill moves to another folder for at least one agent.
    /// </summary>
    MovedAway,

    /// <summary>
    /// Agents lose the skill, because of <c>uninstall</c> or because it is no longer shipped.
    /// </summary>
    TakenAway
}

/// <summary>
/// Represents one skill folder a run works on, and who uses it before and after the run.
/// </summary>
internal sealed record SkillFolderWork
{
    /// <summary>
    /// Gets the name of the skill.
    /// </summary>
    /// <value>The name, which is also the name of the skill folder.</value>
    public required string SkillName { get; init; }

    /// <summary>
    /// Gets the skills folder that holds the skill folder.
    /// </summary>
    /// <value>The absolute path with links resolved.</value>
    public required string SkillsFolder { get; init; }

    /// <summary>
    /// Gets the reason for which the run works on the folder.
    /// </summary>
    /// <value>One of the enumeration values that specifies the reason.</value>
    public required SkillFolderRole Role { get; init; }

    /// <summary>
    /// Gets the entry of the manifest for the folder.
    /// </summary>
    /// <value>
    /// The entry, or <see langword="null" /> if there is none, which is possible only for
    /// <see cref="SkillFolderRole.New" />.
    /// </value>
    public required SkillManifestEntry? Entry { get; init; }

    /// <summary>
    /// Gets the agents that use the folder after the run.
    /// </summary>
    /// <value>The agents in ordinal order; empty when none is left.</value>
    public required IReadOnlyList<string> AgentsAfter { get; init; }

    /// <summary>
    /// Gets a value that indicates whether the skill moves to this folder and leaves no old copy behind.
    /// </summary>
    /// <value>
    /// <see langword="true" /> if no agent is left in a recorded folder from which the skill moves here; otherwise,
    /// <see langword="false" />.
    /// </value>
    public required bool IsMoveTarget { get; init; }

    /// <summary>
    /// Gets the files with which the content of the folder is compared.
    /// </summary>
    /// <remarks>
    /// These are the files for the agents after the run for <see cref="SkillFolderRole.New" />, and for the agents
    /// before the run otherwise.
    /// </remarks>
    /// <value>The transformed files, or <see langword="null" /> if the skill is no longer shipped.</value>
    public required IReadOnlyList<SkillFile>? Result { get; init; }

    /// <summary>
    /// Gets the files with which <c>--force</c> repairs a folder from which the skill moves away for some agents.
    /// </summary>
    /// <value>
    /// The transformed files for the agents that are left, or <see langword="null" /> if the folder is not such a
    /// folder.
    /// </value>
    public required IReadOnlyList<SkillFile>? ResultForRemainingAgents { get; init; }

    /// <summary>
    /// Gets the absolute path of the skill folder.
    /// </summary>
    /// <value>The path in the form of the operating system; the skill folder itself is not resolved.</value>
    public string SkillFolder => Path.Combine(SkillsFolder, SkillName);

    /// <summary>
    /// Gets the paths of all files that matter for the plan.
    /// </summary>
    /// <returns>
    /// The files of the entry and of the results, each once, relative to the skill folder.
    /// </returns>
    public IReadOnlyList<string> GetRelevantFiles()
    {
        return (Entry?.Files ?? [])
            .Concat((Result ?? []).Select(file => file.RelativePath))
            .Concat((ResultForRemainingAgents ?? []).Select(file => file.RelativePath))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}

/// <summary>
/// Represents which skill folders a run works on, before their content is known.
/// </summary>
/// <param name="Request">What the run is to do.</param>
/// <param name="Manifest">
/// The manifest of the request with resolved paths, in which entries for the same folder are merged.
/// </param>
/// <param name="Folders">
/// The skill folders in ordinal order of the skill and then of the path, each once. All other folders stay untouched.
/// </param>
internal sealed record SkillLayout(
    SkillPlanRequest Request,
    SkillManifest Manifest,
    IReadOnlyList<SkillFolderWork> Folders)
{
    /// <summary>
    /// Works out which agents use which skill folder after the run.
    /// </summary>
    /// <param name="request">What the run is to do.</param>
    /// <param name="resolvedFolders">
    /// The resolved path for each path that <see cref="SkillPlanRequest.GetSkillsFolders" /> returns.
    /// </param>
    /// <returns>The skill folders the run works on.</returns>
    public static SkillLayout Create(SkillPlanRequest request, IReadOnlyDictionary<string, string> resolvedFolders)
    {
        var manifest = SkillManifestMerger.Merge(request.Manifest, resolvedFolders);
        var shippedSkills = request.Skills.ToDictionary(skill => skill.Name, StringComparer.Ordinal);
        var newFolders = request.Operation == SkillOperation.Install
            ? request.Agents.ToDictionary(agent => agent, agent => resolvedFolders[request.GetNewSkillsFolder(agent)])
            : [];

        var folders = shippedSkills.Keys.Union(manifest.Skills.Keys, StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .SelectMany(name => CreateFolders(request, name, shippedSkills.GetValueOrDefault(name),
                manifest.Skills.GetValueOrDefault(name, []), newFolders));

        return new SkillLayout(request, manifest, folders.ToList());
    }

    private static IEnumerable<SkillFolderWork> CreateFolders(SkillPlanRequest request, string skillName,
        ShippedSkill? shippedSkill, IReadOnlyList<SkillManifestEntry> entries,
        IReadOnlyDictionary<string, string> newFolders)
    {
        // Only a shipped skill has new folders; an agent of the run loses every other skill.
        var usages = SkillFolderUsage.Create(entries, request.Agents,
            shippedSkill is null ? new Dictionary<string, string>() : newFolders);
        var roleOfRecordedFolder = shippedSkill is not null && request.Operation == SkillOperation.Install
            ? SkillFolderRole.MovedAway
            : SkillFolderRole.TakenAway;

        return usages.Select(usage =>
        {
            var role = usage.JoiningAgents.Count > 0 ? SkillFolderRole.New : roleOfRecordedFolder;
            var isRepairable = role == SkillFolderRole.MovedAway && usage.AgentsAfter.Count > 0;

            return new SkillFolderWork
            {
                SkillName = skillName,
                SkillsFolder = usage.SkillsFolder,
                Role = role,
                Entry = usage.Entry,
                AgentsAfter = usage.AgentsAfter,
                IsMoveTarget = usages.Any(usage.TakesOverFrom),
                Result = GetResult(role == SkillFolderRole.New ? usage.AgentsAfter : usage.AgentsBefore),
                ResultForRemainingAgents = isRepairable ? GetResult(usage.AgentsAfter) : null
            };
        });

        IReadOnlyList<SkillFile>? GetResult(IReadOnlyList<string> agents)
        {
            return shippedSkill is null
                ? null
                : request.Pipeline.Run(shippedSkill, request.Targets.ForAgent(agents[0]).Target, request.CliVersion);
        }
    }
}
