using System.Text;
using CreativeCoders.ShadeKit.Core.Files;

namespace CreativeCoders.ShadeKit.Core.Features.Sources;

/// <summary>
/// Produces the content of <c>request.md</c> for a text source.
/// </summary>
internal static class RequestContent
{
    /// <summary>
    /// Returns the <c>request.md</c> bytes for the specified text source.
    /// </summary>
    /// <param name="text">The text that was given as source.</param>
    /// <returns>
    /// <paramref name="text" /> unchanged, followed by one LF if it does not end with a line break, encoded as UTF-8
    /// without BOM.
    /// </returns>
    /// <remarks>
    /// Line breaks inside the text, including CRLF, are kept. A text that ends with LF or CR already ends with a line
    /// break and gets nothing appended.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="text" /> is <see langword="null" />.</exception>
    /// <exception cref="EncoderFallbackException">
    /// <paramref name="text" /> contains an unpaired surrogate, which UTF-8 cannot represent.
    /// </exception>
    public static byte[] FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var content = EndsWithLineBreak(text) ? text : text + "\n";

        return Utf8.StrictWithoutBom.GetBytes(content);
    }

    private static bool EndsWithLineBreak(string text)
    {
        return text.EndsWith('\n') || text.EndsWith('\r');
    }
}
