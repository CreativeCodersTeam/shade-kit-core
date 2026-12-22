namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Specifies the skills folder a skill is written to.
/// </summary>
/// <remarks>
/// A target is not an agent: <see cref="Agents" /> serves two agents, which therefore always get the same files.
/// </remarks>
public enum SkillTarget
{
    /// <summary>
    /// The skills folder of Claude Code, <c>~/.claude/skills</c>.
    /// </summary>
    Claude,

    /// <summary>
    /// The skills folder that GitHub Copilot CLI and OpenAI Codex CLI share, <c>~/.agents/skills</c>.
    /// </summary>
    Agents,

    /// <summary>
    /// The skills folder of Google Antigravity, <c>~/.gemini/config/skills</c>.
    /// </summary>
    Gemini
}
