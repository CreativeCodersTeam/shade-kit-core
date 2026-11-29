using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Represents the result of locating the repository that contains a start directory.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Root" /> and <see cref="Error" /> is set. Create instances with <see cref="Found" /> or
/// <see cref="Failed" /> to keep this rule.
/// </remarks>
public sealed record RepositoryLocation
{
    private RepositoryLocation(string? root, ShadeKitError? error)
    {
        Root = root;
        Error = error;
    }

    /// <summary>
    /// Gets the root of the working tree.
    /// </summary>
    /// <value>
    /// The absolute path of the working-tree root as git reports it, or <see langword="null" /> if a precondition
    /// failed.
    /// </value>
    public string? Root { get; }

    /// <summary>
    /// Gets the precondition that failed.
    /// </summary>
    /// <value>The error of the failed precondition, or <see langword="null" /> if the root was found.</value>
    public ShadeKitError? Error { get; }

    /// <summary>
    /// Creates the location of a working tree that was found.
    /// </summary>
    /// <param name="root">The absolute path of the working-tree root.</param>
    /// <returns>A location with <see cref="Root" /> set and no <see cref="Error" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="root" /> is <see langword="null" />.</exception>
    public static RepositoryLocation Found(string root)
    {
        ArgumentNullException.ThrowIfNull(root);

        return new RepositoryLocation(root, error: null);
    }

    /// <summary>
    /// Creates the location of a start directory for which a precondition failed.
    /// </summary>
    /// <param name="error">The error of the failed precondition.</param>
    /// <returns>A location with <see cref="Error" /> set and no <see cref="Root" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error" /> is <see langword="null" />.</exception>
    public static RepositoryLocation Failed(ShadeKitError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return new RepositoryLocation(root: null, error);
    }
}

/// <summary>
/// Locates the root of the git working tree that contains a start directory and checks the preconditions of
/// <c>init</c>.
/// </summary>
/// <remarks>
/// The checks run in this order: the repository is not bare, the start directory is not inside the git directory,
/// and the start directory is inside a working tree. A git executable that cannot be found or started fails the first
/// query, and no further query is made. A bare repository also reports that it is inside the git directory, so the
/// bare check comes first. The locator only queries git and never touches the file system.
/// </remarks>
/// <param name="git">The git client used for all queries.</param>
public sealed class RepositoryLocator(IGitClient git)
{
    /// <summary>
    /// Locates the working-tree root that contains the specified start directory.
    /// </summary>
    /// <param name="startDirectory">The directory to start from, usually the current directory.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the working-tree root, or the error
    /// <see cref="ShadeKitCodes.GitNotFound" />, <see cref="ShadeKitCodes.BareRepo" />,
    /// <see cref="ShadeKitCodes.InsideGitDir" />, or <see cref="ShadeKitCodes.NotAGitRepo" /> of the first precondition
    /// that failed. Every error message names <paramref name="startDirectory" />.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="startDirectory" /> is <see langword="null" />.</exception>
    public async Task<RepositoryLocation> LocateAsync(string startDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(startDirectory);

        try
        {
            return await QueryAsync(startDirectory, cancellationToken).ConfigureAwait(false);
        }
        catch (GitNotFoundException)
        {
            return Failed(ShadeKitCodes.GitNotFound,
                "The git executable cannot be found or started, so the repository of " +
                $"'{startDirectory}' cannot be located.");
        }
    }

    private async Task<RepositoryLocation> QueryAsync(string startDirectory, CancellationToken cancellationToken)
    {
        if (await git.IsBareRepositoryAsync(startDirectory, cancellationToken).ConfigureAwait(false))
        {
            return Failed(ShadeKitCodes.BareRepo, $"'{startDirectory}' belongs to a bare repository.");
        }

        if (await git.IsInsideGitDirAsync(startDirectory, cancellationToken).ConfigureAwait(false))
        {
            return Failed(ShadeKitCodes.InsideGitDir, $"'{startDirectory}' is inside the .git directory.");
        }

        var root = await git.GetWorkingTreeRootAsync(startDirectory, cancellationToken).ConfigureAwait(false);

        return root is null
            ? Failed(ShadeKitCodes.NotAGitRepo, $"'{startDirectory}' is not inside a git working tree.")
            : RepositoryLocation.Found(root);
    }

    private static RepositoryLocation Failed(string code, string message)
    {
        return RepositoryLocation.Failed(new ShadeKitError(code, message));
    }
}
