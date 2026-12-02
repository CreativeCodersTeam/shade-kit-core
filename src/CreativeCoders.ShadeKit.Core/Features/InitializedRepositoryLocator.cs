using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Locates the initialised repository that contains a start directory; this is the common precondition of every
/// <c>feature</c> command.
/// </summary>
/// <remarks>
/// The repository is located with <see cref="RepositoryLocator" />, so its errors are reported as they are. Then
/// <c>.shadekit/config.json</c> must exist as a file at the repository root; its content is not read. The locator
/// never writes to the file system.
/// </remarks>
/// <param name="git">The git client used to locate the repository root.</param>
/// <param name="fileSystem">The file system that holds the repository.</param>
internal sealed class InitializedRepositoryLocator(IGitClient git, IFileSystem fileSystem)
{
    private readonly RepositoryLocator _locator = new RepositoryLocator(git);

    /// <summary>
    /// Locates the initialised repository that contains the specified start directory.
    /// </summary>
    /// <param name="startDirectory">The directory to start from, usually the current directory.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the initialised repository, the
    /// error of <see cref="RepositoryLocator.LocateAsync" />, or a <see cref="ShadeKitCodes.NotInitialized" /> error
    /// whose message names the repository root and points to <c>shade-kit init</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="startDirectory" /> is <see langword="null" />.
    /// </exception>
    public async Task<InitializedRepositoryResult> LocateAsync(string startDirectory,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(startDirectory);

        var location = await _locator.LocateAsync(startDirectory, cancellationToken).ConfigureAwait(false);

        if (location.Root is not { } root)
        {
            // RepositoryLocation carries an error whenever it has no root.
            return new InitializedRepositoryResult(Repository: null, location.Error!);
        }

        var files = new RepositoryFiles(fileSystem, root);

        if (!files.FileExists(ShadeKitPaths.ConfigFile))
        {
            return new InitializedRepositoryResult(Repository: null,
                new ShadeKitError(ShadeKitCodes.NotInitialized,
                    $"'{root}' is not initialised for SHADE Kit: {ShadeKitPaths.ConfigFile} does not exist. " +
                    "Run 'shade-kit init' first."));
        }

        return new InitializedRepositoryResult(new InitializedRepository(root, files), Error: null);
    }
}
