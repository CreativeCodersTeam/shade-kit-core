namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Specifies what a run did with one skill in one skills folder.
/// </summary>
public enum SkillResult
{
    /// <summary>
    /// The skill was not in the folder and was written.
    /// </summary>
    Created,

    /// <summary>
    /// The files of the skill were replaced.
    /// </summary>
    Updated,

    /// <summary>
    /// The files of the skill were left as they are, also when they stay only for another agent.
    /// </summary>
    Unchanged,

    /// <summary>
    /// The skill is now in this folder, and its old copy in another folder was deleted.
    /// </summary>
    Moved,

    /// <summary>
    /// The skill is no longer installed in the folder.
    /// </summary>
    Removed
}

/// <summary>
/// Represents one skill a run worked on in a <see cref="SkillDirectoryReport" />.
/// </summary>
/// <param name="Name">The name of the skill, for example <c>shade-kit-new</c>.</param>
/// <param name="Result">One of the enumeration values that specifies what the run did with the skill.</param>
public sealed record SkillReport(string Name, SkillResult Result);

/// <summary>
/// Represents one skills folder a run worked on, as it is after the run.
/// </summary>
/// <param name="Directory">
/// The absolute path of the skills folder in the form of the operating system, with links resolved.
/// </param>
/// <param name="Agents">
/// The agents that still use the folder, in ordinal order; empty when none is left.
/// </param>
/// <param name="Skills">The skills the run worked on, in ordinal order of their names.</param>
public sealed record SkillDirectoryReport(
    string Directory,
    IReadOnlyList<string> Agents,
    IReadOnlyList<SkillReport> Skills);
