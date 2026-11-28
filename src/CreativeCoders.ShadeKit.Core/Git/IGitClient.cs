namespace CreativeCoders.ShadeKit.Core.Git;

/// <summary>
/// Provides read-only access to git for SHADE Kit.
/// </summary>
/// <remarks>
/// All git access of the kit goes through this interface. Implementations never change git state or git
/// configuration.
/// </remarks>
public interface IGitClient
{
    /// <summary>
    /// Determines whether the git executable can be found and started.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result is <see langword="true" /> if git can be
    /// started and reports its version; otherwise, <see langword="false" />.
    /// </returns>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the root of the working tree that contains the specified directory.
    /// </summary>
    /// <param name="directory">The directory to resolve.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the absolute path of the
    /// working-tree root, or <see langword="null" /> if <paramref name="directory" /> is not inside a working tree.
    /// </returns>
    Task<string?> GetWorkingTreeRootAsync(string directory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines whether the specified directory belongs to a bare repository.
    /// </summary>
    /// <param name="directory">The directory to check.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result is <see langword="true" /> if the repository
    /// is bare; <see langword="false" /> if it is not bare or <paramref name="directory" /> is not in a repository.
    /// </returns>
    Task<bool> IsBareRepositoryAsync(string directory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines whether the specified directory is inside the git directory of a repository.
    /// </summary>
    /// <param name="directory">The directory to check.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result is <see langword="true" /> if
    /// <paramref name="directory" /> is inside a git directory (this includes a bare repository); otherwise,
    /// <see langword="false" />, also when it is not in a repository.
    /// </returns>
    Task<bool> IsInsideGitDirAsync(string directory, CancellationToken cancellationToken = default);
}
