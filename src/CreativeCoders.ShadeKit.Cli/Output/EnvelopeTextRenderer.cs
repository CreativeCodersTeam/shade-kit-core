using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Renders the warnings and the error of an envelope as human-readable text.
/// </summary>
/// <remarks>
/// Every command prints its warnings and its error in the same way: one yellow line per warning, then one red line
/// for the error. Codes and messages are escaped, so square brackets are printed as they are.
/// </remarks>
internal static class EnvelopeTextRenderer
{
    /// <summary>
    /// Writes the specified envelope to the specified console: first its data, if any, then its warnings and its
    /// error.
    /// </summary>
    /// <typeparam name="TData">The type of the data of the envelope.</typeparam>
    /// <param name="envelope">The envelope to write.</param>
    /// <param name="console">The console to write to.</param>
    /// <param name="renderData">
    /// Writes the data of the envelope; called only if the envelope has data.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="envelope" />, <paramref name="console" />, or <paramref name="renderData" /> is
    /// <see langword="null" />.
    /// </exception>
    public static void Render<TData>(Envelope<TData> envelope, IAnsiConsole console,
        Action<TData, IAnsiConsole> renderData)
        where TData : class
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(console);
        ArgumentNullException.ThrowIfNull(renderData);

        if (envelope.Data is not null)
        {
            renderData(envelope.Data, console);
        }

        RenderMessages(envelope.Warnings, envelope.Error, console);
    }

    /// <summary>
    /// Writes the specified warnings and the specified error to the specified console.
    /// </summary>
    /// <param name="warnings">The warnings of the envelope, written in their order.</param>
    /// <param name="error">The error of the envelope, or <see langword="null" /> if the envelope has none.</param>
    /// <param name="console">The console to write to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="warnings" /> or <paramref name="console" /> is <see langword="null" />.
    /// </exception>
    public static void RenderMessages(IReadOnlyList<ShadeKitWarning> warnings, ShadeKitError? error,
        IAnsiConsole console)
    {
        ArgumentNullException.ThrowIfNull(warnings);
        ArgumentNullException.ThrowIfNull(console);

        foreach (var warning in warnings)
        {
            console.MarkupLine($"[yellow]Warning {Markup.Escape(warning.Code)}: {Markup.Escape(warning.Message)}[/]");
        }

        if (error is not null)
        {
            console.MarkupLine($"[red]Error {Markup.Escape(error.Code)}: {Markup.Escape(error.Message)}[/]");
        }
    }
}
