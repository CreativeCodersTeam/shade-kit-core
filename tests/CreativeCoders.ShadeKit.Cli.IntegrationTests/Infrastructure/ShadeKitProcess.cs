using System.Diagnostics;
using System.Text;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the built <c>shade-kit</c> CLI as a child process.
/// </summary>
/// <remarks>
/// The CLI runs as <c>dotnet shade-kit.dll</c> from the output directory of the integration tests, where the project
/// reference places it, through <see cref="ProcessRunner"/>, with <c>GIT_CEILING_DIRECTORIES</c> set to
/// <see cref="TempDirectory.BasePath"/>.
/// </remarks>
internal static class ShadeKitProcess
{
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
    /// <exception cref="TimeoutException">
    /// The process does not exit within <see cref="ProcessRunner.Timeout"/>.
    /// </exception>
    public static Task<ProcessResult> RunAsync(string workingDirectory, params string[] args)
    {
        return ProcessRunner.RunAsync(CreateStartInfo(workingDirectory, args));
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
