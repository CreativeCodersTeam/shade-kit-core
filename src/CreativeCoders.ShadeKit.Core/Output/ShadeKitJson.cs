using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CreativeCoders.ShadeKit.Core.Output;

/// <summary>
/// Serializes values to the JSON format that SHADE Kit writes to files and to standard output.
/// </summary>
/// <remarks>
/// The format uses camelCase property names, keeps dictionary keys unchanged, writes <see langword="null" /> values,
/// writes enumeration values as camelCase strings, and indents with two spaces and LF line endings.
/// <para>
/// Strings are escaped with <see cref="JavaScriptEncoder.UnsafeRelaxedJsonEscaping" />: non-ASCII letters such as
/// <c>ä</c> and HTML-sensitive characters such as <c>&lt;</c>, <c>&gt;</c>, <c>&amp;</c>, <c>+</c> and <c>'</c> are
/// written as they are. Quotation marks, backslashes, control characters, U+007F, U+2028, U+2029 and characters
/// outside the Basic Multilingual Plane (for example emoji) are written as <c>\uXXXX</c> escapes; an unpaired
/// surrogate is replaced with U+FFFD. The output is meant for files, terminals, and agents, never for embedding in
/// HTML.
/// </para>
/// </remarks>
public static class ShadeKitJson
{
    private const string LineFeed = "\n";

    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    /// <summary>
    /// Serializes the specified value to indented JSON that ends with a line feed.
    /// </summary>
    /// <typeparam name="T">The type of the value to serialize.</typeparam>
    /// <param name="value">The value to serialize.</param>
    /// <returns>The JSON text of <paramref name="value" />, followed by a single line feed.</returns>
    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, SerializerOptions) + LineFeed;

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DictionaryKeyPolicy = null,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            WriteIndented = true,
            IndentCharacter = ' ',
            IndentSize = 2,
            // The default follows Environment.NewLine, which is CRLF on Windows.
            NewLine = LineFeed,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
        };

        options.MakeReadOnly(populateMissingResolver: true);

        return options;
    }
}
