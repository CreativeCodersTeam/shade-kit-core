namespace CreativeCoders.ShadeKit.Core.AgentFiles;

/// <summary>
/// Specifies the line ending that text is written with.
/// </summary>
public enum LineEnding
{
    /// <summary>
    /// A line feed (<c>\n</c>).
    /// </summary>
    Lf,

    /// <summary>
    /// A carriage return followed by a line feed (<c>\r\n</c>).
    /// </summary>
    CrLf
}

/// <summary>
/// Provides methods to detect the line ending of existing content and to write text in a line ending.
/// </summary>
public static class LineEndings
{
    /// <summary>
    /// Detects the line ending that text added to the specified content uses.
    /// </summary>
    /// <param name="content">The existing content of a file.</param>
    /// <returns>
    /// <see cref="LineEnding.CrLf" /> if <paramref name="content" /> has at least one line break and every line break
    /// is CRLF; otherwise, <see cref="LineEnding.Lf" />, which covers content with only LF, with mixed LF and CRLF,
    /// and without any line break.
    /// </returns>
    /// <remarks>A carriage return that is not followed by a line feed is not a line break.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="content" /> is <see langword="null" />.</exception>
    public static LineEnding Detect(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var hasLineBreak = false;

        for (var index = content.IndexOf('\n'); index >= 0; index = content.IndexOf('\n', index + 1))
        {
            if (index == 0 || content[index - 1] != '\r')
            {
                return LineEnding.Lf;
            }

            hasLineBreak = true;
        }

        return hasLineBreak ? LineEnding.CrLf : LineEnding.Lf;
    }

    /// <summary>
    /// Converts text with LF line breaks to the specified line ending.
    /// </summary>
    /// <param name="lfText">A text whose line breaks are LF.</param>
    /// <param name="lineEnding">One of the enumeration values that specifies the line ending of the result.</param>
    /// <returns>
    /// The text with every LF replaced by CRLF if <paramref name="lineEnding" /> is <see cref="LineEnding.CrLf" />;
    /// otherwise, <paramref name="lfText" /> unchanged.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="lfText" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="lineEnding" /> is not a defined <see cref="LineEnding" /> value.
    /// </exception>
    public static string Convert(string lfText, LineEnding lineEnding)
    {
        ArgumentNullException.ThrowIfNull(lfText);

        return lineEnding switch
        {
            LineEnding.Lf => lfText,
            LineEnding.CrLf => lfText.Replace("\n", "\r\n", StringComparison.Ordinal),
            _ => throw new ArgumentOutOfRangeException(nameof(lineEnding), lineEnding, "Unknown line ending.")
        };
    }
}
