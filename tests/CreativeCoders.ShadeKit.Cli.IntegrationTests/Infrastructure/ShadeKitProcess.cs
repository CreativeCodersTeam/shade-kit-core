using System.Diagnostics;
using System.Text;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the built <c>shade-kit</c> CLI as a child process.
/// </summary>
/// <remarks>
/// <para>
/// The CLI runs as <c>dotnet shade-kit.dll</c> from the output directory of the integration tests, where the project
/// reference places it, through <see cref="ProcessRunner"/>, with <c>GIT_CEILING_DIRECTORIES</c> set to
/// <see cref="TempDirectory.BasePath"/>.
/// </para>
/// <para>
/// <c>install</c>, <c>update</c>, and <c>uninstall</c> write to the user folder, which must never be the real one. The
/// methods without a user folder therefore refuse these commands; <see cref="RunInUserFolderAsync"/> and
/// <see cref="RunUserFolderUsageErrorAsync"/> run them.
/// </para>
/// </remarks>
internal static class ShadeKitProcess
{
    // On Linux and macOS, .NET takes the user folder from this variable. On Windows, it asks the system and ignores it.
    private const string HomeVariable = "HOME";

    private static readonly string[] UserFolderCommands = ["install", "update", "uninstall"];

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
    /// <exception cref="ArgumentException">
    /// <paramref name="args"/> contain a command that writes to the user folder.
    /// </exception>
    /// <exception cref="InvalidOperationException">The process cannot be started.</exception>
    /// <exception cref="TimeoutException">
    /// The process does not exit within <see cref="ProcessRunner.Timeout"/>.
    /// </exception>
    public static Task<ProcessResult> RunAsync(string workingDirectory, params string[] args)
    {
        return ProcessRunner.RunAsync(CreateStartInfo(workingDirectory, args));
    }

    /// <summary>
    /// Runs <c>shade-kit</c> with the specified temporary directory as the user folder, on Linux and macOS only.
    /// </summary>
    /// <remarks>
    /// On Windows, the process would write to the real user folder, so this method skips the calling test there instead
    /// of starting the process.
    /// </remarks>
    /// <param name="userFolder">The temporary directory that takes the place of the user folder.</param>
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
    public static Task<ProcessResult> RunInUserFolderAsync(TempDirectory userFolder, string workingDirectory,
        params string[] args)
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip(
                "On Windows, .NET ignores HOME and USERPROFILE, so the CLI would write to the real user folder.");
        }

        return ProcessRunner.RunAsync(CreateStartInfo(userFolder, workingDirectory, args));
    }

    /// <summary>
    /// Runs <c>shade-kit</c> with arguments that end in a usage error before the user folder is read, on every system.
    /// </summary>
    /// <remarks>
    /// Only for such arguments: on Windows, <paramref name="userFolder"/> has no effect, so a call that gets past the
    /// check of its arguments would write to the real user folder. Where the command allows it, combine the error under
    /// test with an unknown agent, so the call stays harmless even when the check under test is broken.
    /// </remarks>
    /// <param name="userFolder">
    /// The temporary directory that takes the place of the user folder on Linux and macOS.
    /// </param>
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
    public static Task<ProcessResult> RunUserFolderUsageErrorAsync(TempDirectory userFolder, string workingDirectory,
        params string[] args)
    {
        return ProcessRunner.RunAsync(CreateStartInfo(userFolder, workingDirectory, args));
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
    /// <exception cref="ArgumentException">
    /// <paramref name="args"/> contain a command that writes to the user folder.
    /// </exception>
    internal static ProcessStartInfo CreateStartInfo(string workingDirectory, params string[] args)
    {
        if (args.Intersect(UserFolderCommands, StringComparer.Ordinal).Any())
        {
            throw new ArgumentException("This command writes to the user folder; run it with a temporary one.",
                nameof(args));
        }

        return CreateUnguardedStartInfo(workingDirectory, args);
    }

    private static ProcessStartInfo CreateStartInfo(TempDirectory userFolder, string workingDirectory, string[] args)
    {
        var startInfo = CreateUnguardedStartInfo(workingDirectory, args);
        startInfo.Environment[HomeVariable] = userFolder.Path;

        return startInfo;
    }

    private static ProcessStartInfo CreateUnguardedStartInfo(string workingDirectory, string[] args)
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
