using System.Diagnostics;
using System.Text;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Represents the result of a <c>shade-kit</c> child process.
/// </summary>
/// <param name="ExitCode">The exit code of the process.</param>
/// <param name="StandardOutput">Everything the process wrote to standard output.</param>
/// <param name="StandardError">Everything the process wrote to standard error.</param>
internal sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);

/// <summary>
/// Runs the built <c>shade-kit</c> CLI as a child process.
/// </summary>
/// <remarks>
/// The CLI runs as <c>dotnet shade-kit.dll</c> from the output directory of the integration tests, where the project
/// reference places it. Standard input is closed right after the start, <c>GIT_CEILING_DIRECTORIES</c> is set to
/// <see cref="TempDirectory.BasePath"/>, and a process that runs longer than <see cref="Timeout"/> is killed.
/// </remarks>
internal static class ShadeKitProcess
{
    /// <summary>
    /// The longest time a <c>shade-kit</c> process may run before it is killed.
    /// </summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    private const string CliAssemblyFileName = "shade-kit.dll";

    private const string DotnetHostPathVariable = "DOTNET_HOST_PATH";

    /// <summary>
    /// Runs <c>shade-kit</c> with the specified arguments in the specified working directory.
    /// </summary>
    /// <param name="workingDirectory">The working directory of the process.</param>
    /// <param name="args">The arguments passed to <c>shade-kit</c>.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the exit code and the complete
    /// standard output and standard error of the process.
    /// </returns>
    /// <exception cref="InvalidOperationException">The process cannot be started.</exception>
    /// <exception cref="TimeoutException">The process does not exit within <see cref="Timeout"/>.</exception>
    public static Task<ProcessResult> RunAsync(string workingDirectory, params string[] args)
    {
        return RunAsync(CreateStartInfo(workingDirectory, args));
    }

    /// <summary>
    /// Runs the process that the specified start information describes, the same way as a <c>shade-kit</c> process.
    /// </summary>
    /// <remarks>
    /// Standard input is closed right after the start, and a process that runs longer than <see cref="Timeout"/> is
    /// killed. Tests use this overload to check that guarantee with a process that reads standard input.
    /// </remarks>
    /// <param name="startInfo">
    /// The start information, usually created by <see cref="CreateStartInfo"/>; it must redirect all three standard
    /// streams.
    /// </param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the exit code and the complete
    /// standard output and standard error of the process.
    /// </returns>
    /// <exception cref="InvalidOperationException">The process cannot be started.</exception>
    /// <exception cref="TimeoutException">The process does not exit within <see cref="Timeout"/>.</exception>
    internal static async Task<ProcessResult> RunAsync(ProcessStartInfo startInfo)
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

    /// <summary>
    /// Creates the start information of a <c>shade-kit</c> process.
    /// </summary>
    /// <remarks>
    /// The process runs <c>shade-kit.dll</c> from the output directory with <c>$DOTNET_HOST_PATH</c> (or <c>dotnet</c>),
    /// redirects all three standard streams, and inherits the environment of the test process with
    /// <c>GIT_CEILING_DIRECTORIES</c> set to <see cref="TempDirectory.BasePath"/>.
    /// </remarks>
    /// <param name="workingDirectory">The working directory of the process.</param>
    /// <param name="args">The arguments passed to <c>shade-kit</c>.</param>
    /// <returns>The start information.</returns>
    internal static ProcessStartInfo CreateStartInfo(string workingDirectory, params string[] args)
    {
        var startInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable(DotnetHostPathVariable) ?? "dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false
        };

        startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, CliAssemblyFileName));
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        startInfo.Environment[TempDirectory.GitCeilingDirectoriesVariable] = TempDirectory.BasePath;

        return startInfo;
    }
}
