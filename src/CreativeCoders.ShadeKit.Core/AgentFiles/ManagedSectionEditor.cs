namespace CreativeCoders.ShadeKit.Core.AgentFiles;

/// <summary>
/// Specifies how the managed section of a file's content changes.
/// </summary>
public enum ManagedSectionChange
{
    /// <summary>
    /// The content has one well-formed marker pair with a different section; the marker span is replaced.
    /// </summary>
    Replaced,

    /// <summary>
    /// The content has no markers; the managed section is appended at the end.
    /// </summary>
    Appended,

    /// <summary>
    /// The content has one well-formed marker pair whose span already equals the managed section.
    /// </summary>
    Unchanged,

    /// <summary>
    /// The markers in the content are malformed; the content must stay untouched.
    /// </summary>
    Malformed
}

/// <summary>
/// Represents the result of applying the managed section to a file's content.
/// </summary>
/// <param name="Change">One of the enumeration values that specifies how the managed section changes.</param>
/// <param name="NewContent">
/// The complete new content to write if <paramref name="Change" /> is <see cref="ManagedSectionChange.Replaced" /> or
/// <see cref="ManagedSectionChange.Appended" />; otherwise, <see langword="null" />.
/// </param>
public sealed record ManagedSectionEdit(ManagedSectionChange Change, string? NewContent);

/// <summary>
/// Provides the text logic that writes the managed section into a file's existing content.
/// </summary>
public static class ManagedSectionEditor
{
    /// <summary>
    /// Determines how the managed section is written into the specified content and builds the new content.
    /// </summary>
    /// <param name="existingContent">The existing content of the file.</param>
    /// <returns>
    /// An edit that describes the change and, for <see cref="ManagedSectionChange.Replaced" /> and
    /// <see cref="ManagedSectionChange.Appended" />, carries the new content.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The markers are found as ordinal substrings. Content with exactly one <see cref="ManagedSection.BeginMarker" />
    /// and exactly one <see cref="ManagedSection.EndMarker" /> after it is well-formed: the span from the start of
    /// the begin marker through the end of the end marker is replaced by <see cref="ManagedSection.Text" />, and the
    /// result is <see cref="ManagedSectionChange.Unchanged" /> when that span already equals it. Content without any
    /// marker gets a final line break if its last line has none, one empty line, the section, and a final line break.
    /// Empty content gets the section and a final line break only. Any other combination of markers is
    /// <see cref="ManagedSectionChange.Malformed" />.
    /// </para>
    /// <para>
    /// Text outside the markers stays byte for byte identical. Every line break that is written uses the line ending
    /// that <see cref="LineEndings.Detect" /> returns for <paramref name="existingContent" />.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="existingContent" /> is <see langword="null" />.
    /// </exception>
    public static ManagedSectionEdit Apply(string existingContent)
    {
        ArgumentNullException.ThrowIfNull(existingContent);

        var lineEnding = LineEndings.Detect(existingContent);
        var section = LineEndings.Convert(ManagedSection.Text, lineEnding);

        var beginCount = CountOccurrences(existingContent, ManagedSection.BeginMarker);
        var endCount = CountOccurrences(existingContent, ManagedSection.EndMarker);

        if (beginCount == 0 && endCount == 0)
        {
            return Append(existingContent, section, lineEnding);
        }

        if (beginCount != 1 || endCount != 1)
        {
            return new ManagedSectionEdit(ManagedSectionChange.Malformed, null);
        }

        var beginIndex = existingContent.IndexOf(ManagedSection.BeginMarker, StringComparison.Ordinal);
        var endIndex = existingContent.IndexOf(ManagedSection.EndMarker, StringComparison.Ordinal);

        return endIndex < beginIndex
            ? new ManagedSectionEdit(ManagedSectionChange.Malformed, null)
            : Replace(existingContent, section, beginIndex, endIndex + ManagedSection.EndMarker.Length);
    }

    private static ManagedSectionEdit Replace(string existingContent, string section, int spanStart, int spanEnd)
    {
        var currentSection = existingContent[spanStart..spanEnd];

        if (string.Equals(currentSection, section, StringComparison.Ordinal))
        {
            return new ManagedSectionEdit(ManagedSectionChange.Unchanged, null);
        }

        var newContent = string.Concat(existingContent.AsSpan(0, spanStart), section, existingContent.AsSpan(spanEnd));

        return new ManagedSectionEdit(ManagedSectionChange.Replaced, newContent);
    }

    private static ManagedSectionEdit Append(string existingContent, string section, LineEnding lineEnding)
    {
        var lineBreak = LineEndings.Convert("\n", lineEnding);

        if (existingContent.Length == 0)
        {
            return new ManagedSectionEdit(ManagedSectionChange.Appended, section + lineBreak);
        }

        var finalLineBreak = existingContent.EndsWith('\n') ? string.Empty : lineBreak;
        var newContent = existingContent + finalLineBreak + lineBreak + section + lineBreak;

        return new ManagedSectionEdit(ManagedSectionChange.Appended, newContent);
    }

    private static int CountOccurrences(string content, string marker)
    {
        var count = 0;

        for (var index = content.IndexOf(marker, StringComparison.Ordinal);
             index >= 0;
             index = content.IndexOf(marker, index + marker.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
