using CreativeCoders.ShadeKit.Core.Git;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

/// <summary>
/// Creates <see cref="IGitClient" /> fakes that answer every query with fixed values.
/// </summary>
internal static class FakeGit
{
    /// <summary>
    /// Gets the git user that a fake reports when no user is specified.
    /// </summary>
    /// <value>A user with the name <c>Test User</c> and the email <c>test@example.invalid</c>.</value>
    public static GitUser DefaultUser { get; } = new GitUser("Test User", "test@example.invalid");

    /// <summary>
    /// Creates a git client that answers every query with the specified values, for any directory.
    /// </summary>
    /// <param name="isBare">The answer of <see cref="IGitClient.IsBareRepositoryAsync" />.</param>
    /// <param name="isInsideGitDir">The answer of <see cref="IGitClient.IsInsideGitDirAsync" />.</param>
    /// <param name="workingTreeRoot">The answer of <see cref="IGitClient.GetWorkingTreeRootAsync" />.</param>
    /// <param name="branch">
    /// The answer of <see cref="IGitClient.GetCurrentBranchAsync" />; <see langword="null" /> for a detached HEAD.
    /// </param>
    /// <param name="user">
    /// The answer of <see cref="IGitClient.GetUserAsync" />, or <see langword="null" /> for <see cref="DefaultUser" />.
    /// </param>
    /// <returns>The fake git client.</returns>
    public static IGitClient Create(bool isBare, bool isInsideGitDir, string? workingTreeRoot, string? branch = null,
        GitUser? user = null)
    {
        var git = A.Fake<IGitClient>();
        A.CallTo(() => git.IsBareRepositoryAsync(A<string>._, A<CancellationToken>._)).Returns(isBare);
        A.CallTo(() => git.IsInsideGitDirAsync(A<string>._, A<CancellationToken>._)).Returns(isInsideGitDir);
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._)).Returns(workingTreeRoot);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._)).Returns(branch);
        A.CallTo(() => git.GetUserAsync(A<string>._, A<CancellationToken>._)).Returns(user ?? DefaultUser);

        return git;
    }

    /// <summary>
    /// Creates a git client for which every directory is inside the working tree at the specified root.
    /// </summary>
    /// <param name="root">The working-tree root that git reports.</param>
    /// <param name="branch">
    /// The current branch that git reports; <see langword="null" /> for a detached HEAD.
    /// </param>
    /// <param name="user">The git user that git reports, or <see langword="null" /> for <see cref="DefaultUser" />.</param>
    /// <returns>The fake git client.</returns>
    public static IGitClient InWorkTree(string root, string? branch = null, GitUser? user = null)
    {
        return Create(isBare: false, isInsideGitDir: false, workingTreeRoot: root, branch: branch, user: user);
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
