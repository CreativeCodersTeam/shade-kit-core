namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Writes JSON text to standard output.
/// </summary>
internal sealed class ConsoleJsonOutput : IJsonOutput
{
    /// <inheritdoc />
    /// <remarks>The text is written to <see cref="Console.Out" />, which is flushed afterwards.</remarks>
    public void Write(string json)
    {
        Console.Out.Write(json);
        Console.Out.Flush();
    }
}
