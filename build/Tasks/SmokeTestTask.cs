using System.Diagnostics;
using System.Text.Json;
using Cake.Common.Build;
using Cake.Common.Diagnostics;
using Cake.Core.IO;
using Cake.Frosting;
using CreativeCoders.CakeBuild.Tasks;
using CreativeCoders.CakeBuild.Tasks.Defaults;

namespace Build.Tasks;

/// <summary>
/// Runs <c>shade-kit version --json</c> with the binary published for the host runtime and checks that it
/// reports the version of this build.
/// </summary>
/// <remarks>
/// The task fails if the binary does not exit within one minute, exits with a non-zero code, writes output that is
/// not a JSON envelope with <c>data.version</c>, or reports a <c>data.version</c> that differs from the SemVer version
/// GitVersion computed for this build. If no binary was published for the host runtime, the task fails on a build
/// server and only warns on a local build.
/// </remarks>
[TaskName("SmokeTest")]
[IsDependentOn(typeof(PublishTask))]
public class SmokeTestTask : FrostingTaskBase<BuildContext>
{
    // How long the binary may run; a process that is still running after this time is killed.
    private static readonly TimeSpan ProcessTimeout = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Runs the published binary for the host runtime and compares the version it reports with the build version.
    /// </summary>
    /// <param name="context">The build context that provides the published runtimes, directories, and version.</param>
    /// <returns>A completed task.</returns>
    /// <exception cref="InvalidOperationException">
    /// No binary was published for the host runtime on a build server, the binary did not exit within one minute, the
    /// binary exited with a non-zero code, its output is not a JSON envelope with <c>data.version</c>, or it reports a
    /// version other than the build version.
    /// </exception>
    protected override async Task RunAsyncCore(BuildContext context)
    {
        var runtime = TargetRuntimes.Host;

        if (!context.Runtimes.Contains(runtime))
        {
            var message = $"No binary published for host runtime '{runtime}' (published: {string.Join(", ", context.Runtimes)})";

            // A CI build must never pass without running the binary; locally, publishing other runtimes is legitimate.
            if (!context.BuildSystem().IsLocalBuild)
            {
                throw new InvalidOperationException($"Smoke test failed: {message}");
            }

            context.Warning($"Skip smoke test: {message}");
            return;
        }

        var executable = context.GetPublishDir(runtime)
            .CombineWithFilePath(TargetRuntimes.IsWindows(runtime) ? "shade-kit.exe" : "shade-kit");

        context.Information($"Smoke test: {executable.FullPath} version --json");

        var (exitCode, output) = await RunBinaryAsync(executable).ConfigureAwait(false);

        context.Information(output);

        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Smoke test failed: '{executable}' exited with code {exitCode}");
        }

        var reportedVersion = ReadVersion(output);
        var expectedVersion = context.Version.SemVer;

        if (reportedVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Smoke test failed: binary reports version '{reportedVersion}', expected '{expectedVersion}'");
        }

        context.Information($"Smoke test passed: version {reportedVersion}");
    }

    /// <summary>
    /// Runs <c>version --json</c> with the specified binary and waits at most one minute for it to exit.
    /// </summary>
    /// <remarks>
    /// The process is started directly instead of through Cake's <c>StartProcess</c>: with a timeout, Cake waits with
    /// <see cref="Process.WaitForExit(int)" />, which does not wait until the redirected output is read, and then
    /// returns the lines read so far. A short-lived binary can exit before its output was read, so Cake reports empty
    /// output. Here standard output is read to its end before the exit code is taken.
    /// </remarks>
    /// <param name="executable">The path of the published binary.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the exit code of the binary and
    /// everything it wrote to standard output.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The binary cannot be started or did not exit within one minute.
    /// </exception>
    private static async Task<(int ExitCode, string StandardOutput)> RunBinaryAsync(FilePath executable)
    {
        var startInfo = new ProcessStartInfo(executable.FullPath, "version --json")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false
        };

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException($"Smoke test failed: '{executable}' could not be started");
        using var timeout = new CancellationTokenSource(ProcessTimeout);

        try
        {
            var standardOutput = await process.StandardOutput.ReadToEndAsync(timeout.Token).ConfigureAwait(false);
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);

            return (process.ExitCode, standardOutput);
        }
        catch (OperationCanceledException exception) when (timeout.IsCancellationRequested)
        {
            process.Kill(entireProcessTree: true);

            throw new InvalidOperationException(
                $"Smoke test failed: '{executable}' did not exit within {ProcessTimeout.TotalSeconds:0} seconds and timed out",
                exception);
        }
    }

    /// <summary>
    /// Reads <c>data.version</c> from the JSON envelope that <c>version --json</c> wrote.
    /// </summary>
    /// <param name="json">The standard output of the binary.</param>
    /// <returns>The reported version, or <see langword="null" /> if <c>data.version</c> is JSON <c>null</c>.</returns>
    /// <exception cref="InvalidOperationException">
    /// <paramref name="json" /> is not JSON, has no <c>data</c> object, or has no string or <c>null</c> value in
    /// <c>data.version</c>.
    /// </exception>
    private static string? ReadVersion(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);

            return document.RootElement.GetProperty("data").GetProperty("version").GetString();
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException
                                              or InvalidOperationException)
        {
            throw new InvalidOperationException(
                $"Smoke test failed: unexpected output of 'version --json': {json}", exception);
        }
    }
}
