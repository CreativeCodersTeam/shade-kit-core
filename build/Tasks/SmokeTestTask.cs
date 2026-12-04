using System.Text.Json;
using Cake.Common;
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
    // How long the binary may run; Cake kills a process that is still running after this time.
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
    protected override Task RunAsyncCore(BuildContext context)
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
            return Task.CompletedTask;
        }

        var executable = context.GetPublishDir(runtime)
            .CombineWithFilePath(TargetRuntimes.IsWindows(runtime) ? "shade-kit.exe" : "shade-kit");

        context.Information($"Smoke test: {executable.FullPath} version --json");

        var exitCode = RunBinary(context, executable, out var standardOutput);

        var output = string.Join(Environment.NewLine, standardOutput);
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

        return Task.CompletedTask;
    }

    /// <summary>
    /// Runs <c>version --json</c> with the specified binary and waits at most one minute for it to exit.
    /// </summary>
    /// <param name="context">The build context that starts the process.</param>
    /// <param name="executable">The path of the published binary.</param>
    /// <param name="standardOutput">When this method returns, contains the lines the binary wrote to standard output.</param>
    /// <returns>The exit code of the binary.</returns>
    /// <exception cref="InvalidOperationException">The binary did not exit within one minute.</exception>
    private static int RunBinary(BuildContext context, FilePath executable, out IEnumerable<string> standardOutput)
    {
        var settings = new ProcessSettings
        {
            Arguments = "version --json",
            RedirectStandardOutput = true,
            Timeout = (int)ProcessTimeout.TotalMilliseconds
        };

        try
        {
            return context.StartProcess(executable, settings, out standardOutput);
        }
        catch (TimeoutException exception)
        {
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
