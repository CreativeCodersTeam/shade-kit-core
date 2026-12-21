using System.Text.Json;
using System.Text.Json.Nodes;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Renders the envelopes of the <c>feature</c> commands as human-readable text.
/// </summary>
/// <remarks>
/// <para>
/// Each command has its own overload, so the text of one command can change without touching the others. Like
/// <see cref="InitTextRenderer" />, an overload prints the data of a successful envelope first and then the warnings
/// and the error through <see cref="EnvelopeTextRenderer" />; a failed envelope has no data, so only its messages are
/// printed.
/// </para>
/// <para>
/// <c>feature list</c> prints a table and marks the current feature with <c>*</c>; the other commands print
/// <c>Label: value</c> lines. Every value taken from the envelope is escaped, so square brackets in titles, IDs,
/// paths, and messages are printed as they are.
/// </para>
/// </remarks>
internal static class FeatureTextRenderer
{
    private const string CurrentMarker = "*";

    /// <summary>
    /// Writes the envelope of <c>feature new</c> to the specified console.
    /// </summary>
    /// <remarks>
    /// The data lines are the ID, the title, the profile, the folder, and the suggested branch of the new feature.
    /// </remarks>
    /// <param name="envelope">The envelope of <c>feature new</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<FeatureNewData> envelope, IAnsiConsole console)
    {
        EnvelopeTextRenderer.Render(envelope, console, RenderNew);
    }

    /// <summary>
    /// Writes the envelope of <c>feature current</c> to the specified console.
    /// </summary>
    /// <remarks>
    /// The data lines are the ID, the title, the profile, and the phase of the current feature, or a line that says
    /// there is no current feature, followed by the way the current feature was resolved.
    /// </remarks>
    /// <param name="envelope">The envelope of <c>feature current</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<FeatureCurrentData> envelope, IAnsiConsole console)
    {
        EnvelopeTextRenderer.Render(envelope, console, RenderCurrent);
    }

    /// <summary>
    /// Writes the envelope of <c>feature set</c> to the specified console.
    /// </summary>
    /// <remarks>
    /// The data lines are the ID of the new current feature and the path of the pointer file.
    /// </remarks>
    /// <param name="envelope">The envelope of <c>feature set</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<FeatureSetData> envelope, IAnsiConsole console)
    {
        EnvelopeTextRenderer.Render(envelope, console, RenderSet);
    }

    /// <summary>
    /// Writes the envelope of <c>feature list</c> to the specified console.
    /// </summary>
    /// <remarks>
    /// The features are printed as a table with the columns ID, title, profile, phase, and creation time, in the order
    /// of the envelope; the first column marks the current feature with <c>*</c>. An empty list prints a single line
    /// instead of an empty table.
    /// </remarks>
    /// <param name="envelope">The envelope of <c>feature list</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<FeatureListData> envelope, IAnsiConsole console)
    {
        EnvelopeTextRenderer.Render(envelope, console, RenderList);
    }

    /// <summary>
    /// Writes the envelope of <c>feature show</c> to the specified console.
    /// </summary>
    /// <remarks>
    /// The data lines are the main fields of <c>feature.json</c> — ID, title, profile, phase, source, creation time,
    /// creator, completed steps, and plan approval — followed by the files of the feature folder. An optional field
    /// that is missing or has an unexpected shape is left out.
    /// </remarks>
    /// <param name="envelope">The envelope of <c>feature show</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<FeatureShowData> envelope, IAnsiConsole console)
    {
        EnvelopeTextRenderer.Render(envelope, console, RenderShow);
    }

    /// <summary>
    /// Writes the envelope of <c>feature drop</c> to the specified console.
    /// </summary>
    /// <remarks>
    /// The data lines are the ID, the title, and the phase of the dropped feature, whether the pointer file was
    /// deleted, and the deleted files. The title and the phase are left out if the folder held no valid feature.
    /// </remarks>
    /// <param name="envelope">The envelope of <c>feature drop</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<FeatureDropData> envelope, IAnsiConsole console)
    {
        EnvelopeTextRenderer.Render(envelope, console, RenderDrop);
    }

    private static void RenderNew(FeatureNewData data, IAnsiConsole console)
    {
        WriteField(console, "ID", data.Id);
        WriteField(console, "Title", data.Title);
        WriteField(console, "Profile", data.Profile);
        WriteField(console, "Folder", data.Path);
        WriteField(console, "Suggested branch", data.SuggestedBranch);
    }

    private static void RenderCurrent(FeatureCurrentData data, IAnsiConsole console)
    {
        if (data.Feature is null)
        {
            console.MarkupLine("No current feature.");
        }
        else
        {
            WriteField(console, "ID", data.Feature.Id);
            WriteField(console, "Title", data.Feature.Title);
            WriteField(console, "Profile", data.Feature.Profile);
            WriteField(console, "Phase", data.Feature.Phase);
        }

        WriteField(console, "Resolved by", ShadeKitJson.ToOutputName(data.ResolvedBy));
    }

    private static void RenderSet(FeatureSetData data, IAnsiConsole console)
    {
        WriteField(console, "Current feature", data.Id);
        WriteField(console, "Pointer", data.Pointer);
    }

    private static void RenderList(FeatureListData data, IAnsiConsole console)
    {
        if (data.Features.Count == 0)
        {
            console.MarkupLine("No features.");

            return;
        }

        var table = new Table()
            .AddColumn(string.Empty)
            .AddColumn("ID")
            .AddColumn("Title")
            .AddColumn("Profile")
            .AddColumn("Phase")
            .AddColumn("Created");

        foreach (var feature in data.Features)
        {
            table.AddRow(
                feature.IsCurrent ? CurrentMarker : string.Empty,
                Markup.Escape(feature.Id),
                Markup.Escape(feature.Title),
                Markup.Escape(feature.Profile),
                Markup.Escape(feature.Phase),
                Markup.Escape(feature.CreatedAt));
        }

        console.Write(table);
    }

    private static void RenderShow(FeatureShowData data, IAnsiConsole console)
    {
        var feature = data.Feature;

        WriteOptionalField(console, "ID", StringOf(feature["id"]));
        WriteOptionalField(console, "Title", StringOf(feature["title"]));
        WriteOptionalField(console, "Profile", StringOf(feature["profile"]));
        WriteOptionalField(console, "Phase", StringOf(feature["phase"]));
        WriteOptionalField(console, "Source", DescribeSource(feature["source"]));
        WriteOptionalField(console, "Created", StringOf(feature["createdAt"]));
        WriteOptionalField(console, "Created by", DescribeActor(feature["createdBy"]));
        WriteOptionalField(console, "Completed steps", DescribeSteps(feature["completedSteps"]));
        WriteOptionalField(console, "Plan approved", DescribeFlag(feature["planApproved"]));

        WriteFiles(console, "Files", data.Files);
    }

    private static void RenderDrop(FeatureDropData data, IAnsiConsole console)
    {
        WriteField(console, "Dropped feature", data.Id);
        WriteOptionalField(console, "Title", data.Title);
        WriteOptionalField(console, "Phase", data.Phase);
        WriteField(console, "Pointer removed", data.PointerRemoved ? "yes" : "no");

        if (data.Files.Count == 0)
        {
            WriteField(console, "Deleted files", "none");

            return;
        }

        WriteFiles(console, "Deleted files", data.Files);
    }

    private static void WriteFiles(IAnsiConsole console, string label, IReadOnlyList<string> files)
    {
        console.MarkupLine($"{label}:");

        foreach (var file in files)
        {
            console.MarkupLine($"  {Markup.Escape(file)}");
        }
    }

    private static void WriteField(IAnsiConsole console, string label, string value)
    {
        console.MarkupLine($"{label}: {Markup.Escape(value)}");
    }

    private static void WriteOptionalField(IAnsiConsole console, string label, string? value)
    {
        if (value is not null)
        {
            WriteField(console, label, value);
        }
    }

    // "issue (https://…)", "file (docs/x.md)", or "text" when the source has no value.
    private static string? DescribeSource(JsonNode? node)
    {
        if (node is not JsonObject source || StringOf(source["kind"]) is not { } kind)
        {
            return null;
        }

        return StringOf(source["value"]) is { } value ? $"{kind} ({value})" : kind;
    }

    // "Jane Doe <jane@example.com>".
    private static string? DescribeActor(JsonNode? node)
    {
        if (node is not JsonObject actor
            || StringOf(actor["name"]) is not { } name
            || StringOf(actor["email"]) is not { } email)
        {
            return null;
        }

        return $"{name} <{email}>";
    }

    // "research, refine", or "none" for an empty list; null when an entry is not a string.
    private static string? DescribeSteps(JsonNode? node)
    {
        if (node is not JsonArray steps)
        {
            return null;
        }

        var names = steps.Select(StringOf).ToList();

        if (names.Exists(name => name is null))
        {
            return null;
        }

        return names.Count == 0 ? "none" : string.Join(", ", names);
    }

    private static string? DescribeFlag(JsonNode? node)
    {
        return node?.GetValueKind() switch
        {
            JsonValueKind.True => "yes",
            JsonValueKind.False => "no",
            _ => null
        };
    }

    private static string? StringOf(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }
}
