namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Represents the git state of a repository that a SHADE Kit command must not change.
/// </summary>
/// <remarks>
/// Two snapshots are equal when every part is equal; <see cref="Config"/> is compared byte by byte. Untracked files
/// are not part of the snapshot, so files that a command creates do not count as a change.
/// </remarks>
/// <param name="TrackedStatus">The porcelain status of <c>git status</c> without the untracked (<c>??</c>) lines.</param>
/// <param name="Head">The output of <c>git symbolic-ref HEAD</c>.</param>
/// <param name="References">The output of <c>git for-each-ref</c>.</param>
/// <param name="Config">The bytes of <c>.git/config</c>.</param>
internal sealed record GitStateSnapshot(
    string TrackedStatus,
    string Head,
    string References,
    IReadOnlyList<byte> Config)
{
    private const string UntrackedPrefix = "?? ";

    /// <summary>
    /// Captures the current git state of the specified repository.
    /// </summary>
    /// <param name="repository">The repository to inspect; it must have a work tree.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the snapshot.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="repository"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">A git command fails.</exception>
    public static async Task<GitStateSnapshot> CaptureAsync(TempGitRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        var status = await repository.RunGitAsync("status", "--porcelain=v1").ConfigureAwait(false);
        var head = await repository.RunGitAsync("symbolic-ref", "HEAD").ConfigureAwait(false);
        var references = await repository.RunGitAsync("for-each-ref").ConfigureAwait(false);
        var config = await File.ReadAllBytesAsync(Path.Combine(repository.GitDirectory, "config"))
            .ConfigureAwait(false);

        return new GitStateSnapshot(WithoutUntrackedLines(status), head, references, config);
    }

    /// <summary>
    /// Determines whether the specified snapshot describes the same git state as this snapshot.
    /// </summary>
    /// <param name="other">The snapshot to compare with this snapshot.</param>
    /// <returns>
    /// <see langword="true"/> if all parts are equal and <see cref="Config"/> has the same bytes; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    public bool Equals(GitStateSnapshot? other)
    {
        return other is not null
               && string.Equals(TrackedStatus, other.TrackedStatus, StringComparison.Ordinal)
               && string.Equals(Head, other.Head, StringComparison.Ordinal)
               && string.Equals(References, other.References, StringComparison.Ordinal)
               && Config.SequenceEqual(other.Config);
    }

    /// <summary>
    /// Returns a hash code that is consistent with <see cref="Equals(GitStateSnapshot)"/>.
    /// </summary>
    /// <returns>The hash code of this snapshot.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(TrackedStatus, Head, References, Config.Count);
    }

    private static string WithoutUntrackedLines(string status)
    {
        return string.Join('\n', status
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith(UntrackedPrefix, StringComparison.Ordinal)));
    }
}
