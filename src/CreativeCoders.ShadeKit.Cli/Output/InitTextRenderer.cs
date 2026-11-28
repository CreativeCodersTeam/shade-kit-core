using CreativeCoders.ShadeKit.Core.Init;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Renders the outcome of <c>init</c> as human-readable text.
/// </summary>
/// <remarks>
/// The text lists the repository root, one line per entry with its entry result, the warnings in yellow, and the
/// error in red. Every value taken from the outcome is escaped, so square brackets in paths and messages are printed
/// as they are.
/// </remarks>
internal static class InitTextRenderer
{
    private const int ResultColumnWidth = 9;

    /// <summary>
    /// Writes the specified outcome to the specified console.
    /// </summary>
    /// <param name="outcome">The outcome of <c>init</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="outcome" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(InitOutcome outcome, IAnsiConsole console)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        ArgumentNullException.ThrowIfNull(console);

        if (outcome.Data is not null)
        {
            RenderData(outcome.Data, console);
        }

        foreach (var warning in outcome.Warnings)
        {
            console.MarkupLine($"[yellow]Warning {Markup.Escape(warning.Code)}: {Markup.Escape(warning.Message)}[/]");
        }

        if (outcome.Error is not null)
        {
            console.MarkupLine(
                $"[red]Error {Markup.Escape(outcome.Error.Code)}: {Markup.Escape(outcome.Error.Message)}[/]");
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
