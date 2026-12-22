using CreativeCoders.ShadeKit.Core.Skills.Manifest;

namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Turns the skill folders of a run and what the disk holds there into a plan.
/// </summary>
/// <remarks>
/// The planner accesses no disk: everything it needs is passed to it, so the plan is complete before the first write.
/// </remarks>
internal static class SkillPlanner
{
    /// <summary>
    /// Plans a run.
    /// </summary>
    /// <param name="layout">The skill folders the run works on.</param>
    /// <param name="facts">
    /// What the disk holds, by the full path of the skill folder, as <see cref="SkillFolderFactsReader.Read" /> returns
    /// it for <paramref name="layout" />.
    /// </param>
    /// <returns>
    /// All conflicts if there is at least one and the request does not force them; otherwise, the actions, the
    /// manifest, and the result of the run.
    /// </returns>
    public static SkillPlan Plan(SkillLayout layout, IReadOnlyDictionary<string, SkillFolderFacts> facts)
    {
        var folders = layout.Folders
            .Select(work => new PlannedFolder(work, SkillFolderRules.Decide(work, facts[work.SkillFolder])))
            .ToList();
        var conflicts = layout.Request.Force ? [] : FindConflicts(folders);

        if (conflicts.Count > 0)
        {
            return new SkillPlan(conflicts, [], FinalManifest: null, []);
        }

        var draft = new SkillManifestDraft(layout.Manifest);
        var actions = CreateActions(layout.Request, folders, draft);
        var finalManifest = draft.ToManifest();
        var directories = CreateReports(folders, draft);

        if (actions.Count == 0)
        {
            return new SkillPlan([], [], IsSame(finalManifest, layout.Request.Manifest) ? null : finalManifest,
                directories);
        }

        // Changes of entries alone need no save of their own when a later save holds them.
        actions[^1] = actions[^1] with { Manifest = finalManifest };

        return new SkillPlan([], actions, FinalManifest: null, directories);
    }

    private static List<SkillConflict> FindConflicts(IEnumerable<PlannedFolder> folders)
    {
        return folders
            .Where(folder => folder.Decision.ConflictCode is not null)
            .Select(folder => new SkillConflict(folder.Decision.ConflictCode!, folder.Work.SkillFolder))
            .OrderBy(conflict => conflict.SkillFolder, StringComparer.Ordinal)
            .ToList();
    }

    private static List<SkillAction> CreateActions(SkillPlanRequest request, IEnumerable<PlannedFolder> folders,
        SkillManifestDraft draft)
    {
        var actions = new List<SkillAction>();

        if (request.Operation == SkillOperation.Install)
        {
            draft.AddAgents(request.Agents);
        }

        foreach (var skill in folders.GroupBy(folder => folder.Work.SkillName, StringComparer.Ordinal))
        {
            // Every new folder is written and recorded before an agent leaves a recorded folder.
            foreach (var folder in skill.Where(folder => folder.IsNew))
            {
                draft.Set(skill.Key, CreateEntry(request, folder, folder.GetAgentsUntilMoved()));
                AddAction(folder);
            }

            foreach (var folder in skill)
            {
                draft.Set(skill.Key, CreateEntry(request, folder, folder.Work.AgentsAfter));

                if (!folder.IsNew)
                {
                    AddAction(folder);
                }
            }
        }

        if (request.Operation == SkillOperation.Uninstall)
        {
            draft.RemoveAgents(request.Agents);
        }

        return actions;

        void AddAction(PlannedFolder folder)
        {
            if (folder.Decision.Changes is { } changes)
            {
                actions.Add(new SkillAction(folder.Work.SkillsFolder, folder.Work.SkillName, changes,
                    draft.ToManifest()));
            }
        }
    }

    private static SkillManifestEntry CreateEntry(SkillPlanRequest request, PlannedFolder folder,
        IReadOnlyList<string> agents)
    {
        return folder.Decision.RecordedFiles is { } files
            ? new SkillManifestEntry(folder.Work.SkillFolder, agents, request.CliVersion, SkillHash.Compute(files),
                files.Select(file => file.RelativePath).Order(StringComparer.Ordinal).ToList())
            : folder.Work.Entry! with { Agents = agents };
    }

    private static List<SkillDirectoryReport> CreateReports(IEnumerable<PlannedFolder> folders,
        SkillManifestDraft draft)
    {
        return folders
            // A move is reported once, under the new folder.
            .Where(folder => folder.Work is not { Role: SkillFolderRole.MovedAway, AgentsAfter.Count: 0 })
            .GroupBy(folder => folder.Work.SkillsFolder, SkillPathComparer.Current)
            .OrderBy(directory => directory.Key, StringComparer.Ordinal)
            .Select(directory => new SkillDirectoryReport(directory.Key, draft.GetAgentsOf(directory.Key),
                directory.Select(folder => new SkillReport(folder.Work.SkillName,
                    folder.Work.IsMoveTarget ? SkillResult.Moved : folder.Decision.Result)).ToList()))
            .ToList();
    }

    private static bool IsSame(SkillManifest left, SkillManifest right)
    {
        return SkillManifestFormat.Serialize(left).SequenceEqual(SkillManifestFormat.Serialize(right));
    }

    private sealed record PlannedFolder(SkillFolderWork Work, SkillFolderDecision Decision)
    {
        public bool IsNew => Work.Role == SkillFolderRole.New;

        public List<string> GetAgentsUntilMoved()
        {
            return (Work.Entry?.Agents ?? []).Union(Work.AgentsAfter).Order(StringComparer.Ordinal).ToList();
        }
    }
}
