using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Represents the result of <see cref="InitService.InitializeAsync" />.
/// </summary>
/// <remarks>
/// A successful outcome has <see cref="Data" /> and no <see cref="Error" />; a failed outcome has an
/// <see cref="Error" /> and no <see cref="Data" />.
/// </remarks>
/// <param name="Data">The <c>init</c> result data, or <see langword="null" /> on failure.</param>
/// <param name="Warnings">The warnings <c>init</c> reported; empty if there are none.</param>
/// <param name="Error">The error that made <c>init</c> fail, or <see langword="null" /> on success.</param>
public sealed record InitOutcome(InitData? Data, IReadOnlyList<ShadeKitWarning> Warnings, ShadeKitError? Error)
{
    /// <summary>
    /// Gets a value that indicates whether <c>init</c> succeeded.
    /// </summary>
    /// <value><see langword="true" /> if <see cref="Error" /> is <see langword="null" />; otherwise, <see langword="false" />.</value>
    public bool Ok => Error is null;

    /// <summary>
    /// Gets the process exit code of <c>init</c>.
    /// </summary>
    /// <value>
    /// <see cref="ShadeKitExitCodes.Success" /> if <see cref="Ok" /> is <see langword="true" />; otherwise,
    /// <see cref="ShadeKitExitCodes.Failure" />.
    /// </value>
    public int ExitCode => Ok ? ShadeKitExitCodes.Success : ShadeKitExitCodes.Failure;

    /// <summary>
    /// Creates the JSON envelope of this outcome.
    /// </summary>
    /// <returns>
    /// A success envelope with <see cref="Data" /> if <see cref="Ok" /> is <see langword="true" />; otherwise, a failure
    /// envelope with <see cref="Error" />. Both carry <see cref="Warnings" />.
    /// </returns>
    /// <exception cref="InvalidOperationException">The outcome has neither <see cref="Data" /> nor an <see cref="Error" />.</exception>
    public Envelope<InitData> ToEnvelope()
    {
        if (Error is not null)
        {
            return Envelope<InitData>.Failure(Error, Warnings);
        }

        var data = Data ?? throw new InvalidOperationException("A successful init outcome must carry data.");

        return Envelope<InitData>.Success(data, Warnings);
    }
}
