using System.Diagnostics;
using System.Text;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Represents a real git repository in a temporary directory that is deleted when disposed.
/// </summary>
/// <remarks>
/// This is test infrastructure: it runs the <c>git</c> executable to set up and inspect repositories. Every git
/// process it starts has <c>GIT_CEILING_DIRECTORIES</c> set to <see cref="TempDirectory.BasePath"/>.
/// </remarks>
internal sealed class TempGitRepository : IDisposable
{
    private const string InitialBranch = "main";

    private readonly TempDirectory _directory;

    private TempGitRepository(TempDirectory directory, string gitDirectory)
    {
        _directory = directory;
        GitDirectory = gitDirectory;
    }

    /// <summary>
    /// Gets the resolved real path of the repository root.
    /// </summary>
    /// <value>The working-tree root for a work-tree repository; the repository directory itself for a bare repository.</value>
    public string Root => _directory.Path;

    /// <summary>
    /// Gets the resolved real path of the git directory.
    /// </summary>
    /// <value><c>&lt;Root&gt;/.git</c> for a work-tree repository; <see cref="Root"/> for a bare repository.</value>
    public string GitDirectory { get; }

    /// <summary>
    /// Creates a new repository with a work tree in a temporary directory.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation. The task result contains the created repository.</returns>
    public static Task<TempGitRepository> CreateAsync()
    {
        return CreateCoreAsync(bare: false);
    }

    /// <summary>
    /// Creates a new bare repository in a temporary directory.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation. The task result contains the created repository.</returns>
    public static Task<TempGitRepository> CreateBareAsync()
    {
        return CreateCoreAsync(bare: true);
    }

    /// <summary>
    /// Runs git with the specified arguments in <see cref="Root"/>.
    /// </summary>
    /// <param name="args">The arguments passed to git.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the standard output of git.</returns>
    /// <exception cref="InvalidOperationException">git exits with a non-zero exit code.</exception>
    public Task<string> RunGitAsync(params string[] args)
    {
        return RunGitInAsync(Root, args);
    }

    /// <summary>
    /// Deletes the repository directory and everything in it.
    /// </summary>
    public void Dispose()
    {
        _directory.Dispose();
    }

    private static async Task<TempGitRepository> CreateCoreAsync(bool bare)
    {
        var directory = TempDirectory.Create();
        try
        {
            string[] initArgs = bare
                ? ["init", "--quiet", "--bare", $"--initial-branch={InitialBranch}"]
                : ["init", "--quiet", $"--initial-branch={InitialBranch}"];
            await RunGitInAsync(directory.Path, initArgs).ConfigureAwait(false);

            var gitDirectory = bare ? directory.Path : Path.Combine(directory.Path, ".git");

            return new TempGitRepository(directory, gitDirectory);
        }
        catch
        {
            directory.Dispose();
            throw;
        }
    }

    private static async Task<string> RunGitInAsync(string workingDirectory, string[] args)
    {
        var startInfo = new ProcessStartInfo("git")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false
        };
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        startInfo.Environment[TempDirectory.GitCeilingDirectoriesVariable] = TempDirectory.BasePath;

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException("git could not be started.");
        process.StandardInput.Close();

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync().ConfigureAwait(false);
        var output = await outputTask.ConfigureAwait(false);
        var error = await errorTask.ConfigureAwait(false);

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"git {string.Join(' ', args)} failed with exit code {process.ExitCode}: {error}");
        }

        return output;
    }
}
