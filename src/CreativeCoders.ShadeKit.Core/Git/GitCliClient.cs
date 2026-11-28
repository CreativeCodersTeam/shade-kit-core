using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace CreativeCoders.ShadeKit.Core.Git;

/// <summary>
/// Provides an <see cref="IGitClient" /> that runs the <c>git</c> executable.
/// </summary>
/// <remarks>
/// Each query starts git without a shell, with standard input closed and standard output and standard error
/// captured. Only <c>git --version</c> and <c>git rev-parse</c> queries are run, so git state and git configuration
/// stay unchanged.
/// </remarks>
public sealed class GitCliClient : IGitClient
{
    private const string TrueOutput = "true";

    private readonly string _gitExecutable;

    /// <summary>
    /// Initializes a new instance of the <see cref="GitCliClient" /> class that runs the specified git executable.
    /// </summary>
    /// <param name="gitExecutable">The name or path of the git executable. The name is resolved through <c>PATH</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="gitExecutable" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="gitExecutable" /> is empty or consists only of white-space characters.
    /// </exception>
    public GitCliClient(string gitExecutable = "git")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gitExecutable);

        _gitExecutable = gitExecutable;
    }

    /// <inheritdoc />
    /// <remarks>Runs <c>git --version</c>. A git executable that cannot be started yields <see langword="false" />.</remarks>
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await RunAsync(["--version"], cancellationToken).ConfigureAwait(false);

            return result.Succeeded;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    /// <inheritdoc />
    /// <remarks>Runs <c>git rev-parse --show-toplevel</c> in <paramref name="directory" />.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="directory" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="directory" /> is empty or consists only of white-space characters.
    /// </exception>
    /// <exception cref="Win32Exception">The git executable cannot be started.</exception>
    public async Task<string?> GetWorkingTreeRootAsync(string directory, CancellationToken cancellationToken = default)
    {
        var result = await RevParseAsync(directory, "--show-toplevel", cancellationToken).ConfigureAwait(false);

        return result.Succeeded ? result.Output : null;
    }

    /// <inheritdoc />
    /// <remarks>Runs <c>git rev-parse --is-bare-repository</c> in <paramref name="directory" />.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="directory" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="directory" /> is empty or consists only of white-space characters.
    /// </exception>
    /// <exception cref="Win32Exception">The git executable cannot be started.</exception>
    public Task<bool> IsBareRepositoryAsync(string directory, CancellationToken cancellationToken = default)
    {
        return RevParseFlagAsync(directory, "--is-bare-repository", cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>Runs <c>git rev-parse --is-inside-git-dir</c> in <paramref name="directory" />.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="directory" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="directory" /> is empty or consists only of white-space characters.
    /// </exception>
    /// <exception cref="Win32Exception">The git executable cannot be started.</exception>
    public Task<bool> IsInsideGitDirAsync(string directory, CancellationToken cancellationToken = default)
    {
        return RevParseFlagAsync(directory, "--is-inside-git-dir", cancellationToken);
    }

    private async Task<bool> RevParseFlagAsync(string directory, string option, CancellationToken cancellationToken)
    {
        var result = await RevParseAsync(directory, option, cancellationToken).ConfigureAwait(false);

        return result.Succeeded && string.Equals(result.Output, TrueOutput, StringComparison.Ordinal);
    }

    private Task<GitResult> RevParseAsync(string directory, string option, CancellationToken cancellationToken)
    {
        // "-C ''" would make git query the current directory instead, so a blank directory is rejected.
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        // "-C <directory>" makes git run as if started in that directory; a missing directory is a failed query.
        return RunAsync(["-C", directory, "rev-parse", option], cancellationToken);
    }

    private async Task<GitResult> RunAsync(IEnumerable<string> arguments, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

#pragma warning disable S4036 // The user's git is resolved through PATH by design; the caller may pass an absolute path.
        var startInfo = new ProcessStartInfo(_gitExecutable)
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

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException($"The git executable '{_gitExecutable}' did not start.");
        process.StandardInput.Close();

        try
        {
            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            var output = await outputTask.ConfigureAwait(false);
            await errorTask.ConfigureAwait(false);

            return new GitResult(process.ExitCode, output.TrimEnd('\r', '\n'));
        }
        catch (OperationCanceledException)
        {
            StopProcess(process);
            throw;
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

    private readonly record struct GitResult(int ExitCode, string Output)
    {
        public bool Succeeded => ExitCode == 0;
    }
}
