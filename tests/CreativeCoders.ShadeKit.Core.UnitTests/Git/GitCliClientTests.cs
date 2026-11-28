using System.ComponentModel;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Git;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Git;

public class GitCliClientTests
{
    private const string MissingExecutable = "shade-kit-no-such-git";

    [Fact]
    [Trait("Requirement", "FR-5")]
    public async Task IsAvailableAsync_ExecutableMissing_ReturnsFalse()
    {
        // Arrange
        var sut = new GitCliClient(MissingExecutable);

        // Act
        var isAvailable = await sut.IsAvailableAsync(TestContext.Current.CancellationToken);

        // Assert
        isAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task GetWorkingTreeRootAsync_ExecutableMissing_ThrowsWin32Exception()
    {
        // Arrange
        var sut = new GitCliClient(MissingExecutable);

        // Act
        var act = () => sut.GetWorkingTreeRootAsync(".", TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<Win32Exception>();
    }

    [Fact]
    public async Task IsBareRepositoryAsync_ExecutableMissing_ThrowsWin32Exception()
    {
        // Arrange
        var sut = new GitCliClient(MissingExecutable);

        // Act
        var act = () => sut.IsBareRepositoryAsync(".", TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<Win32Exception>();
    }

    [Fact]
    public async Task IsInsideGitDirAsync_ExecutableMissing_ThrowsWin32Exception()
    {
        // Arrange
        var sut = new GitCliClient(MissingExecutable);

        // Act
        var act = () => sut.IsInsideGitDirAsync(".", TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<Win32Exception>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_NullOrWhiteSpaceExecutable_ThrowsArgumentException(string? gitExecutable)
    {
        // Act
        var act = () => new GitCliClient(gitExecutable!);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName(nameof(gitExecutable));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetWorkingTreeRootAsync_NullOrWhiteSpaceDirectory_ThrowsArgumentException(string? directory)
    {
        // Arrange
        var sut = new GitCliClient(MissingExecutable);

        // Act
        var act = () => sut.GetWorkingTreeRootAsync(directory!, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName(nameof(directory));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task IsBareRepositoryAsync_NullOrWhiteSpaceDirectory_ThrowsArgumentException(string? directory)
    {
        // Arrange
        var sut = new GitCliClient(MissingExecutable);

        // Act
        var act = () => sut.IsBareRepositoryAsync(directory!, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName(nameof(directory));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task IsInsideGitDirAsync_NullOrWhiteSpaceDirectory_ThrowsArgumentException(string? directory)
    {
        // Arrange
        var sut = new GitCliClient(MissingExecutable);

        // Act
        var act = () => sut.IsInsideGitDirAsync(directory!, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName(nameof(directory));
    }

    [Fact]
    public async Task IsAvailableAsync_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();
        var sut = new GitCliClient(MissingExecutable);

        // Act
        var act = () => sut.IsAvailableAsync(cancellationTokenSource.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task GetWorkingTreeRootAsync_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();
        var sut = new GitCliClient(MissingExecutable);

        // Act
        var act = () => sut.GetWorkingTreeRootAsync(".", cancellationTokenSource.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
