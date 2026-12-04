using CreativeCoders.ShadeKit.Core.Processes;

namespace CreativeCoders.ShadeKit.Core.Git;

/// <summary>
/// Provides an <see cref="IGitClient" /> that runs the <c>git</c> executable.
/// </summary>
/// <remarks>
/// Each query starts git through <see cref="ExternalCommandRunner" />: without a shell, with standard input closed and
/// standard output and standard error captured. Only read-only queries are run (<c>git rev-parse</c>,
/// <c>git symbolic-ref</c> without a new value, and <c>git config --get</c>), so git state and git configuration stay
/// unchanged. A git executable that cannot be started is reported as <see cref="GitNotFoundException" />.
/// </remarks>
public sealed class GitCliClient : IGitClient
{
    private const string TrueOutput = "true";

    private const string UserNameKey = "user.name";

    private const string UserEmailKey = "user.email";

    private readonly string _gitExecutable;

    private readonly ExternalCommandRunner _runner = new ExternalCommandRunner();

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
    /// <remarks>
    /// Runs <c>git rev-parse --show-toplevel</c> in <paramref name="directory" />. Git for Windows prints the path with
    /// forward slashes (<c>C:/repo</c>), so the output is normalized with <see cref="Path.GetFullPath(string)" />.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="directory" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="directory" /> is empty or consists only of white-space characters.
    /// </exception>
    /// <exception cref="GitNotFoundException">The git executable cannot be found or started.</exception>
    public async Task<string?> GetWorkingTreeRootAsync(string directory, CancellationToken cancellationToken = default)
    {
        var result = await RevParseAsync(directory, "--show-toplevel", cancellationToken).ConfigureAwait(false);

        return result.Succeeded ? Path.GetFullPath(result.Output) : null;
    }

    /// <inheritdoc />
    /// <remarks>Runs <c>git rev-parse --is-bare-repository</c> in <paramref name="directory" />.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="directory" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="directory" /> is empty or consists only of white-space characters.
    /// </exception>
    /// <exception cref="GitNotFoundException">The git executable cannot be found or started.</exception>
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
    /// <exception cref="GitNotFoundException">The git executable cannot be found or started.</exception>
    public Task<bool> IsInsideGitDirAsync(string directory, CancellationToken cancellationToken = default)
    {
        return RevParseFlagAsync(directory, "--is-inside-git-dir", cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Runs <c>git symbolic-ref --quiet --short HEAD</c> in <paramref name="directory" />. A non-zero exit code, which
    /// git returns for a detached HEAD and outside a repository, gives <see langword="null" />.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="directory" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="directory" /> is empty or consists only of white-space characters.
    /// </exception>
    /// <exception cref="GitNotFoundException">The git executable cannot be found or started.</exception>
    public async Task<string?> GetCurrentBranchAsync(string directory, CancellationToken cancellationToken = default)
    {
        var result = await RunInDirectoryAsync(directory, ["symbolic-ref", "--quiet", "--short", "HEAD"],
            cancellationToken).ConfigureAwait(false);

        return result.Succeeded ? result.Output : null;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Runs <c>git config --get user.name</c> and <c>git config --get user.email</c> in <paramref name="directory" />,
    /// so the value of the most specific configuration scope wins. A non-zero exit code, which git returns for a value
    /// that is not set, and an empty value both give <see langword="null" />.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="directory" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="directory" /> is empty or consists only of white-space characters.
    /// </exception>
    /// <exception cref="GitNotFoundException">The git executable cannot be found or started.</exception>
    public async Task<GitUser> GetUserAsync(string directory, CancellationToken cancellationToken = default)
    {
        var name = await GetConfigValueAsync(directory, UserNameKey, cancellationToken).ConfigureAwait(false);
        var email = await GetConfigValueAsync(directory, UserEmailKey, cancellationToken).ConfigureAwait(false);

        return new GitUser(name, email);
    }

    private async Task<string?> GetConfigValueAsync(string directory, string key, CancellationToken cancellationToken)
    {
        var result = await RunInDirectoryAsync(directory, ["config", "--get", key], cancellationToken)
            .ConfigureAwait(false);

        return result.Succeeded && result.Output.Length > 0 ? result.Output : null;
    }

    private async Task<bool> RevParseFlagAsync(string directory, string option, CancellationToken cancellationToken)
    {
        var result = await RevParseAsync(directory, option, cancellationToken).ConfigureAwait(false);

        return result.Succeeded && string.Equals(result.Output, TrueOutput, StringComparison.Ordinal);
    }

    private Task<GitResult> RevParseAsync(string directory, string option, CancellationToken cancellationToken)
    {
        return RunInDirectoryAsync(directory, ["rev-parse", option], cancellationToken);
    }

    private Task<GitResult> RunInDirectoryAsync(string directory, IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        // "-C ''" would make git query the current directory instead, so a blank directory is rejected.
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        // "-C <directory>" makes git run as if started in that directory; a missing directory is a failed query.
        return RunAsync(["-C", directory, ..arguments], cancellationToken);
    }

    private async Task<GitResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _runner.RunAsync(_gitExecutable, arguments, cancellationToken).ConfigureAwait(false);

            return new GitResult(result.ExitCode, result.StandardOutput.TrimEnd('\r', '\n'));
        }
        catch (ExecutableNotFoundException exception)
        {
            // The operating-system error stays the inner exception, as it was before the runner was extracted.
            throw new GitNotFoundException($"The git executable '{_gitExecutable}' cannot be found or started.",
                exception.InnerException ?? exception);
        }
    }

    private readonly record struct GitResult(int ExitCode, string Output)
    {
        public bool Succeeded => ExitCode == 0;
    }
}
