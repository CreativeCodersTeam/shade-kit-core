using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

public class GitStateSnapshotTests
{
    [Fact]
    public async Task CaptureAsync_UntrackedFileAdded_EqualsPreviousSnapshot()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var before = await GitStateSnapshot.CaptureAsync(repository);
        await File.WriteAllTextAsync(Path.Combine(repository.Root, "untracked.txt"), "new\n",
            TestContext.Current.CancellationToken);

        // Act
        var after = await GitStateSnapshot.CaptureAsync(repository);

        // Assert
        after.Should().Be(before);
    }

    [Theory]
    [InlineData("staged-file")]
    [InlineData("config")]
    [InlineData("head")]
    [InlineData("branch")]
    public async Task CaptureAsync_GitStateChanged_DiffersFromPreviousSnapshot(string change)
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        await File.WriteAllTextAsync(Path.Combine(repository.Root, "file.txt"), "content\n",
            TestContext.Current.CancellationToken);
        await repository.RunGitAsync("add", "file.txt");
        await repository.RunGitAsync("-c", "user.name=SHADE Kit Tests", "-c", "user.email=tests@example.invalid",
            "-c", "commit.gpgsign=false", "commit", "--quiet", "--no-verify", "--message", "Initial commit");
        var before = await GitStateSnapshot.CaptureAsync(repository);

        switch (change)
        {
            case "staged-file":
                await File.WriteAllTextAsync(Path.Combine(repository.Root, "staged.txt"), "staged\n",
                    TestContext.Current.CancellationToken);
                await repository.RunGitAsync("add", "staged.txt");
                break;
            case "config":
                await repository.RunGitAsync("config", "core.autocrlf", "false");
                break;
            case "head":
                await repository.RunGitAsync("symbolic-ref", "HEAD", "refs/heads/other");
                break;
            default:
                await repository.RunGitAsync("branch", "other");
                break;
        }

        // Act
        var after = await GitStateSnapshot.CaptureAsync(repository);

        // Assert
        after.Should().NotBe(before);
    }
}
