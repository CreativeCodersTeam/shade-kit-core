namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Specifies the state of a skill folder compared with the manifest and the shipped skill.
/// </summary>
internal enum SkillFolderState
{
    /// <summary>
    /// Nothing exists at the path, it is a folder without any file or link in it, or it is a folder without an entry in
    /// which the paths of all files of the result are free.
    /// </summary>
    Missing,

    /// <summary>
    /// The path is a symbolic link or a file, so the folder is foreign, also when there is an entry for it.
    /// </summary>
    ForeignLinkOrFile,

    /// <summary>
    /// The folder already holds the files of the result.
    /// </summary>
    Current,

    /// <summary>
    /// The files of the entry are as they were written.
    /// </summary>
    Recorded,

    /// <summary>
    /// There is an entry, but its files were changed.
    /// </summary>
    Modified,

    /// <summary>
    /// The path is a folder without an entry in which something stands at, or above, the path of a file of the result.
    /// </summary>
    ForeignFolder
}

/// <summary>
/// Determines the state of a skill folder.
/// </summary>
internal static class SkillFolderStates
{
    /// <summary>
    /// Determines the state of the specified skill folder.
    /// </summary>
    /// <remarks>
    /// Extra files do not change the state; without an entry, a folder that holds nothing else is missing. A link is never
    /// the same as a file of the skill, whatever it leads to.
    /// </remarks>
    /// <param name="work">The skill folder, its entry, and the result it is compared with.</param>
    /// <param name="facts">What the disk holds there.</param>
    /// <returns>One of the enumeration values that specifies the state; the first one that applies.</returns>
    public static SkillFolderState Determine(SkillFolderWork work, SkillFolderFacts facts)
    {
        return facts.Kind switch
        {
            SkillFolderKind.Missing => SkillFolderState.Missing,
            SkillFolderKind.LinkOrFile => SkillFolderState.ForeignLinkOrFile,
            _ when IsCurrent(work, facts) => SkillFolderState.Current,
            _ when work.Entry is null && HoldsOnlyExtraFiles(work, facts) => SkillFolderState.Missing,
            _ when work.Entry is null => SkillFolderState.ForeignFolder,
            _ when IsRecorded(work, facts) => SkillFolderState.Recorded,
            _ => SkillFolderState.Modified
        };
    }

    private static bool IsCurrent(SkillFolderWork work, SkillFolderFacts facts)
    {
        return work.Result is { } result
               && result.All(file => facts.Files[file.RelativePath].HasContent(file.Content))
               && !(work.Entry?.Files ?? []).Except(result.Select(file => file.RelativePath))
                   .Any(file => IsLeft($"{work.SkillName}/{file}", facts.Files[file]));
    }

    // Only for a folder without an entry, which always has a result.
    private static bool HoldsOnlyExtraFiles(SkillFolderWork work, SkillFolderFacts facts)
    {
        return work.Result!.All(file => facts.Files[file.RelativePath].Occupant is null);
    }

    private static bool IsLeft(string relativePath, SkillFileFacts file)
    {
        // A link at or above the path counts, because it can lead to the old file; a file above the path does not.
        return file.Occupant switch
        {
            { Kind: SkillPathKind.Link } => true,
            { Kind: SkillPathKind.File } occupant => occupant.RelativePath == relativePath,
            _ => false
        };
    }

    private static bool IsRecorded(SkillFolderWork work, SkillFolderFacts facts)
    {
        var files = new List<SkillFile>();

        foreach (var path in work.Entry!.Files)
        {
            if (facts.Files[path].Content is not { } content)
            {
                return false;
            }

            files.Add(new SkillFile(path, content));
        }

        return SkillHash.Compute(files) == work.Entry.Hash;
    }
}
