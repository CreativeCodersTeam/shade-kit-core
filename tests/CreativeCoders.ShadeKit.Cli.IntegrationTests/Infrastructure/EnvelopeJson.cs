using System.Text.Json;
using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Reads parts of the JSON envelope that a <c>shade-kit</c> process wrote to standard output.
/// </summary>
internal static class EnvelopeJson
{
    private static readonly string[] EnvelopeProperties = ["ok", "data", "warnings", "error"];

    /// <summary>
    /// Parses standard output as a whole, which must be exactly one envelope that ends with a line feed.
    /// </summary>
    /// <param name="result">The result of a process that ran with <c>--json</c>.</param>
    /// <returns>The envelope; the caller disposes it.</returns>
    public static JsonDocument ParseEnvelope(this ProcessResult result)
    {
        result.StandardOutput.Should().StartWith("{").And.EndWith("}\n");
        var document = JsonDocument.Parse(result.StandardOutput);
        document.RootElement.EnumerateObject().Select(property => property.Name).Should().Equal(EnvelopeProperties);

        return document;
    }

    /// <summary>
    /// Reads the entries of <c>data.entries</c>.
    /// </summary>
    /// <param name="result">The result of a process that wrote a success envelope.</param>
    /// <returns>The entries in their order, as pairs of path and result.</returns>
    public static List<KeyValuePair<string, string>> Entries(this ProcessResult result)
    {
        using var document = JsonDocument.Parse(result.StandardOutput);

        return document.RootElement.GetProperty("data").GetProperty("entries").EnumerateArray()
            .Select(entry => KeyValuePair.Create(
                entry.GetProperty("path").GetString() ?? string.Empty,
                entry.GetProperty("result").GetString() ?? string.Empty))
            .ToList();
    }

    /// <summary>
    /// Reads the code and the message of <c>error</c>.
    /// </summary>
    /// <param name="result">The result of a process that wrote a failure envelope.</param>
    /// <returns>The code and the message of the error.</returns>
    public static (string Code, string Message) Error(this ProcessResult result)
    {
        using var document = JsonDocument.Parse(result.StandardOutput);
        var error = document.RootElement.GetProperty("error");

        return (error.GetProperty("code").GetString() ?? string.Empty,
            error.GetProperty("message").GetString() ?? string.Empty);
    }

    /// <summary>
    /// Reads the code of <c>error</c>.
    /// </summary>
    /// <param name="result">The result of a process that wrote a failure envelope.</param>
    /// <returns>The code of the error.</returns>
    public static string ErrorCode(this ProcessResult result)
    {
        return result.Error().Code;
    }
}
