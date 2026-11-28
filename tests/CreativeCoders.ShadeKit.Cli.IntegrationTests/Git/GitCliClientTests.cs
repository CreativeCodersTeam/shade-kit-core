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
        var isAvailable = await sut.IsAvailableAsync(TestContext.Current.CancellationToken);
        var workingTreeRoot = await sut.GetWorkingTreeRootAsync(queriedDirectory, TestContext.Current.CancellationToken);
        var isBare = await sut.IsBareRepositoryAsync(queriedDirectory, TestContext.Current.CancellationToken);
        var isInsideGitDir = await sut.IsInsideGitDirAsync(queriedDirectory, TestContext.Current.CancellationToken);

        // Assert
        isAvailable.Should().BeTrue();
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
        await File.WriteAllTextAsync(Path.Combine(repository.Root, "README.md"), "readme\n",
            TestContext.Current.CancellationToken);
        await repository.RunGitAsync("add", "README.md");
        await repository.RunGitAsync("-c", "user.name=Test", "-c", "user.email=test@example.invalid",
            "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", "initial");
        var subdirectory = Directory.CreateDirectory(Path.Combine(repository.Root, "sub")).FullName;
        var before = ReadGitState(repository.GitDirectory);
        var sut = new GitCliClient();

        // Act
        await sut.IsAvailableAsync(TestContext.Current.CancellationToken);
        foreach (var directory in new[] { repository.Root, subdirectory, repository.GitDirectory })
        {
            await sut.GetWorkingTreeRootAsync(directory, TestContext.Current.CancellationToken);
            await sut.IsBareRepositoryAsync(directory, TestContext.Current.CancellationToken);
            await sut.IsInsideGitDirAsync(directory, TestContext.Current.CancellationToken);
        }

        // Assert
        var after = ReadGitState(repository.GitDirectory);
        before.Should().ContainKey("refs/heads/main");
        after.Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task IsAvailableAsync_GitInstalled_ReturnsTrue()
    {
        // Arrange
        var sut = new GitCliClient();

        // Act
        var isAvailable = await sut.IsAvailableAsync(TestContext.Current.CancellationToken);

        // Assert
        isAvailable.Should().BeTrue();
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

    private static Dictionary<string, byte[]> ReadGitState(string gitDirectory)
    {
        var state = new Dictionary<string, byte[]>
        {
            ["config"] = File.ReadAllBytes(Path.Combine(gitDirectory, "config")),
            ["HEAD"] = File.ReadAllBytes(Path.Combine(gitDirectory, "HEAD"))
        };

        var packedRefs = Path.Combine(gitDirectory, "packed-refs");
        if (File.Exists(packedRefs))
        {
            state["packed-refs"] = File.ReadAllBytes(packedRefs);
        }

        foreach (var file in Directory.EnumerateFiles(Path.Combine(gitDirectory, "refs"), "*", SearchOption.AllDirectories))
        {
            var key = Path.GetRelativePath(gitDirectory, file).Replace(Path.DirectorySeparatorChar, '/');
            state[key] = File.ReadAllBytes(file);
        }

        return state;
    }
}
