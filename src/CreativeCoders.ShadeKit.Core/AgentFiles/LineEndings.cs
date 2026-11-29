namespace CreativeCoders.ShadeKit.Core.AgentFiles;

/// <summary>
/// Provides a method to detect the line break that text added to existing content uses.
/// </summary>
public static class LineEndings
{
    /// <summary>
    /// Detects the line break that text added to the specified content uses.
    /// </summary>
    /// <param name="content">The existing content of a file.</param>
    /// <returns>
    /// <c>"\r\n"</c> if <paramref name="content" /> has at least one line break and every line break is CRLF;
    /// otherwise, <c>"\n"</c>, which covers content with only LF, with mixed LF and CRLF, and without any line break.
    /// </returns>
    /// <remarks>A carriage return that is not followed by a line feed is not a line break.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="content" /> is <see langword="null" />.</exception>
    public static string DetectLineBreak(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var hasLineBreak = false;

        for (var index = content.IndexOf('\n'); index >= 0; index = content.IndexOf('\n', index + 1))
        {
            if (index == 0 || content[index - 1] != '\r')
            {
                return "\n";
            }

            hasLineBreak = true;
        }

        return hasLineBreak ? "\r\n" : "\n";
    }
}
