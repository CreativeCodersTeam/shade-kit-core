namespace CreativeCoders.ShadeKit.Core.Output;

/// <summary>
/// Asks the human to confirm an action that cannot be undone.
/// </summary>
public interface IConfirmationPrompt
{
    /// <summary>
    /// Asks the specified question and waits for the answer of the human.
    /// </summary>
    /// <remarks>
    /// An implementation never waits when no human can answer, for example because there is no terminal; it returns
    /// <see langword="false" /> without asking instead.
    /// </remarks>
    /// <param name="question">The question to ask, as plain text that can be answered with yes or no.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result is <see langword="true" /> if the human
    /// answered yes; otherwise, <see langword="false" />, also if nobody can be asked.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="question" /> is <see langword="null" />.</exception>
    Task<bool> ConfirmAsync(string question, CancellationToken cancellationToken = default);
}
