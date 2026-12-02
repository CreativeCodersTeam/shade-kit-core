using CreativeCoders.ShadeKit.Core.Processes;

namespace CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

/// <summary>
/// Provides an <see cref="IExternalCommandRunner" /> that answers scripted commands and records every call.
/// </summary>
/// <remarks>
/// A command is identified by its executable and its exact argument list. A call to a command that was not scripted
/// throws an <see cref="InvalidOperationException" />, so an unexpected process start fails the test. No process is
/// ever started.
/// </remarks>
internal sealed class FakeCommandRunner : IExternalCommandRunner
{
    private readonly List<Script> _scripts = [];

    private readonly List<string> _missingExecutables = [];

    private readonly List<RecordedCall> _calls = [];

    /// <summary>
    /// Gets the calls that were made, in call order.
    /// </summary>
    /// <value>The executable and the arguments of every call, including calls that threw.</value>
    public IReadOnlyList<RecordedCall> Calls => _calls;

    /// <summary>
    /// Scripts the result of a command.
    /// </summary>
    /// <param name="executable">The executable of the command.</param>
    /// <param name="arguments">The exact arguments of the command.</param>
    /// <param name="exitCode">The exit code that the command returns.</param>
    /// <param name="standardOutput">The standard output that the command returns.</param>
    /// <param name="standardError">The standard error that the command returns.</param>
    /// <returns>This runner, so further commands can be scripted.</returns>
    public FakeCommandRunner Returns(string executable, IReadOnlyList<string> arguments, int exitCode,
        string standardOutput = "", string standardError = "")
    {
        _scripts.Add(new Script(executable, arguments,
            new ExternalCommandResult(exitCode, standardOutput, standardError)));

        return this;
    }

    /// <summary>
    /// Scripts an executable that cannot be found: every call to it throws <see cref="ExecutableNotFoundException" />.
    /// </summary>
    /// <param name="executable">The executable that is missing.</param>
    /// <returns>This runner, so further commands can be scripted.</returns>
    public FakeCommandRunner Missing(string executable)
    {
        _missingExecutables.Add(executable);

        return this;
    }

    /// <inheritdoc />
    /// <exception cref="ExecutableNotFoundException">The executable was scripted as missing.</exception>
    /// <exception cref="InvalidOperationException">The command was not scripted.</exception>
    public Task<ExternalCommandResult> RunAsync(string executable, IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _calls.Add(new RecordedCall(executable, [..arguments]));

        if (_missingExecutables.Contains(executable, StringComparer.Ordinal))
        {
            throw new ExecutableNotFoundException($"The executable '{executable}' cannot be found or started.");
        }

        var script = _scripts.Find(candidate => candidate.Matches(executable, arguments))
                     ?? throw new InvalidOperationException(
                         $"The command '{executable} {string.Join(' ', arguments)}' was not scripted.");

        return Task.FromResult(script.Result);
    }

    /// <summary>
    /// Represents one call of <see cref="RunAsync" />.
    /// </summary>
    /// <param name="Executable">The executable that was called.</param>
    /// <param name="Arguments">The arguments of the call.</param>
    internal sealed record RecordedCall(string Executable, IReadOnlyList<string> Arguments);

    private sealed record Script(string Executable, IReadOnlyList<string> Arguments, ExternalCommandResult Result)
    {
        public bool Matches(string executable, IReadOnlyList<string> arguments)
        {
            return string.Equals(Executable, executable, StringComparison.Ordinal)
                   && Arguments.SequenceEqual(arguments, StringComparer.Ordinal);
        }
    }
}
