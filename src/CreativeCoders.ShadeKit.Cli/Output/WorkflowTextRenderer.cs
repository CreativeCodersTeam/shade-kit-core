using System.Text.Json.Nodes;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Renders the envelopes of the workflow commands <c>step done</c>, <c>plan approve</c>, <c>phase enter</c>, and
/// <c>status</c> as human-readable text.
/// </summary>
/// <remarks>
/// <para>
/// The writing commands share one overload because they return the same data; <c>status</c> has its own. Like
/// <see cref="FeatureTextRenderer" />, an overload prints the data of a successful envelope first and then the warnings
/// and the error through <see cref="EnvelopeTextRenderer" />; a failed envelope has no data, so only its messages are
/// printed.
/// </para>
/// <para>
/// Every value taken from the envelope is escaped, so square brackets in titles, IDs, paths, and messages are printed
/// as they are.
/// </para>
/// </remarks>
internal static class WorkflowTextRenderer
{
    // The values of "action" in a history entry (spec §6.6); Core keeps its constants internal.
    private const string ActionEnter = "enter";

    private const string ActionApprove = "approve";

    private const string ActionStep = "step";

    private const string ActionApprovePlan = "approve-plan";

    /// <summary>
    /// Writes the envelope of <c>step done</c>, <c>plan approve</c>, or <c>phase enter</c> to the specified console.
    /// </summary>
    /// <remarks>
    /// The data line names what the call recorded, taken from the first entry of
    /// <see cref="WorkflowStateData.History" />: <c>Step &lt;step&gt; recorded for &lt;id&gt;.</c>,
    /// <c>Plan approved for &lt;id&gt;.</c>, or <c>Phase &lt;phase&gt; entered for &lt;id&gt;.</c> Without a known
    /// first entry, no data line is printed.
    /// </remarks>
    /// <param name="envelope">The envelope of the writing command.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<WorkflowStateData> envelope, IAnsiConsole console)
    {
        Render(envelope, console, RenderWorkflowState);
    }

    /// <summary>
    /// Writes the envelope of <c>status</c> to the specified console.
    /// </summary>
    /// <remarks>
    /// The data lines are the ID, the title, the profile, and the phase of the feature, the way it was resolved, and
    /// the plan approval; then a table of the steps with the columns phase, step, and done; then the skills to call
    /// next as <c>/&lt;skill&gt;</c>, the recommended one marked with <c>(recommended)</c>, or <c>none</c>; and last
    /// the files of the feature folder.
    /// </remarks>
    /// <param name="envelope">The envelope of <c>status</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<StatusData> envelope, IAnsiConsole console)
    {
        Render(envelope, console, RenderStatus);
    }

    private static void Render<TData>(Envelope<TData> envelope, IAnsiConsole console,
        Action<TData, IAnsiConsole> renderData)
        where TData : class
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(console);

        if (envelope.Data is not null)
        {
            renderData(envelope.Data, console);
        }

        EnvelopeTextRenderer.RenderMessages(envelope.Warnings, envelope.Error, console);
    }

    private static void RenderWorkflowState(WorkflowStateData data, IAnsiConsole console)
    {
        if (DescribeRecorded(data) is { } line)
        {
            console.MarkupLine(Markup.Escape(line));
        }
    }

    // The line of FR-61 for the first history entry of this call; null if there is none or its action is unknown.
    private static string? DescribeRecorded(WorkflowStateData data)
    {
        if (data.History.Count == 0)
        {
            return null;
        }

        var entry = data.History[0];

        return StringOf(entry["action"]) switch
        {
            ActionStep => $"Step {StringOf(entry["step"])} recorded for {data.Id}.",
            ActionApprovePlan => $"Plan approved for {data.Id}.",
            ActionEnter or ActionApprove => $"Phase {StringOf(entry["to"])} entered for {data.Id}.",
            _ => null
        };
    }

    private static void RenderStatus(StatusData data, IAnsiConsole console)
    {
        WriteField(console, "ID", data.Feature.Id);
        WriteField(console, "Title", data.Feature.Title);
        WriteField(console, "Profile", data.Feature.Profile);
        WriteField(console, "Phase", data.Feature.Phase);
        WriteField(console, "Resolved by", ShadeKitJson.ToOutputName(data.ResolvedBy));
        WriteField(console, "Plan approved", YesNo(data.PlanApproved));

        RenderSteps(data.Steps, console);
        RenderNextSkills(data.Next, console);
        RenderFiles(data.Files, console);
    }

    private static void RenderSteps(IReadOnlyList<StatusStep> steps, IAnsiConsole console)
    {
        var table = new Table()
            .AddColumn("Phase")
            .AddColumn("Step")
            .AddColumn("Done");

        foreach (var step in steps)
        {
            table.AddRow(Markup.Escape(step.Phase), Markup.Escape(step.Step), YesNo(step.Done));
        }

        console.Write(table);
    }

    private static void RenderNextSkills(IReadOnlyList<NextSkill> next, IAnsiConsole console)
    {
        if (next.Count == 0)
        {
            console.MarkupLine("Next skills: none");

            return;
        }

        console.MarkupLine("Next skills:");

        foreach (var skill in next)
        {
            var marker = skill.Recommended ? " (recommended)" : string.Empty;
            console.MarkupLine($"  /{Markup.Escape(skill.Skill)}{marker}");
        }
    }

    private static void RenderFiles(IReadOnlyList<string> files, IAnsiConsole console)
    {
        console.MarkupLine("Files:");

        foreach (var file in files)
        {
            console.MarkupLine($"  {Markup.Escape(file)}");
        }
    }

    private static void WriteField(IAnsiConsole console, string label, string value)
    {
        console.MarkupLine($"{label}: {Markup.Escape(value)}");
    }

    private static string YesNo(bool value)
    {
        return value ? "yes" : "no";
    }

    private static string? StringOf(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }
}
