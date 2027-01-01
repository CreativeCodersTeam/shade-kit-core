using System.Text.RegularExpressions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

/// <summary>
/// Reads the skill files and the start-check spec from the repository that contains the test assembly.
/// </summary>
/// <remarks>
/// The skills are not part of the solution and are not copied to the test output, so the files are read from the
/// checkout. The repository root is the first directory above the test assembly that contains
/// <see cref="SolutionFileName" />.
/// </remarks>
internal static partial class RepositorySkills
{
    /// <summary>
    /// The name of the solution file that marks the repository root.
    /// </summary>
    public const string SolutionFileName = "ShadeKitCore.slnx";

    /// <summary>
    /// The skills that are finished: no skeleton banner and no unwritten part (CLAUDE.md, section Skills).
    /// </summary>
    public static readonly IReadOnlyList<string> FinishedSkillNames =
    [
        "shade-kit-interview", "shade-kit-checklist", "shade-kit-review", "shade-kit-new", "shade-kit-status",
        "shade-kit-research", "shade-kit-refine", "shade-kit-spec", "shade-kit-diagnose-bug", "shade-kit-plan",
        "shade-kit-simplify", "shade-kit-implement", "shade-kit-done"
    ];

    /// <summary>
    /// The marker comment that opens the start-check block.
    /// </summary>
    public const string BeginMarker = "<!-- shade-kit:start-check:begin -->";

    /// <summary>
    /// The marker comment that closes the start-check block.
    /// </summary>
    public const string EndMarker = "<!-- shade-kit:start-check:end -->";

    private static readonly Lazy<string> LazyRepositoryRoot = new Lazy<string>(FindRepositoryRoot);

    /// <summary>
    /// Gets the names of all skill directories under <c>skills/</c> that contain a <c>SKILL.md</c>, in ordinal order.
    /// </summary>
    /// <returns>The skill directory names.</returns>
    public static IReadOnlyList<string> DiscoverSkillNames()
    {
        var skillsDirectory = Path.Combine(LazyRepositoryRoot.Value, "skills");

        return Directory.GetDirectories(skillsDirectory)
            .Where(directory => File.Exists(Path.Combine(directory, "SKILL.md")))
            .Select(Path.GetFileName)
            .OfType<string>()
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Gets the names of all directories under <c>skills/</c>, whether or not they contain a <c>SKILL.md</c>.
    /// </summary>
    /// <returns>The directory names.</returns>
    public static IReadOnlyList<string> DiscoverSkillDirectoryNames()
    {
        return Directory.GetDirectories(Path.Combine(LazyRepositoryRoot.Value, "skills"))
            .Select(Path.GetFileName)
            .OfType<string>()
            .ToList();
    }

    /// <summary>
    /// Gets the paths of all files below the skill directories, without hidden files and without files in hidden
    /// directories (name starts with <c>.</c>, for example <c>.DS_Store</c>).
    /// </summary>
    /// <returns>
    /// The paths relative to <c>skills/</c> with <c>/</c> as separator, for example <c>shade-kit-new/SKILL.md</c>.
    /// </returns>
    public static IReadOnlyList<string> DiscoverSkillFilePaths()
    {
        var skillsDirectory = Path.Combine(LazyRepositoryRoot.Value, "skills");

        return Directory.GetDirectories(skillsDirectory)
            .SelectMany(directory => Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
            .Select(path => Path.GetRelativePath(skillsDirectory, path).Replace('\\', '/'))
            .Where(path => !path.Split('/').Any(part => part.StartsWith('.')))
            .ToList();
    }

    /// <summary>
    /// Reads the bytes of a file below <c>skills/</c>.
    /// </summary>
    /// <param name="relativePath">The path of the file relative to <c>skills/</c>.</param>
    /// <returns>The exact content of the file.</returns>
    public static byte[] ReadSkillFileBytes(string relativePath)
    {
        return File.ReadAllBytes(Path.Combine(LazyRepositoryRoot.Value, "skills", relativePath));
    }

    /// <summary>
    /// Determines whether a skill is a helper skill. Helper skills have a section <c>## Used by</c> (CLAUDE.md,
    /// section Skills); step skills do not.
    /// </summary>
    /// <param name="content">The content of the <c>SKILL.md</c>.</param>
    /// <returns><see langword="true" /> for a helper skill.</returns>
    public static bool IsHelperSkill(string content)
    {
        return ExtractSection(content, "Used by") is not null;
    }

    /// <summary>
    /// Returns the YAML frontmatter of a Markdown file, between the opening and the closing <c>---</c> line.
    /// </summary>
    /// <param name="content">The file content.</param>
    /// <returns>The frontmatter lines, or <see langword="null" /> when the file has no frontmatter.</returns>
    public static string? ExtractFrontmatter(string content)
    {
        const string Delimiter = "---\n";

        if (!content.StartsWith(Delimiter, StringComparison.Ordinal))
        {
            return null;
        }

        var end = content.IndexOf("\n" + Delimiter, Delimiter.Length - 1, StringComparison.Ordinal);

        return end < 0 ? null : content[Delimiter.Length..(end + 1)];
    }

    /// <summary>
    /// Reads the <c>SKILL.md</c> of a skill.
    /// </summary>
    /// <param name="skillName">The name of the skill directory.</param>
    /// <returns>The content of the file.</returns>
    public static string ReadSkill(string skillName)
    {
        return File.ReadAllText(Path.Combine(LazyRepositoryRoot.Value, "skills", skillName, "SKILL.md"));
    }

    /// <summary>
    /// Reads the spec that holds the canonical start-check block.
    /// </summary>
    /// <returns>The content of <c>docs/specs/skill-start-check.md</c>.</returns>
    public static string ReadStartCheckSpec()
    {
        return File.ReadAllText(Path.Combine(LazyRepositoryRoot.Value, "docs", "specs", "skill-start-check.md"));
    }

    /// <summary>
    /// Reads a file of the repository checkout.
    /// </summary>
    /// <param name="pathParts">The path relative to the repository root, one part per folder level.</param>
    /// <returns>The content of the file.</returns>
    public static string ReadRepositoryFile(params string[] pathParts)
    {
        return File.ReadAllText(Path.Combine([LazyRepositoryRoot.Value, .. pathParts]));
    }

    /// <summary>
    /// Returns the CLI calls a skill lists in its <c>## CLI calls</c> table (CLAUDE.md, section Skills): every code
    /// span in the first column of the table, in the order of the rows.
    /// </summary>
    /// <param name="content">The content of the <c>SKILL.md</c>.</param>
    /// <returns>The calls, with <c>\|</c> unescaped; empty when the skill has no such section or table.</returns>
    public static IReadOnlyList<string> ExtractCliCalls(string content)
    {
        var section = ExtractSection(content, "CLI calls");

        if (section is null)
        {
            return [];
        }

        return section.Split('\n')
            .Where(line => line.StartsWith('|'))
            .Select(FirstTableCell)
            .SelectMany(cell => CodeSpanRegex().Matches(cell).Select(match => match.Groups["code"].Value))
            .Select(code => code.Replace("\\|", "|", StringComparison.Ordinal))
            .ToList();
    }

    /// <summary>
    /// Returns the command words of a CLI call: the words after <c>shade-kit</c> up to the first option, placeholder,
    /// optional part, or ellipsis (<c>shade-kit feature list --active --json</c> gives <c>feature list</c>).
    /// </summary>
    /// <param name="call">The call, with or without the leading <c>shade-kit</c>.</param>
    /// <returns>The command words, separated by one space.</returns>
    public static string GetCliCommand(string call)
    {
        var words = call.Split(' ', StringSplitOptions.RemoveEmptyEntries).AsEnumerable();

        if (words.FirstOrDefault() == "shade-kit")
        {
            words = words.Skip(1);
        }

        return string.Join(' ', words.TakeWhile(word => !word.StartsWith('-') && !word.StartsWith('<')
                                                        && !word.StartsWith('[') && !word.StartsWith('…')));
    }

    /// <summary>
    /// Returns the text between the begin marker and the end marker, without the markers.
    /// </summary>
    /// <param name="content">The file content.</param>
    /// <returns>The block text, or <see langword="null" /> when the markers are missing or out of order.</returns>
    public static string? ExtractBlock(string content)
    {
        var begin = content.IndexOf(BeginMarker, StringComparison.Ordinal);
        var end = content.IndexOf(EndMarker, StringComparison.Ordinal);

        if (begin < 0 || end < begin)
        {
            return null;
        }

        var blockStart = begin + BeginMarker.Length;

        return content[blockStart..end];
    }

    /// <summary>
    /// Returns a level-2 section of a Markdown file, from its heading line up to the next level-2 heading.
    /// </summary>
    /// <param name="content">The file content.</param>
    /// <param name="heading">The heading text without <c>## </c>.</param>
    /// <returns>The section, or <see langword="null" /> when the file has no such heading.</returns>
    public static string? ExtractSection(string content, string heading)
    {
        var headingLine = "\n## " + heading + "\n";
        var start = content.IndexOf(headingLine, StringComparison.Ordinal);

        if (start < 0)
        {
            return null;
        }

        var next = content.IndexOf("\n## ", start + headingLine.Length - 1, StringComparison.Ordinal);

        return next < 0 ? content[start..] : content[start..next];
    }

    /// <summary>
    /// Counts the ordinal occurrences of a text.
    /// </summary>
    /// <param name="content">The text to search.</param>
    /// <param name="value">The text to count.</param>
    /// <returns>The number of non-overlapping occurrences.</returns>
    /// <exception cref="ArgumentException"><paramref name="value" /> is empty.</exception>
    public static int CountOccurrences(string content, string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);

        var count = 0;
        var index = content.IndexOf(value, StringComparison.Ordinal);

        while (index >= 0)
        {
            count++;
            index = content.IndexOf(value, index + value.Length, StringComparison.Ordinal);
        }

        return count;
    }

    // The first cell of a table row: the text between the leading `|` and the next `|` that is not escaped as `\|`.
    private static string FirstTableCell(string row)
    {
        for (var index = 1; index < row.Length; index++)
        {
            if (row[index] == '|' && row[index - 1] != '\\')
            {
                return row[1..index];
            }
        }

        return row[1..];
    }

    [GeneratedRegex("`(?<code>[^`]+)`", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex CodeSpanRegex();

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException(
            $"No directory above '{AppContext.BaseDirectory}' contains '{SolutionFileName}'. The skill tests read "
            + "the skill files from the repository checkout.");
    }
}
