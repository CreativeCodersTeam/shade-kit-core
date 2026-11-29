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
/// <remarks>
/// <see cref="NewContent" /> is set exactly for <see cref="ManagedSectionChange.Replaced" /> and
/// <see cref="ManagedSectionChange.Appended" />. Instances are created only through the factory members, which keep
/// this rule.
/// </remarks>
public sealed record ManagedSectionEdit
{
    private ManagedSectionEdit(ManagedSectionChange change, string? newContent)
    {
        Change = change;
        NewContent = newContent;
    }

    /// <summary>
    /// Gets the edit for content whose managed section is already current.
    /// </summary>
    /// <value>An edit with <see cref="ManagedSectionChange.Unchanged" /> and no new content.</value>
    public static ManagedSectionEdit Unchanged { get; } = new ManagedSectionEdit(ManagedSectionChange.Unchanged, null);

    /// <summary>
    /// Gets the edit for content with malformed markers.
    /// </summary>
    /// <value>An edit with <see cref="ManagedSectionChange.Malformed" /> and no new content.</value>
    public static ManagedSectionEdit Malformed { get; } = new ManagedSectionEdit(ManagedSectionChange.Malformed, null);

    /// <summary>
    /// Gets how the managed section changes.
    /// </summary>
    /// <value>One of the enumeration values that specifies how the managed section changes.</value>
    public ManagedSectionChange Change { get; }

    /// <summary>
    /// Gets the complete new content to write.
    /// </summary>
    /// <value>
    /// The new content if <see cref="Change" /> is <see cref="ManagedSectionChange.Replaced" /> or
    /// <see cref="ManagedSectionChange.Appended" />; otherwise, <see langword="null" />.
    /// </value>
    public string? NewContent { get; }

    /// <summary>
    /// Creates the edit for content whose marker span is replaced by the managed section.
    /// </summary>
    /// <param name="newContent">The complete new content.</param>
    /// <returns>An edit with <see cref="ManagedSectionChange.Replaced" /> and <paramref name="newContent" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="newContent" /> is <see langword="null" />.</exception>
    public static ManagedSectionEdit Replaced(string newContent)
    {
        ArgumentNullException.ThrowIfNull(newContent);

        return new ManagedSectionEdit(ManagedSectionChange.Replaced, newContent);
    }

    /// <summary>
    /// Creates the edit for content to which the managed section is appended.
    /// </summary>
    /// <param name="newContent">The complete new content.</param>
    /// <returns>An edit with <see cref="ManagedSectionChange.Appended" /> and <paramref name="newContent" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="newContent" /> is <see langword="null" />.</exception>
    public static ManagedSectionEdit Appended(string newContent)
    {
        ArgumentNullException.ThrowIfNull(newContent);

        return new ManagedSectionEdit(ManagedSectionChange.Appended, newContent);
    }
}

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
    /// that <see cref="LineEndings.DetectLineBreak" /> returns for <paramref name="existingContent" />.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="existingContent" /> is <see langword="null" />.
    /// </exception>
    public static ManagedSectionEdit Apply(string existingContent)
    {
        ArgumentNullException.ThrowIfNull(existingContent);

        var lineBreak = LineEndings.DetectLineBreak(existingContent);
        var section = ManagedSection.Text.Replace("\n", lineBreak, StringComparison.Ordinal);

        var beginIndex = existingContent.IndexOf(ManagedSection.BeginMarker, StringComparison.Ordinal);
        var endIndex = existingContent.IndexOf(ManagedSection.EndMarker, StringComparison.Ordinal);

        if (beginIndex < 0 && endIndex < 0)
        {
            return Append(existingContent, section, lineBreak);
        }

        var isWellFormed = beginIndex >= 0
                           && endIndex > beginIndex
                           && IsOnlyOccurrence(existingContent, ManagedSection.BeginMarker, beginIndex)
                           && IsOnlyOccurrence(existingContent, ManagedSection.EndMarker, endIndex);

        return isWellFormed
            ? Replace(existingContent, section, beginIndex, endIndex + ManagedSection.EndMarker.Length)
            : ManagedSectionEdit.Malformed;
    }

    private static ManagedSectionEdit Replace(string existingContent, string section, int spanStart, int spanEnd)
    {
        var currentSection = existingContent[spanStart..spanEnd];

        if (string.Equals(currentSection, section, StringComparison.Ordinal))
        {
            return ManagedSectionEdit.Unchanged;
        }

        var newContent = string.Concat(existingContent.AsSpan(0, spanStart), section, existingContent.AsSpan(spanEnd));

        return ManagedSectionEdit.Replaced(newContent);
    }

    private static ManagedSectionEdit Append(string existingContent, string section, string lineBreak)
    {
        if (existingContent.Length == 0)
        {
            return ManagedSectionEdit.Appended(section + lineBreak);
        }

        var finalLineBreak = existingContent.EndsWith('\n') ? string.Empty : lineBreak;
        var newContent = existingContent + finalLineBreak + lineBreak + section + lineBreak;

        return ManagedSectionEdit.Appended(newContent);
    }

    // A marker cannot overlap itself, so a first occurrence that is also the last one is the only one.
    private static bool IsOnlyOccurrence(string content, string marker, int firstIndex)
    {
        return content.LastIndexOf(marker, StringComparison.Ordinal) == firstIndex;
    }
}
