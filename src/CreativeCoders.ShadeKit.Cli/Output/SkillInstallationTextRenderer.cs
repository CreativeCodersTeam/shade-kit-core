using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Renders the envelope of <c>install</c>, <c>update</c>, and <c>uninstall</c> as human-readable text.
/// </summary>
/// <remarks>
/// The text has one heading per skills folder with the agents that use it after the run, one line per skill with its
/// result, and then the warnings and the error through <see cref="EnvelopeTextRenderer" />. Without a skills folder,
/// only the warnings and the error are printed. Every value taken from the envelope is escaped, so square brackets in
/// paths and messages are printed as they are.
/// </remarks>
internal static class SkillInstallationTextRenderer
{
    private const int ResultColumnWidth = 9;

    private const string NoAgentLeft = "no agent left";

    /// <summary>
    /// Writes the specified envelope to the specified console.
    /// </summary>
    /// <param name="envelope">The envelope of <c>install</c>, <c>update</c>, or <c>uninstall</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<SkillInstallationData> envelope, IAnsiConsole console)
    {
        EnvelopeTextRenderer.Render(envelope, console, RenderData);
    }

    private static void RenderData(SkillInstallationData data, IAnsiConsole console)
    {
        foreach (var directory in data.Directories)
        {
            RenderDirectory(directory, console);
        }
    }

    private static void RenderDirectory(SkillDirectoryReport directory, IAnsiConsole console)
    {
        var agents = directory.Agents.Count > 0 ? string.Join(", ", directory.Agents) : NoAgentLeft;
        console.MarkupLine($"Skills folder: {Markup.Escape(directory.Directory)} ({Markup.Escape(agents)})");

        foreach (var skill in directory.Skills)
        {
            var result = ShadeKitJson.ToOutputName(skill.Result);
            console.MarkupLine($"  {result,-ResultColumnWidth}  {Markup.Escape(skill.Name)}");
        }
    }
}
