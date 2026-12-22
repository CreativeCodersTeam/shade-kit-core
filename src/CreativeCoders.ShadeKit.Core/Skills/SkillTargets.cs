namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Represents one row of the target table: a target, its skills folder, and the agents that read it.
/// </summary>
/// <param name="Target">One of the enumeration values that specifies the target.</param>
/// <param name="RelativeFolder">
/// The skills folder relative to the user folder, with <c>/</c> as separator, for example <c>.claude/skills</c>.
/// </param>
/// <param name="Agents">The agents that read the skills folder.</param>
internal sealed record SkillTargetRow(SkillTarget Target, string RelativeFolder, IReadOnlyList<string> Agents)
{
    /// <summary>
    /// Gets the full path of the skills folder below the specified user folder.
    /// </summary>
    /// <remarks>
    /// Symbolic links in the path are not resolved.
    /// </remarks>
    /// <param name="userFolder">The absolute path of the user folder.</param>
    /// <returns>The absolute path of the skills folder in the form of the operating system.</returns>
    public string GetSkillsFolder(string userFolder)
    {
        return Path.GetFullPath(Path.Combine(userFolder, RelativeFolder));
    }
}

/// <summary>
/// Represents the target table: which skills folder each agent reads.
/// </summary>
/// <remarks>
/// The table is a value, because it can change between CLI versions: a skills folder that an earlier version used is
/// not in <see cref="Shipped" />, so where a skill lies today is read from the manifest and never derived from the
/// table.
/// </remarks>
/// <param name="rows">The rows of the table; an agent is in at most one row.</param>
internal sealed class SkillTargets(IReadOnlyList<SkillTargetRow> rows)
{
    /// <summary>
    /// Gets the target table of the running CLI.
    /// </summary>
    /// <value>A table with one row per target, in which every known agent has a row.</value>
    public static SkillTargets Shipped { get; } = new SkillTargets(
    [
        new SkillTargetRow(SkillTarget.Claude, ".claude/skills", [SkillAgents.Claude]),
        new SkillTargetRow(SkillTarget.Agents, ".agents/skills", [SkillAgents.Codex, SkillAgents.Copilot]),
        new SkillTargetRow(SkillTarget.Gemini, ".gemini/config/skills", [SkillAgents.Antigravity])
    ]);

    /// <summary>
    /// Gets the rows of the table.
    /// </summary>
    /// <value>The rows in the order in which they were given.</value>
    public IReadOnlyList<SkillTargetRow> Rows { get; } = rows;

    /// <summary>
    /// Gets the row of the specified agent.
    /// </summary>
    /// <param name="agent">The name of the agent, for example <c>claude</c>.</param>
    /// <returns>The row that serves <paramref name="agent" />.</returns>
    /// <exception cref="ArgumentException">No row serves <paramref name="agent" />.</exception>
    public SkillTargetRow ForAgent(string agent)
    {
        return Rows.FirstOrDefault(row => row.Agents.Contains(agent, StringComparer.Ordinal))
               ?? throw new ArgumentException($"The target table has no row for the agent '{agent}'.", nameof(agent));
    }
}
