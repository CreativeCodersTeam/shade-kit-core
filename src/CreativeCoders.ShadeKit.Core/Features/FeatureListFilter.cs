using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the result of parsing the filter options of <c>feature list</c>.
/// </summary>
/// <param name="Filter">The filter, or <see langword="null" /> if the options are not valid.</param>
/// <param name="Error">
/// The <see cref="ShadeKitCodes.UsageError" /> error if the options are not valid; otherwise, <see langword="null" />.
/// </param>
internal sealed record FeatureListFilterParse(FeatureListFilter? Filter, ShadeKitError? Error);

/// <summary>
/// Represents the phase filter of <c>feature list</c>, given by <c>--phase</c> or <c>--active</c>.
/// </summary>
/// <remarks>
/// The phases are <c>new</c>, <c>spec</c>, <c>implement</c>, and <c>done</c>. Phases are compared ordinally, so the
/// comparison is case-sensitive.
/// </remarks>
/// <param name="Phases">
/// The phases that <c>--phase</c> names, or <see langword="null" /> if <c>--phase</c> is not given.
/// </param>
/// <param name="ActiveOnly">
/// <see langword="true" /> if <c>--active</c> is given, which matches every phase except <c>done</c>; otherwise,
/// <see langword="false" />.
/// </param>
internal sealed record FeatureListFilter(IReadOnlySet<string>? Phases, bool ActiveOnly)
{
    private const string DonePhase = "done";

    private static readonly string[] KnownPhases = ["new", "spec", "implement", DonePhase];

    private const string KnownPhasesText = "new, spec, implement, or done";

    /// <summary>
    /// Parses the values of <c>--phase</c> and <c>--active</c>.
    /// </summary>
    /// <remarks>
    /// <paramref name="phases" /> is split at every comma, and each entry is taken as it is: entries are not trimmed,
    /// and an empty entry, such as the one after the comma in <c>new,</c>, is not a phase. A phase named more than once
    /// counts once.
    /// </remarks>
    /// <param name="phases">
    /// The value of <c>--phase</c> exactly as given, or <see langword="null" /> if the option is not given.
    /// </param>
    /// <param name="active"><see langword="true" /> if <c>--active</c> is given; otherwise, <see langword="false" />.</param>
    /// <returns>
    /// The filter; or a <see cref="ShadeKitCodes.UsageError" /> error if both options are given or an entry of
    /// <paramref name="phases" /> is not a phase.
    /// </returns>
    public static FeatureListFilterParse Parse(string? phases, bool active)
    {
        if (phases is null)
        {
            return new FeatureListFilterParse(new FeatureListFilter(Phases: null, active), Error: null);
        }

        if (active)
        {
            return UsageError("--phase and --active cannot be used together.");
        }

        var entries = phases.Split(',');

        if (Array.Find(entries, entry => !KnownPhases.Contains(entry, StringComparer.Ordinal)) is { } unknown)
        {
            return UsageError(
                $"--phase '{phases}' names the unknown phase '{unknown}'; use {KnownPhasesText}.");
        }

        return new FeatureListFilterParse(
            new FeatureListFilter(entries.ToHashSet(StringComparer.Ordinal), ActiveOnly: false), Error: null);
    }

    /// <summary>
    /// Determines whether a feature in the specified phase passes the filter.
    /// </summary>
    /// <param name="phase">The phase of the feature.</param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="phase" /> is one of <see cref="Phases" />, or is not <c>done</c> when
    /// <see cref="ActiveOnly" /> is set, or if neither option was given; otherwise, <see langword="false" />.
    /// </returns>
    public bool Matches(string phase)
    {
        if (Phases is not null)
        {
            return Phases.Contains(phase);
        }

        return !ActiveOnly || !string.Equals(phase, DonePhase, StringComparison.Ordinal);
    }

    private static FeatureListFilterParse UsageError(string message)
    {
        return new FeatureListFilterParse(Filter: null, new ShadeKitError(ShadeKitCodes.UsageError, message));
    }
}
