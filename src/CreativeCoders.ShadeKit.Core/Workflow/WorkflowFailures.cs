using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Workflow;

/// <summary>
/// Maps the IO and git-start failures of a workflow command to error envelopes.
/// </summary>
internal static class WorkflowFailures
{
    /// <summary>
    /// Runs the specified command and turns its IO and git-start failures into error envelopes.
    /// </summary>
    /// <remarks>
    /// A <see cref="FileOperationException" /> gives an <see cref="ShadeKitCodes.IoError" /> error with the message of
    /// the exception, which ends with the repository-relative path of the failed file operation. A
    /// <see cref="GitNotFoundException" /> gives a <see cref="ShadeKitCodes.GitNotFound" /> error. Both envelopes have no
    /// warnings. Every other exception propagates.
    /// </remarks>
    /// <typeparam name="TData">The type of the command-specific result data.</typeparam>
    /// <param name="command">The command to run.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <paramref name="command" />, or the error envelope of its IO or git-start failure.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="command" /> is <see langword="null" />.</exception>
    public static async Task<Envelope<TData>> MapAsync<TData>(Func<Task<Envelope<TData>>> command)
        where TData : class
    {
        ArgumentNullException.ThrowIfNull(command);

        try
        {
            return await command().ConfigureAwait(false);
        }
        catch (FileOperationException exception)
        {
            return Envelope<TData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, exception.Message), []);
        }
        catch (GitNotFoundException)
        {
            return Envelope<TData>.Failure(new ShadeKitError(ShadeKitCodes.GitNotFound,
                "The git executable cannot be found or started, so the command cannot read the current branch or " +
                "the git user."), []);
        }
    }
}
