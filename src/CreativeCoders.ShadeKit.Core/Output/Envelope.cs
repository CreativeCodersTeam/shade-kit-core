using System.Diagnostics.CodeAnalysis;

namespace CreativeCoders.ShadeKit.Core.Output;

/// <summary>
/// Represents the JSON envelope that every agent-facing command writes as its result.
/// </summary>
/// <remarks>
/// On success <see cref="Ok" /> is <see langword="true" /> and <see cref="Error" /> is <see langword="null" />; on
/// failure <see cref="Ok" /> is <see langword="false" /> and <see cref="Data" /> is <see langword="null" />.
/// <see cref="Warnings" /> is never <see langword="null" />. Create instances with <see cref="Success" /> or
/// <see cref="Failure" /> to keep these rules.
/// </remarks>
/// <typeparam name="TData">The type of the command-specific result data.</typeparam>
/// <param name="Ok"><see langword="true" /> if the command succeeded; otherwise, <see langword="false" />.</param>
/// <param name="Data">The command-specific result data, or <see langword="null" /> on failure.</param>
/// <param name="Warnings">The warnings the command reported; empty if there are none.</param>
/// <param name="Error">The error that made the command fail, or <see langword="null" /> on success.</param>
public sealed record Envelope<TData>(
    bool Ok,
    TData? Data,
    IReadOnlyList<ShadeKitWarning> Warnings,
    ShadeKitError? Error)
    where TData : class
{
    /// <summary>
    /// Creates the envelope of a command that succeeded.
    /// </summary>
    /// <param name="data">The command-specific result data.</param>
    /// <param name="warnings">The warnings the command reported; empty if there are none.</param>
    /// <returns>An envelope with <see cref="Ok" /> set and no <see cref="Error" />.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="data" /> or <paramref name="warnings" /> is <see langword="null" />.
    /// </exception>
    [SuppressMessage("Design", "CA1000:Do not declare static members on generic types",
        Justification = "The factories are the planned contract; callers name the data type, e.g. Envelope<object>.Failure.")]
    public static Envelope<TData> Success(TData data, IReadOnlyList<ShadeKitWarning> warnings)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(warnings);

        return new Envelope<TData>(Ok: true, Data: data, Warnings: warnings, Error: null);
    }

    /// <summary>
    /// Creates the envelope of a command that failed.
    /// </summary>
    /// <param name="error">The error that made the command fail.</param>
    /// <param name="warnings">The warnings the command reported before it failed; empty if there are none.</param>
    /// <returns>An envelope with <see cref="Ok" /> cleared and no <see cref="Data" />.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="error" /> or <paramref name="warnings" /> is <see langword="null" />.
    /// </exception>
    [SuppressMessage("Design", "CA1000:Do not declare static members on generic types",
        Justification = "The factories are the planned contract; callers name the data type, e.g. Envelope<object>.Failure.")]
    public static Envelope<TData> Failure(ShadeKitError error, IReadOnlyList<ShadeKitWarning> warnings)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(warnings);

        return new Envelope<TData>(Ok: false, Data: null, Warnings: warnings, Error: error);
    }
}
