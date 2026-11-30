using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace CreativeCoders.ShadeKit.Core.Processes;

/// <summary>
/// Provides an <see cref="IExternalCommandRunner" /> that starts a real operating-system process.
/// </summary>
/// <remarks>
/// The process starts without a shell. Its standard input is closed right after the start, so a tool that waits for
/// input ends instead of hanging; standard output and standard error are captured as UTF-8. On cancellation, the
/// process and its child processes are killed. This class is the only place in SHADE Kit that starts a process.
/// </remarks>
internal sealed class ExternalCommandRunner : IExternalCommandRunner
{
    /// <inheritdoc />
    /// <exception cref="ArgumentNullException">
    /// <paramref name="executable" /> or <paramref name="arguments" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="executable" /> is empty or consists only of white-space characters.
    /// </exception>
    public async Task<ExternalCommandResult> RunAsync(string executable, IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        ArgumentNullException.ThrowIfNull(arguments);
        cancellationToken.ThrowIfCancellationRequested();

        using var process = StartProcess(CreateStartInfo(executable, arguments));
        process.StandardInput.Close();

        try
        {
            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            var output = await outputTask.ConfigureAwait(false);
            var error = await errorTask.ConfigureAwait(false);

            return new ExternalCommandResult(process.ExitCode, output, error);
        }
        catch (OperationCanceledException)
        {
            StopProcess(process);
            throw;
        }
    }

    private static ProcessStartInfo CreateStartInfo(string executable, IReadOnlyList<string> arguments)
    {
#pragma warning disable S4036 // The user's tools are resolved through PATH by design; the caller may pass an absolute path.
        var startInfo = new ProcessStartInfo(executable)
#pragma warning restore S4036
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }

    private static Process StartProcess(ProcessStartInfo startInfo)
    {
        try
        {
            return Process.Start(startInfo)
                   ?? throw new InvalidOperationException($"The executable '{startInfo.FileName}' did not start.");
        }
        catch (Win32Exception exception)
        {
            throw new ExecutableNotFoundException(
                $"The executable '{startInfo.FileName}' cannot be found or started.", exception);
        }
    }

    private static void StopProcess(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // The process has already exited; there is nothing left to stop.
        }
    }
}
