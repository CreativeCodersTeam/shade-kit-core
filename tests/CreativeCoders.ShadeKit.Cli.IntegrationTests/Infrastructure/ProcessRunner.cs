using System.Diagnostics;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Represents the result of a child process.
/// </summary>
/// <param name="ExitCode">The exit code of the process.</param>
/// <param name="StandardOutput">Everything the process wrote to standard output.</param>
/// <param name="StandardError">Everything the process wrote to standard error.</param>
internal sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);

/// <summary>
/// Runs child processes for the integration tests.
/// </summary>
/// <remarks>
/// Standard input is closed right after the start, standard output and standard error are read in parallel, and a
/// process that runs longer than <see cref="Timeout"/> is killed.
/// </remarks>
internal static class ProcessRunner
{
    /// <summary>
    /// The longest time a child process may run before it is killed.
    /// </summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Runs the process that the specified start information describes.
    /// </summary>
    /// <param name="startInfo">The start information; it must redirect all three standard streams.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the exit code and the complete
    /// standard output and standard error of the process.
    /// </returns>
    /// <exception cref="InvalidOperationException">The process cannot be started.</exception>
    /// <exception cref="TimeoutException">The process does not exit within <see cref="Timeout"/>.</exception>
    public static async Task<ProcessResult> RunAsync(ProcessStartInfo startInfo)
    {
        var commandLine = $"{startInfo.FileName} {string.Join(' ', startInfo.ArgumentList)}";
        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException($"{commandLine} could not be started.");
        process.StandardInput.Close();

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();

        using var timeout = new CancellationTokenSource(Timeout);
        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{commandLine} did not exit within {Timeout.TotalSeconds} seconds.");
        }

        var output = await outputTask.ConfigureAwait(false);
        var error = await errorTask.ConfigureAwait(false);

        return new ProcessResult(process.ExitCode, output, error);
    }
}
