using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Versions;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Renders the envelope of <c>version</c> as human-readable text.
/// </summary>
/// <remarks>
/// The text is two lines, <c>shade-kit &lt;version&gt;</c> and <c>CLI contract &lt;contract&gt;</c>, followed by the
/// warnings and the error through <see cref="EnvelopeTextRenderer" />. The version is escaped, so square brackets in
/// it are printed as they are.
/// </remarks>
internal static class VersionTextRenderer
{
    /// <summary>
    /// Writes the specified envelope to the specified console.
    /// </summary>
    /// <param name="envelope">The envelope of <c>version</c>.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void Render(Envelope<VersionData> envelope, IAnsiConsole console)
    {
        EnvelopeTextRenderer.Render(envelope, console, RenderData);
    }

    private static void RenderData(VersionData data, IAnsiConsole console)
    {
        console.MarkupLine($"shade-kit {Markup.Escape(data.Version)}");
        console.MarkupLine($"CLI contract {data.Contract}");
    }
}
