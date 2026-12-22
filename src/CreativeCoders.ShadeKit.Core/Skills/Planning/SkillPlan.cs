using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;

namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Represents everything a run does, decided before the first write.
/// </summary>
/// <remarks>
/// When <see cref="Conflicts" /> is not empty, the run must write nothing, and all other lists are empty. Otherwise,
/// the run carries out <see cref="Actions" /> in their order and then saves <see cref="FinalManifest" />, if there is
/// one.
/// </remarks>
/// <param name="Conflicts">
/// The conflicts that stop the run, in ordinal order of their paths; always empty with <c>--force</c>.
/// </param>
/// <param name="Actions">The changes to skill folders, in the order in which they must be carried out.</param>
/// <param name="FinalManifest">
/// The manifest to save when only entries or agents change, or <see langword="null" /> if the manifest of the last
/// action is already the final one or nothing changes at all.
/// </param>
/// <param name="Directories">
/// The skills folders the run worked on, as they are after the run, in ordinal order of their paths.
/// </param>
internal sealed record SkillPlan(
    IReadOnlyList<SkillConflict> Conflicts,
    IReadOnlyList<SkillAction> Actions,
    SkillManifest? FinalManifest,
    IReadOnlyList<SkillDirectoryReport> Directories);

/// <summary>
/// Represents a skill folder that the run would overwrite or delete although the CLI did not leave it that way.
/// </summary>
/// <param name="Code">
/// The warning code: <see cref="ShadeKitCodes.SkillModified" /> or <see cref="ShadeKitCodes.SkillNotManaged" />.
/// </param>
/// <param name="SkillFolder">The absolute path of the skill folder.</param>
internal sealed record SkillConflict(string Code, string SkillFolder);

/// <summary>
/// Represents the change to one skill folder and the manifest to save after it.
/// </summary>
/// <param name="SkillsFolder">
/// The absolute path of the skills folder, which is the root for <see cref="SkillFiles" />.
/// </param>
/// <param name="SkillName">The name of the skill, which is the path of the skill folder below the root.</param>
/// <param name="Changes">The changes to the files of the skill folder.</param>
/// <param name="Manifest">The complete manifest to save as soon as the changes are carried out.</param>
internal sealed record SkillAction(
    string SkillsFolder,
    string SkillName,
    SkillFileChanges Changes,
    SkillManifest Manifest);

/// <summary>
/// Represents the changes to the files of one skill folder, to be carried out in the order of the properties.
/// </summary>
/// <param name="ToRemove">
/// The links and files that stand in the way and are removed themselves, for
/// <see cref="SkillFiles.RemoveLinkOrFile" />; relative to the skills folder, with <c>/</c> as separator.
/// </param>
/// <param name="ToWrite">The complete files to write; their paths are relative to the skill folder.</param>
/// <param name="ToDelete">
/// The files to delete, for <see cref="SkillFiles.DeleteFiles" />, relative to the skill folder. A file in the list may
/// be missing. When the list is empty, nothing is deleted.
/// </param>
internal sealed record SkillFileChanges(
    IReadOnlyList<string> ToRemove,
    IReadOnlyList<SkillFile> ToWrite,
    IReadOnlyList<string> ToDelete);
