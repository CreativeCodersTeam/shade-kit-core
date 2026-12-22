using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Represents the result of parsing the value of <c>--agent</c>.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Agents" /> and <see cref="Error" /> is set.
/// </remarks>
/// <param name="Agents">
/// The named agents in ordinal order, each once, or <see langword="null" /> if the value is not valid.
/// </param>
/// <param name="Error">
/// The <see cref="ShadeKitCodes.UsageError" /> error, or <see langword="null" /> if the value is valid.
/// </param>
internal sealed record SkillAgentsParse(IReadOnlyList<string>? Agents, ShadeKitError? Error);

/// <summary>
/// Provides the agents that SHADE Kit installs skills for.
/// </summary>
/// <remarks>
/// Agents are compared ordinally, so the comparison is case-sensitive.
/// </remarks>
internal static class SkillAgents
{
    /// <summary>
    /// The name of Google Antigravity.
    /// </summary>
    public const string Antigravity = "antigravity";

    /// <summary>
    /// The name of Claude Code.
    /// </summary>
    public const string Claude = "claude";

    /// <summary>
    /// The name of OpenAI Codex CLI.
    /// </summary>
    public const string Codex = "codex";

    /// <summary>
    /// The name of GitHub Copilot CLI.
    /// </summary>
    public const string Copilot = "copilot";

    private const string KnownText = $"{Antigravity}, {Claude}, {Codex}, or {Copilot}";

    /// <summary>
    /// Gets the names of all known agents.
    /// </summary>
    /// <value>The names in ordinal order.</value>
    public static IReadOnlyList<string> Known { get; } = [Antigravity, Claude, Codex, Copilot];

    /// <summary>
    /// Determines whether the specified name is the name of a known agent.
    /// </summary>
    /// <param name="name">The name to check.</param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="name" /> is a known agent; otherwise, <see langword="false" />.
    /// </returns>
    public static bool IsKnown(string? name)
    {
        return name is not null && Known.Contains(name, StringComparer.Ordinal);
    }

    /// <summary>
    /// Parses the value of <c>--agent</c>.
    /// </summary>
    /// <remarks>
    /// <paramref name="agents" /> is split at every comma, and each entry is taken as it is: entries are not trimmed,
    /// and an empty entry, such as the one after the comma in <c>claude,</c>, is not an agent. An agent named more than
    /// once counts once.
    /// </remarks>
    /// <param name="agents">
    /// The value of <c>--agent</c> exactly as given, or <see langword="null" /> if the option is not given.
    /// </param>
    /// <returns>
    /// The agents; or a <see cref="ShadeKitCodes.UsageError" /> error if the option is not given or an entry of
    /// <paramref name="agents" /> is not a known agent.
    /// </returns>
    public static SkillAgentsParse Parse(string? agents)
    {
        if (agents is null)
        {
            return UsageError($"--agent is required; use {KnownText}.");
        }

        var entries = agents.Split(',');

        if (Array.Find(entries, entry => !IsKnown(entry)) is { } unknown)
        {
            return UsageError($"--agent '{agents}' names the unknown agent '{unknown}'; use {KnownText}.");
        }

        return new SkillAgentsParse(
            entries.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(), Error: null);
    }

    private static SkillAgentsParse UsageError(string message)
    {
        return new SkillAgentsParse(Agents: null, new ShadeKitError(ShadeKitCodes.UsageError, message));
    }
}
