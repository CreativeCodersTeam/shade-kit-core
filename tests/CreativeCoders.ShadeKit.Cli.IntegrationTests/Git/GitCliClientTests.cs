using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Git;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Git;

public class GitCliClientTests
{
    public enum Location
    {
        NotARepository,
        WorkTreeSubdirectory,
        GitDirectory,
        BareRepository
    }

    [Theory]
    [Trait("Requirement", "IF-7")]
    [InlineData(Location.NotARepository, false, false, false)]
    [InlineData(Location.WorkTreeSubdirectory, true, false, false)]
    [InlineData(Location.GitDirectory, false, false, true)]
    [InlineData(Location.BareRepository, false, true, true)]
    public async Task Queries_Location_ReturnExpectedAnswers(Location location, bool expectsWorkingTreeRoot,
        bool expectedIsBare, bool expectedIsInsideGitDir)
    {
        // Arrange
        using var directory = TempDirectory.Create();
        using var repository = location switch
        {
            Location.WorkTreeSubdirectory or Location.GitDirectory => await TempGitRepository.CreateAsync(),
            Location.BareRepository => await TempGitRepository.CreateBareAsync(),
            _ => null
        };
        var queriedDirectory = location switch
        {
            Location.WorkTreeSubdirectory => Directory.CreateDirectory(Path.Combine(repository!.Root, "sub")).FullName,
            Location.GitDirectory => repository!.GitDirectory,
            Location.BareRepository => repository!.Root,
            _ => directory.Path
        };
        var sut = new GitCliClient();

        // Act
        var workingTreeRoot = await sut.GetWorkingTreeRootAsync(queriedDirectory, TestContext.Current.CancellationToken);
        var isBare = await sut.IsBareRepositoryAsync(queriedDirectory, TestContext.Current.CancellationToken);
        var isInsideGitDir = await sut.IsInsideGitDirAsync(queriedDirectory, TestContext.Current.CancellationToken);

        // Assert
        workingTreeRoot.Should().Be(expectsWorkingTreeRoot ? repository!.Root : null);
        isBare.Should().Be(expectedIsBare);
        isInsideGitDir.Should().Be(expectedIsInsideGitDir);
    }

    [Fact]
    [Trait("Requirement", "FR-20")]
    public async Task GetWorkingTreeRootAsync_Subdirectory_ReturnsTopLevel()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var subdirectory = Directory.CreateDirectory(Path.Combine(repository.Root, "src", "nested", "deeper")).FullName;
        var sut = new GitCliClient();

        // Act
        var workingTreeRoot = await sut.GetWorkingTreeRootAsync(subdirectory, TestContext.Current.CancellationToken);

        // Assert
        workingTreeRoot.Should().Be(repository.Root);
    }

    [Fact]
    public async Task GetWorkingTreeRootAsync_RootWithSpacesAndNonAsciiCharacters_ReturnsTopLevel()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        await repository.RunGitAsync("init", "--quiet", "nested repo \u00e4\u00f6\u00fc");
        var nestedRoot = Path.Combine(repository.Root, "nested repo \u00e4\u00f6\u00fc");
        var subdirectory = Directory.CreateDirectory(Path.Combine(nestedRoot, "sub")).FullName;
        var sut = new GitCliClient();

        // Act
        var workingTreeRoot = await sut.GetWorkingTreeRootAsync(subdirectory, TestContext.Current.CancellationToken);

        // Assert
        workingTreeRoot.Should().Be(nestedRoot);
    }

    [Fact]
    [Trait("Requirement", "FR-6")]
    public async Task AllQueries_Repository_LeaveGitStateUnchanged()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        await repository.WriteAsync("README.md", "readme\n");
        await repository.RunGitAsync("add", "README.md");
        await repository.CommitAsync("initial");
        var subdirectory = Directory.CreateDirectory(Path.Combine(repository.Root, "sub")).FullName;
        var before = await GitStateSnapshot.CaptureAsync(repository);
        var sut = new GitCliClient();

        // Act
        foreach (var directory in new[] { repository.Root, subdirectory, repository.GitDirectory })
        {
            await sut.GetWorkingTreeRootAsync(directory, TestContext.Current.CancellationToken);
            await sut.IsBareRepositoryAsync(directory, TestContext.Current.CancellationToken);
            await sut.IsInsideGitDirAsync(directory, TestContext.Current.CancellationToken);
        }

        // Assert
        before.References.Should().Contain("refs/heads/main");
        (await GitStateSnapshot.CaptureAsync(repository)).Should().Be(before);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-6")]
    public async Task GetCurrentBranchAsync_BranchOrDetachedHead_ReturnsShortNameOrNull()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var sut = new GitCliClient();

        // Act
        var initialBranch = await sut.GetCurrentBranchAsync(repository.Root, TestContext.Current.CancellationToken);
        await repository.RunGitAsync("checkout", "--quiet", "-b", "feature/gh-142-x");
        var featureBranch = await sut.GetCurrentBranchAsync(repository.Root, TestContext.Current.CancellationToken);
        await repository.WriteAsync("README.md", "readme\n");
        await repository.RunGitAsync("add", "README.md");
        await repository.CommitAsync("initial");
        await repository.RunGitAsync("checkout", "--quiet", "--detach");
        var detachedBranch = await sut.GetCurrentBranchAsync(repository.Root, TestContext.Current.CancellationToken);

        // Assert
        initialBranch.Should().Be("main");
        featureBranch.Should().Be("feature/gh-142-x");
        detachedBranch.Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-6")]
    public async Task GetUserAsync_ConfiguredOrEmptyValues_ReturnsValuesOrNull()
    {
        // Arrange
        using var configuredRepository = await TempGitRepository.CreateAsync();
        await configuredRepository.RunGitAsync("config", "--local", "user.name", "Jane Doe");
        await configuredRepository.RunGitAsync("config", "--local", "user.email", "jane@example.invalid");
        // Local empty values override the developer's global git config, so the global values cannot leak in.
        using var emptyRepository = await TempGitRepository.CreateAsync();
        await emptyRepository.RunGitAsync("config", "--local", "user.name", "");
        await emptyRepository.RunGitAsync("config", "--local", "user.email", "");
        var sut = new GitCliClient();

        // Act
        var configuredUser = await sut.GetUserAsync(configuredRepository.Root, TestContext.Current.CancellationToken);
        var emptyUser = await sut.GetUserAsync(emptyRepository.Root, TestContext.Current.CancellationToken);

        // Assert
        configuredUser.Should().Be(new GitUser("Jane Doe", "jane@example.invalid"));
        emptyUser.Should().Be(new GitUser(null, null));
    }

    [Fact]
    public async Task Queries_DirectoryMissing_ReturnNotARepositoryAnswers()
    {
        // Arrange
        using var directory = TempDirectory.Create();
        var missingDirectory = Path.Combine(directory.Path, "missing");
        var sut = new GitCliClient();

        // Act
        var workingTreeRoot = await sut.GetWorkingTreeRootAsync(missingDirectory, TestContext.Current.CancellationToken);
        var isBare = await sut.IsBareRepositoryAsync(missingDirectory, TestContext.Current.CancellationToken);
        var isInsideGitDir = await sut.IsInsideGitDirAsync(missingDirectory, TestContext.Current.CancellationToken);

        // Assert
        workingTreeRoot.Should().BeNull();
        isBare.Should().BeFalse();
        isInsideGitDir.Should().BeFalse();
    }
}
