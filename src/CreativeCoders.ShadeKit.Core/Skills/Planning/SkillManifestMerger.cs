using CreativeCoders.ShadeKit.Core.Skills.Manifest;

namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Moves the entries of a manifest to resolved paths and merges the entries that then name the same skill folder.
/// </summary>
internal static class SkillManifestMerger
{
    /// <summary>
    /// Creates the manifest with resolved paths.
    /// </summary>
    /// <param name="manifest">The manifest to convert.</param>
    /// <param name="resolvedFolders">The resolved path for the skills folder of every entry.</param>
    /// <returns>
    /// A manifest in which every skill has at most one entry per skill folder. A merged entry has the agents of all its
    /// entries, and everything else from the entry that already named the resolved path, otherwise from the first one
    /// by <see cref="SkillManifestEntry.Directory" />.
    /// </returns>
    public static SkillManifest Merge(SkillManifest manifest, IReadOnlyDictionary<string, string> resolvedFolders)
    {
        var skills = manifest.Skills.ToDictionary(
            skill => skill.Key,
            IReadOnlyList<SkillManifestEntry> (skill) => skill.Value
                .GroupBy(entry => Path.Combine(resolvedFolders[SkillPlanRequest.GetSkillsFolder(entry)], skill.Key),
                    SkillPathComparer.Current)
                .Select(entries => MergeEntries(entries.Key, entries))
                .ToList(),
            StringComparer.Ordinal);

        return manifest with { Skills = skills };
    }

    private static SkillManifestEntry MergeEntries(string skillFolder, IEnumerable<SkillManifestEntry> entries)
    {
        var ordered = entries
            .OrderByDescending(entry => SkillPathComparer.Current.Equals(entry.Directory, skillFolder))
            .ThenBy(entry => entry.Directory, StringComparer.Ordinal)
            .ToList();

        return ordered[0] with
        {
            Directory = skillFolder,
            Agents = ordered.SelectMany(entry => entry.Agents).Distinct().Order(StringComparer.Ordinal).ToList()
        };
    }
}
