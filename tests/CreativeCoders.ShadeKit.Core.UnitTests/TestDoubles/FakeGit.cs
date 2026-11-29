using CreativeCoders.ShadeKit.Core.Git;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

/// <summary>
/// Creates <see cref="IGitClient" /> fakes that answer every query with fixed values.
/// </summary>
internal static class FakeGit
{
    /// <summary>
    /// Creates a git client that answers every query with the specified values, for any directory.
    /// </summary>
    /// <param name="isBare">The answer of <see cref="IGitClient.IsBareRepositoryAsync" />.</param>
    /// <param name="isInsideGitDir">The answer of <see cref="IGitClient.IsInsideGitDirAsync" />.</param>
    /// <param name="workingTreeRoot">The answer of <see cref="IGitClient.GetWorkingTreeRootAsync" />.</param>
    /// <returns>The fake git client.</returns>
    public static IGitClient Create(bool isBare, bool isInsideGitDir, string? workingTreeRoot)
    {
        var git = A.Fake<IGitClient>();
        A.CallTo(() => git.IsBareRepositoryAsync(A<string>._, A<CancellationToken>._)).Returns(isBare);
        A.CallTo(() => git.IsInsideGitDirAsync(A<string>._, A<CancellationToken>._)).Returns(isInsideGitDir);
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._)).Returns(workingTreeRoot);

        return git;
    }

    /// <summary>
    /// Creates a git client for which every directory is inside the working tree at the specified root.
    /// </summary>
    /// <param name="root">The working-tree root that git reports.</param>
    /// <returns>The fake git client.</returns>
    public static IGitClient InWorkTree(string root)
    {
        return Create(isBare: false, isInsideGitDir: false, workingTreeRoot: root);
    }

    /// <summary>
    /// Creates a git client whose executable cannot be found: every query throws <see cref="GitNotFoundException" />.
    /// </summary>
    /// <returns>The fake git client.</returns>
    public static IGitClient Missing()
    {
        var git = A.Fake<IGitClient>();
        A.CallTo(git).Throws(() => new GitNotFoundException("git cannot be started"));

        return git;
    }
}
