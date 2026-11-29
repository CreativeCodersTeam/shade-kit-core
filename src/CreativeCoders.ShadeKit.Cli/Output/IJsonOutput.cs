namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Defines the channel through which a command writes its JSON envelope.
/// </summary>
public interface IJsonOutput
{
    /// <summary>
    /// Writes the specified JSON text as it is.
    /// </summary>
    /// <param name="json">The complete JSON text, including its trailing line feed.</param>
    void Write(string json);
}
