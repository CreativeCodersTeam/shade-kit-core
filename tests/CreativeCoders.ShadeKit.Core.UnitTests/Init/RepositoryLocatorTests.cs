using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Init;

public class RepositoryLocatorTests
{
    private const string StartDirectory = "/work/repo/src/feature";

    private const string RepositoryRoot = "/work/repo";

    [Fact]
    [Trait("Requirement", "FR-1")]
    public async Task LocateAsync_WorkTreeSubdirectory_ReturnsRootReportedByGit()
    {
        // Arrange
        var git = CreateGit(isAvailable: true, isBare: false, isInsideGitDir: false, workingTreeRoot: RepositoryRoot);
        var sut = new RepositoryLocator(git);

        // Act
        var location = await sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        location.Root.Should().Be(RepositoryRoot);
        location.Error.Should().BeNull();
        A.CallTo(() => git.GetWorkingTreeRootAsync(StartDirectory, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    [Trait("Requirement", "FR-2")]
    public async Task LocateAsync_NotARepository_ReturnsNotAGitRepo()
    {
        // Arrange
        var git = CreateGit(isAvailable: true, isBare: false, isInsideGitDir: false, workingTreeRoot: null);
        var sut = new RepositoryLocator(git);

        // Act
        var location = await sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        location.Root.Should().BeNull();
        location.Error.Should().NotBeNull();
        location.Error.Code.Should().Be(ShadeKitCodes.NotAGitRepo);
        location.Error.Message.Should().Contain(StartDirectory);
    }

    [Fact]
    [Trait("Requirement", "FR-3")]
    public async Task LocateAsync_BareRepository_ReturnsBareRepo()
    {
        // Arrange — git reports a bare repository as bare and as inside the git directory
        var git = CreateGit(isAvailable: true, isBare: true, isInsideGitDir: true, workingTreeRoot: null);
        var sut = new RepositoryLocator(git);

        // Act
        var location = await sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        location.Root.Should().BeNull();
        location.Error.Should().NotBeNull();
        location.Error.Code.Should().Be(ShadeKitCodes.BareRepo);
        location.Error.Message.Should().Contain(StartDirectory);
    }

    [Fact]
    [Trait("Requirement", "FR-4")]
    public async Task LocateAsync_InsideGitDir_ReturnsInsideGitDir()
    {
        // Arrange — inside .git, git reports no working-tree root
        var git = CreateGit(isAvailable: true, isBare: false, isInsideGitDir: true, workingTreeRoot: null);
        var sut = new RepositoryLocator(git);

        // Act
        var location = await sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        location.Root.Should().BeNull();
        location.Error.Should().NotBeNull();
        location.Error.Code.Should().Be(ShadeKitCodes.InsideGitDir);
        location.Error.Message.Should().Contain(StartDirectory);
    }

    [Fact]
    [Trait("Requirement", "FR-5")]
    public async Task LocateAsync_GitUnavailable_ReturnsGitNotFoundWithoutFurtherQueries()
    {
        // Arrange
        var git = CreateGit(isAvailable: false, isBare: false, isInsideGitDir: false, workingTreeRoot: null);
        var sut = new RepositoryLocator(git);

        // Act
        var location = await sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        location.Root.Should().BeNull();
        location.Error.Should().NotBeNull();
        location.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
        location.Error.Message.Should().Contain(StartDirectory);
        A.CallTo(() => git.IsBareRepositoryAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
        A.CallTo(() => git.IsInsideGitDirAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    [Trait("Requirement", "FR-3")]
    public async Task LocateAsync_BareRepository_MakesNoFurtherQueries()
    {
        // Arrange — inside-git-dir = false isolates the bare check from the inside-git-dir check
        var git = CreateGit(isAvailable: true, isBare: true, isInsideGitDir: false, workingTreeRoot: RepositoryRoot);
        var sut = new RepositoryLocator(git);

        // Act
        var location = await sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        location.Root.Should().BeNull();
        location.Error.Should().NotBeNull();
        location.Error.Code.Should().Be(ShadeKitCodes.BareRepo);
        A.CallTo(() => git.IsInsideGitDirAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    [Trait("Requirement", "FR-4")]
    public async Task LocateAsync_InsideGitDirWithRoot_ReturnsInsideGitDirWithoutRootQuery()
    {
        // Arrange — a root that git would report must not win over the inside-git-dir check
        var git = CreateGit(isAvailable: true, isBare: false, isInsideGitDir: true, workingTreeRoot: RepositoryRoot);
        var sut = new RepositoryLocator(git);

        // Act
        var location = await sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        location.Root.Should().BeNull();
        location.Error.Should().NotBeNull();
        location.Error.Code.Should().Be(ShadeKitCodes.InsideGitDir);
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task LocateAsync_GitQueryThrows_PropagatesException()
    {
        // Arrange
        var git = CreateGit(isAvailable: true, isBare: false, isInsideGitDir: false, workingTreeRoot: RepositoryRoot);
        A.CallTo(() => git.IsBareRepositoryAsync(A<string>._, A<CancellationToken>._))
            .ThrowsAsync(new InvalidOperationException("git failed"));
        var sut = new RepositoryLocator(git);

        // Act
        var act = () => sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("git failed");
    }

    [Fact]
    public async Task LocateAsync_GitQueryCanceled_PropagatesOperationCanceledException()
    {
        // Arrange
        var git = CreateGit(isAvailable: true, isBare: false, isInsideGitDir: false, workingTreeRoot: RepositoryRoot);
        A.CallTo(() => git.IsAvailableAsync(A<CancellationToken>._))
            .ThrowsAsync(new OperationCanceledException());
        var sut = new RepositoryLocator(git);

        // Act
        var act = () => sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task LocateAsync_CancellationToken_IsForwardedToEveryQuery()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        var token = cancellationTokenSource.Token;
        var git = CreateGit(isAvailable: true, isBare: false, isInsideGitDir: false, workingTreeRoot: RepositoryRoot);
        var sut = new RepositoryLocator(git);

        // Act
        await sut.LocateAsync(StartDirectory, token);

        // Assert
        A.CallTo(() => git.IsAvailableAsync(token)).MustHaveHappenedOnceExactly();
        A.CallTo(() => git.IsBareRepositoryAsync(StartDirectory, token)).MustHaveHappenedOnceExactly();
        A.CallTo(() => git.IsInsideGitDirAsync(StartDirectory, token)).MustHaveHappenedOnceExactly();
        A.CallTo(() => git.GetWorkingTreeRootAsync(StartDirectory, token)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task LocateAsync_NullStartDirectory_ThrowsArgumentNullException()
    {
        // Arrange
        var git = A.Fake<IGitClient>();
        var sut = new RepositoryLocator(git);

        // Act
        var act = () => sut.LocateAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
        A.CallTo(git).MustNotHaveHappened();
    }

    private static IGitClient CreateGit(bool isAvailable, bool isBare, bool isInsideGitDir, string? workingTreeRoot)
    {
        var git = A.Fake<IGitClient>();
        A.CallTo(() => git.IsAvailableAsync(A<CancellationToken>._)).Returns(isAvailable);
        A.CallTo(() => git.IsBareRepositoryAsync(A<string>._, A<CancellationToken>._)).Returns(isBare);
        A.CallTo(() => git.IsInsideGitDirAsync(A<string>._, A<CancellationToken>._)).Returns(isInsideGitDir);
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._)).Returns(workingTreeRoot);

        return git;
    }
}
