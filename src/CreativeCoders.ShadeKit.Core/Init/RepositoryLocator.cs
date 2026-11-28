using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Represents the result of locating the repository that contains a start directory.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Root" /> and <see cref="Error" /> is set.
/// </remarks>
/// <param name="Root">
/// The absolute path of the working-tree root as git reports it, or <see langword="null" /> if a precondition failed.
/// </param>
/// <param name="Error">The precondition that failed, or <see langword="null" /> if the root was found.</param>
public sealed record RepositoryLocation(string? Root, ShadeKitError? Error);

/// <summary>
/// Locates the root of the git working tree that contains a start directory and checks the preconditions of
/// <c>init</c>.
/// </summary>
/// <remarks>
/// The checks run in this order: git is available, the repository is not bare, the start directory is not inside the
/// git directory, and the start directory is inside a working tree. When git is not available, no further query is
/// made. A bare repository also reports that it is inside the git directory, so the bare check comes first. The locator
/// only queries git and never touches the file system.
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

        if (!await git.IsAvailableAsync(cancellationToken).ConfigureAwait(false))
        {
            return Failed(ShadeKitCodes.GitNotFound,
                $"The git executable cannot be found or started, so the repository of '{startDirectory}' cannot be located.");
        }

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
            : new RepositoryLocation(root, Error: null);
    }

    private static RepositoryLocation Failed(string code, string message)
    {
        return new RepositoryLocation(Root: null, new ShadeKitError(code, message));
    }
}
