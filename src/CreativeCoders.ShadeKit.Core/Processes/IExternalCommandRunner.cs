namespace CreativeCoders.ShadeKit.Core.Processes;

/// <summary>
/// Represents the result of an external command that ran to completion.
/// </summary>
/// <param name="ExitCode">The exit code of the process.</param>
/// <param name="StandardOutput">The complete standard output of the process, decoded as UTF-8 and not trimmed.</param>
/// <param name="StandardError">The complete standard error of the process, decoded as UTF-8 and not trimmed.</param>
internal sealed record ExternalCommandResult(int ExitCode, string StandardOutput, string StandardError);

/// <summary>
/// Defines the seam through which SHADE Kit starts external processes.
/// </summary>
/// <remarks>
/// Every external tool that Core uses (<c>git</c>, <c>gh</c>) runs through this interface, so tests can replace the
/// process with a scripted result.
/// </remarks>
internal interface IExternalCommandRunner
{
    /// <summary>
    /// Runs the specified executable with the specified arguments and waits for it to exit.
    /// </summary>
    /// <param name="executable">The name or path of the executable. A name is resolved through <c>PATH</c>.</param>
    /// <param name="arguments">The arguments, passed to the process one by one without a shell.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    /// A task that represents the asynchronous run. The task result contains the exit code and the captured output.
    /// A non-zero exit code is a result, not an exception.
    /// </returns>
    /// <exception cref="ExecutableNotFoundException">The executable cannot be found or started.</exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="cancellationToken" /> was canceled; a process that was already started is stopped.
    /// </exception>
    Task<ExternalCommandResult> RunAsync(string executable, IReadOnlyList<string> arguments,
        CancellationToken cancellationToken);
}
