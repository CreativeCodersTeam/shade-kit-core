namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Specifies what <c>init</c> did with a file or directory.
/// </summary>
public enum EntryResult
{
    /// <summary>
    /// The entry did not exist and was created.
    /// </summary>
    Created,

    /// <summary>
    /// The entry already existed and was left as it is.
    /// </summary>
    Skipped,

    /// <summary>
    /// The entry already existed and its managed section was written.
    /// </summary>
    Updated,

    /// <summary>
    /// The entry already existed and its managed section was already current.
    /// </summary>
    Unchanged
}

/// <summary>
/// Represents one file or directory that <c>init</c> processed.
/// </summary>
/// <param name="Path">The path of the entry, relative to <see cref="InitData.Root" />.</param>
/// <param name="Result">One of the enumeration values that specifies what <c>init</c> did with the entry.</param>
public sealed record InitEntry(string Path, EntryResult Result);

/// <summary>
/// Represents the <c>data</c> payload of the <c>init</c> envelope.
/// </summary>
/// <param name="Root">The absolute path of the repository root; the only absolute path in the payload.</param>
/// <param name="Entries">The processed entries, each with a path relative to <paramref name="Root" />.</param>
public sealed record InitData(string Root, IReadOnlyList<InitEntry> Entries);
