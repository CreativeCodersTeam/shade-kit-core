using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Renders the envelope of <c>init</c> as human-readable text.
/// </summary>
/// <remarks>
/// The text lists the repository root, one line per entry with its entry result, and then the warnings and the error
/// through <see cref="EnvelopeTextRenderer" />. Every value taken from the envelope is escaped, so square brackets in
/// paths and messages are printed as they are.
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

        EnvelopeTextRenderer.RenderMessages(envelope.Warnings, envelope.Error, console);
    }

    private static void RenderData(InitData data, IAnsiConsole console)
    {
        console.MarkupLine($"Repository root: {Markup.Escape(data.Root)}");

        foreach (var entry in data.Entries)
        {
            var result = ShadeKitJson.ToOutputName(entry.Result);
            console.MarkupLine($"  {result,-ResultColumnWidth}  {Markup.Escape(entry.Path)}");
        }
    }
}
