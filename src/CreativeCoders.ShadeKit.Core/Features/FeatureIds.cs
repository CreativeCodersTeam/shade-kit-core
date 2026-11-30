using System.Globalization;
using System.Text.RegularExpressions;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Provides the ID pattern of features and composes feature IDs.
/// </summary>
/// <remarks>
/// The ID pattern is <c>^[a-z0-9]+(-[a-z0-9]+)*$</c>: lower-case ASCII letters and digits in groups that are separated
/// by single hyphens. A value that matches it cannot contain a path separator, a dot, or white space, so it is safe
/// to use as a folder name below <c>.shadekit/features/</c>.
/// </remarks>
internal static partial class FeatureIds
{
    /// <summary>
    /// Determines whether the specified value matches the feature ID pattern.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="value" /> matches the ID pattern; <see langword="false" /> if it does
    /// not or is <see langword="null" />.
    /// </returns>
    public static bool IsValid(string? value)
    {
        return value is not null && IdPattern().IsMatch(value);
    }

    /// <summary>
    /// Composes the ID of a feature that was created from an issue.
    /// </summary>
    /// <param name="prefix">The tracker prefix, for example <c>gh</c>.</param>
    /// <param name="number">The issue number.</param>
    /// <param name="slug">The slug of the feature.</param>
    /// <returns>The feature ID in the form <c>&lt;prefix&gt;-&lt;number&gt;-&lt;slug&gt;</c>.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="prefix" /> or <paramref name="slug" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="number" /> is zero or negative.</exception>
    public static string ForIssue(string prefix, int number, string slug)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        ArgumentNullException.ThrowIfNull(slug);

        return string.Create(CultureInfo.InvariantCulture, $"{prefix}-{number}-{slug}");
    }

    /// <summary>
    /// Composes the ID of a feature that was not created from an issue.
    /// </summary>
    /// <param name="localTime">
    /// The local creation time. Its own date and clock time are used; it is not converted to another offset.
    /// </param>
    /// <param name="slug">The slug of the feature.</param>
    /// <returns>
    /// The feature ID in the form <c>&lt;yyyymmdd&gt;-&lt;hhmm&gt;-&lt;slug&gt;</c>, formatted with the invariant culture.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="slug" /> is <see langword="null" />.</exception>
    public static string ForTimestamp(DateTimeOffset localTime, string slug)
    {
        ArgumentNullException.ThrowIfNull(slug);

        return string.Create(CultureInfo.InvariantCulture, $"{localTime:yyyyMMdd-HHmm}-{slug}");
    }

    // \z instead of $: $ also matches before a final line feed, which would let "abc\n" through.
    [GeneratedRegex(@"^[a-z0-9]+(?:-[a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex IdPattern();
}
