namespace CreativeCoders.ShadeKit.Core.Skills.Planning;

/// <summary>
/// Represents what the disk holds at one skill folder, as far as the plan needs it.
/// </summary>
/// <param name="Kind">One of the enumeration values that specifies what stands at the path of the folder.</param>
/// <param name="Files">
/// The facts per file of <see cref="SkillFolderWork.GetRelevantFiles" />, by the path relative to the skill folder;
/// empty unless <paramref name="Kind" /> is <see cref="SkillFolderKind.Folder" />.
/// </param>
internal sealed record SkillFolderFacts(SkillFolderKind Kind, IReadOnlyDictionary<string, SkillFileFacts> Files);

/// <summary>
/// Represents what the disk holds at the path of one file of a skill.
/// </summary>
/// <param name="Occupant">
/// What stands at the path or, for a link or a file, above it, with a path relative to the skills folder; or
/// <see langword="null" /> if the path is free.
/// </param>
/// <param name="Content">
/// The content of the file, or <see langword="null" /> if no regular file stands at the path.
/// </param>
internal sealed record SkillFileFacts(SkillPathOccupant? Occupant, ReadOnlyMemory<byte>? Content)
{
    /// <summary>
    /// Determines whether a regular file with exactly the specified content stands at the path.
    /// </summary>
    /// <param name="expected">The content to compare with.</param>
    /// <returns>
    /// <see langword="true" /> if the file is there with the same bytes; otherwise, <see langword="false" />.
    /// </returns>
    public bool HasContent(ReadOnlyMemory<byte> expected)
    {
        return Content is { } content && content.Span.SequenceEqual(expected.Span);
    }
}
