using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Represents what the action tables say about one skill folder.
/// </summary>
/// <param name="ConflictCode">
/// The warning code of the conflict, or <see langword="null" /> if there is none. The other values of a conflict apply
/// only with <c>--force</c>.
/// </param>
/// <param name="Result">
/// One of the enumeration values that specifies the result for the folder, before a move is considered.
/// </param>
/// <param name="Changes">
/// The changes to the files, or <see langword="null" /> if they stay as they are.
/// </param>
/// <param name="RecordedFiles">
/// The files the entry records from now on, or <see langword="null" /> if it keeps what it records.
/// </param>
internal sealed record SkillFolderDecision(
    string? ConflictCode,
    SkillResult Result,
    SkillFileChanges? Changes,
    IReadOnlyList<SkillFile>? RecordedFiles);

/// <summary>
/// Decides what happens to a skill folder, from its state and from who uses it after the run.
/// </summary>
internal static class SkillFolderRules
{
    /// <summary>
    /// Decides what happens to the specified skill folder.
    /// </summary>
    /// <param name="work">The skill folder and its use before and after the run.</param>
    /// <param name="facts">What the disk holds there.</param>
    /// <returns>The decision for the folder.</returns>
    public static SkillFolderDecision Decide(SkillFolderWork work, SkillFolderFacts facts)
    {
        var state = SkillFolderStates.Determine(work, facts);

        if (work.Role == SkillFolderRole.New)
        {
            return DecideNewFolder(work, facts, state);
        }

        return work.AgentsAfter.Count == 0
            ? DecideFolderWithoutAgents(work, facts, state)
            : DecideFolderOfOtherAgents(work, facts, state);
    }

    // Table A.
    private static SkillFolderDecision DecideNewFolder(SkillFolderWork work, SkillFolderFacts facts,
        SkillFolderState state)
    {
        var files = work.Result!;

        return state switch
        {
            SkillFolderState.Missing => new SkillFolderDecision(ConflictCode: null, SkillResult.Created,
                new SkillFileChanges([], files, []), files),
            SkillFolderState.Current => new SkillFolderDecision(ConflictCode: null, SkillResult.Unchanged,
                Changes: null, files),
            SkillFolderState.Recorded => new SkillFolderDecision(
                HasForeignFileAtNewFile(work, facts) ? ShadeKitCodes.SkillModified : null, SkillResult.Updated,
                Replace(work, facts, state, files), files),
            _ => new SkillFolderDecision(GetConflictCode(state), SkillResult.Updated,
                Replace(work, facts, state, files), files)
        };
    }

    // Table B.
    private static SkillFolderDecision DecideFolderWithoutAgents(SkillFolderWork work, SkillFolderFacts facts,
        SkillFolderState state)
    {
        var changes = state switch
        {
            SkillFolderState.Missing => null,
            SkillFolderState.ForeignLinkOrFile => new SkillFileChanges([work.SkillName], [], []),
            SkillFolderState.Current => new SkillFileChanges([], [],
                work.Result!.Select(file => file.RelativePath).ToList()),
            _ => new SkillFileChanges(FindLinks(facts, work.Entry!.Files), [], work.Entry.Files)
        };

        return new SkillFolderDecision(GetConflictCode(state), SkillResult.Removed, changes, RecordedFiles: null);
    }

    // Table C.
    private static SkillFolderDecision DecideFolderOfOtherAgents(SkillFolderWork work, SkillFolderFacts facts,
        SkillFolderState state)
    {
        var conflictCode = GetConflictCode(state);

        return conflictCode is not null && work.ResultForRemainingAgents is { } files
            ? new SkillFolderDecision(conflictCode, SkillResult.Updated, Replace(work, facts, state, files), files)
            : new SkillFolderDecision(conflictCode, SkillResult.Unchanged, Changes: null, RecordedFiles: null);
    }

    private static string? GetConflictCode(SkillFolderState state)
    {
        return state switch
        {
            SkillFolderState.Modified => ShadeKitCodes.SkillModified,
            SkillFolderState.ForeignLinkOrFile or SkillFolderState.ForeignFolder => ShadeKitCodes.SkillNotManaged,
            _ => null
        };
    }

    private static bool HasForeignFileAtNewFile(SkillFolderWork work, SkillFolderFacts facts)
    {
        return work.Result!
            .ExceptBy(work.Entry!.Files, file => file.RelativePath)
            .Any(file => facts.Files[file.RelativePath] is { Occupant.Kind: not SkillPathKind.Folder } found
                         && !found.HasContent(file.Content));
    }

    private static SkillFileChanges Replace(SkillFolderWork work, SkillFolderFacts facts, SkillFolderState state,
        IReadOnlyList<SkillFile> files)
    {
        if (state == SkillFolderState.ForeignLinkOrFile)
        {
            return new SkillFileChanges([work.SkillName], files, []);
        }

        var paths = files.Select(file => file.RelativePath).ToList();
        var oldPaths = (work.Entry?.Files ?? []).Except(paths).ToList();
        var toRemove = FindFilesAbove(work, facts, paths).Concat(FindLinks(facts, paths.Concat(oldPaths)));

        return new SkillFileChanges(toRemove.Distinct().ToList(), files, oldPaths);
    }

    private static List<string> FindLinks(SkillFolderFacts facts, IEnumerable<string> paths)
    {
        return paths
            .Select(path => facts.Files[path].Occupant)
            .OfType<SkillPathOccupant>()
            .Where(occupant => occupant.Kind == SkillPathKind.Link)
            .Select(occupant => occupant.RelativePath)
            .Distinct()
            .ToList();
    }

    private static IEnumerable<string> FindFilesAbove(SkillFolderWork work, SkillFolderFacts facts,
        IEnumerable<string> paths)
    {
        return paths
            .Where(path => facts.Files[path].Occupant is { Kind: SkillPathKind.File } occupant
                           && occupant.RelativePath != $"{work.SkillName}/{path}")
            .Select(path => facts.Files[path].Occupant!.RelativePath);
    }
}
