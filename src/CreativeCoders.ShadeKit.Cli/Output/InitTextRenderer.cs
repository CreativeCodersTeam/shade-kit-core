using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Renders the envelope of <c>init</c> as human-readable text.
/// </summary>
/// <remarks>
/// The text lists the repository root, one line per entry with its entry result, the warnings in yellow, and the
/// error in red. Every value taken from the envelope is escaped, so square brackets in paths and messages are printed
/// as they are.
/// </remarks>
internal static class InitTextRenderer
{
    private const int ResultColumnWidth = 9;

    /// <summary>
    /// Writes the specified envelope to the specified console.
    /// </summary>
    /// <param name="envelope">The envelope of <c>init</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<InitData> envelope, IAnsiConsole console)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(console);

        if (envelope.Data is not null)
        {
            RenderData(envelope.Data, console);
        }

        foreach (var warning in envelope.Warnings)
        {
            console.MarkupLine($"[yellow]Warning {Markup.Escape(warning.Code)}: {Markup.Escape(warning.Message)}[/]");
        }

        if (envelope.Error is not null)
        {
            console.MarkupLine(
                $"[red]Error {Markup.Escape(envelope.Error.Code)}: {Markup.Escape(envelope.Error.Message)}[/]");
        }
    }

    private static void RenderData(InitData data, IAnsiConsole console)
    {
        console.MarkupLine($"Repository root: {Markup.Escape(data.Root)}");

        foreach (var entry in data.Entries)
        {
            console.MarkupLine($"  {ToText(entry.Result),-ResultColumnWidth}  {Markup.Escape(entry.Path)}");
        }
    }

    private static string ToText(EntryResult result)
    {
        return result switch
        {
            EntryResult.Created => "created",
            EntryResult.Skipped => "skipped",
            EntryResult.Updated => "updated",
            EntryResult.Unchanged => "unchanged",
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Unknown entry result.")
        };
    }
}
