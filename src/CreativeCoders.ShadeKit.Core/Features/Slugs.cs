using System.Globalization;
using System.Text;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Derives feature slugs from titles and validates slugs.
/// </summary>
internal static class Slugs
{
    /// <summary>
    /// The maximum number of characters in a slug.
    /// </summary>
    public const int MaxLength = 40;

    private const string FallbackSlug = "feature";

    private const char Separator = '-';

    /// <summary>
    /// Derives a slug from the specified title.
    /// </summary>
    /// <param name="title">The title of the feature.</param>
    /// <returns>
    /// A slug that matches the feature ID pattern and has at most <see cref="MaxLength" /> characters, or
    /// <c>feature</c> when the title contains no letter or digit that can be kept.
    /// </returns>
    /// <remarks>
    /// The title is converted to lower case; <c>ä</c>, <c>ö</c>, <c>ü</c>, and <c>ß</c> become <c>ae</c>, <c>oe</c>,
    /// <c>ue</c>, and <c>ss</c>, and other diacritics are removed. Every run of characters other than <c>a–z</c> and
    /// <c>0–9</c> becomes one hyphen, and leading and trailing hyphens are removed. A longer result is cut to
    /// <see cref="MaxLength" /> characters; when the cut falls inside a word, it moves back to the last hyphen before
    /// it, if there is one.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="title" /> is <see langword="null" />.</exception>
    public static string FromTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        var letters = RemoveDiacritics(MapGermanLetters(title.Normalize(NormalizationForm.FormC).ToLowerInvariant()));
        var slug = Cut(CollapseToSeparators(letters));

        return slug.Length == 0 ? FallbackSlug : slug;
    }

    /// <summary>
    /// Determines whether the specified value is a valid slug.
    /// </summary>
    /// <param name="slug">The value to check, for example the value of <c>--slug</c>.</param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="slug" /> matches the feature ID pattern and has at most
    /// <see cref="MaxLength" /> characters; otherwise, <see langword="false" />.
    /// </returns>
    public static bool IsValid(string? slug)
    {
        return slug is { Length: <= MaxLength } && FeatureIds.IsValid(slug);
    }

    private static string MapGermanLetters(string value)
    {
        return value
            .Replace("ä", "ae", StringComparison.Ordinal)
            .Replace("ö", "oe", StringComparison.Ordinal)
            .Replace("ü", "ue", StringComparison.Ordinal)
            .Replace("ß", "ss", StringComparison.Ordinal);
    }

    private static string RemoveDiacritics(string value)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var character in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    private static string CollapseToSeparators(string value)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var character in value)
        {
            if (char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character))
            {
                builder.Append(character);
            }
            else if (builder.Length > 0 && builder[^1] != Separator)
            {
                builder.Append(Separator);
            }
        }

        return builder.ToString().TrimEnd(Separator);
    }

    private static string Cut(string slug)
    {
        if (slug.Length <= MaxLength)
        {
            return slug;
        }

        var cut = slug[..MaxLength];
        var cutInsideWord = cut[^1] != Separator && slug[MaxLength] != Separator;
        var lastSeparator = cut.LastIndexOf(Separator);

        if (cutInsideWord && lastSeparator >= 0)
        {
            cut = cut[..lastSeparator];
        }

        return cut.TrimEnd(Separator);
    }
}
