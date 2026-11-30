using System.Globalization;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Derives feature titles from text and file sources and limits their length.
/// </summary>
internal static class FeatureTitles
{
    /// <summary>
    /// The maximum number of text elements in a title.
    /// </summary>
    public const int MaxLength = 100;

    private const string LevelOneHeadingStart = "# ";

    private const char ByteOrderMark = '﻿';

    private static readonly string[] LineBreaks = ["\r\n", "\n", "\r"];

    /// <summary>
    /// Derives a title from a text source.
    /// </summary>
    /// <param name="text">The text that was given as source.</param>
    /// <returns>
    /// The first non-empty line of <paramref name="text" /> without leading <c>#</c> characters and surrounding white
    /// space, limited with <see cref="Limit" />; or <see cref="string.Empty" /> if <paramref name="text" /> has no
    /// non-empty line.
    /// </returns>
    /// <remarks>A line that contains only white space counts as empty.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="text" /> is <see langword="null" />.</exception>
    public static string FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var line = FirstNonEmptyLine(SplitLines(text));

        return line is null ? string.Empty : Clean(line);
    }

    /// <summary>
    /// Derives a title from a file source.
    /// </summary>
    /// <param name="content">The decoded content of the file. A leading byte order mark is ignored.</param>
    /// <param name="fileName">The file name or path of the file.</param>
    /// <returns>
    /// The first line that starts with <c># </c>; else the first non-empty line; else the file name without extension.
    /// A line is returned without leading <c>#</c> characters and surrounding white space. The result is limited with
    /// <see cref="Limit" />.
    /// </returns>
    /// <remarks>A line that contains only white space counts as empty.</remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="content" /> or <paramref name="fileName" /> is <see langword="null" />.
    /// </exception>
    public static string FromFile(string content, string fileName)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(fileName);

        var lines = SplitLines(content.TrimStart(ByteOrderMark));
        var line = Array.Find(lines, IsLevelOneHeading) ?? FirstNonEmptyLine(lines);

        return line is null ? Limit(Path.GetFileNameWithoutExtension(fileName)) : Clean(line);
    }

    /// <summary>
    /// Cuts the specified title to at most <see cref="MaxLength" /> text elements.
    /// </summary>
    /// <param name="title">The title to limit.</param>
    /// <returns>
    /// <paramref name="title" /> if it has at most <see cref="MaxLength" /> text elements; otherwise, its first
    /// <see cref="MaxLength" /> text elements.
    /// </returns>
    /// <remarks>
    /// Text elements are counted with <see cref="StringInfo" />, so a surrogate pair or a character with combining
    /// marks is never split.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="title" /> is <see langword="null" />.</exception>
    public static string Limit(string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        var info = new StringInfo(title);

        return info.LengthInTextElements <= MaxLength ? title : info.SubstringByTextElements(0, MaxLength);
    }

    private static string[] SplitLines(string value)
    {
        return value.Split(LineBreaks, StringSplitOptions.None);
    }

    private static string? FirstNonEmptyLine(string[] lines)
    {
        return Array.Find(lines, line => !string.IsNullOrWhiteSpace(line));
    }

    private static bool IsLevelOneHeading(string line)
    {
        return line.StartsWith(LevelOneHeadingStart, StringComparison.Ordinal);
    }

    private static string Clean(string line)
    {
        return Limit(line.Trim().TrimStart('#').Trim());
    }
}
