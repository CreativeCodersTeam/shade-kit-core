using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Templates;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Init;

public class InitServicePreconditionTests
{
    private const string CliVersion = "1.2.0+abc123";

    private static readonly string RepositoryRoot = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src");

    private static readonly string ExistingFile = MockUnixSupport.Path(@"C:\repo\README.md");

    [Fact]
    [Trait("Requirement", "AC-6")]
    public async Task InitializeAsync_GitUnavailable_FailsWithGitNotFoundAndWritesNothing()
    {
        // Arrange
        var git = FakeGit.Missing();
        var fileSystem = CreateRepositoryFileSystem();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new InitService(git, fileSystem, A.Fake<ITemplateSource>());

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
        var existingContent =
            await fileSystem.File.ReadAllTextAsync(ExistingFile, TestContext.Current.CancellationToken);
        existingContent.Should().Be("readme\n");
    }

    [Fact]
    [Trait("Requirement", "FR-1")]
    public async Task InitializeAsync_WorkTreeSubdirectory_SucceedsWithRootReportedByGit()
    {
        // Arrange
        var git = FakeGit.InWorkTree(RepositoryRoot);
        var fileSystem = CreateRepositoryFileSystem();
        var sut = new InitService(git, fileSystem, A.Fake<ITemplateSource>());

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert — the structure lands at the root reported by git, not in the start directory
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Root.Should().Be(RepositoryRoot);
        A.CallTo(() => git.GetWorkingTreeRootAsync(StartDirectory, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        fileSystem.Directory.Exists(Path.Combine(RepositoryRoot, ".shadekit")).Should().BeTrue();
        fileSystem.Directory.Exists(Path.Combine(StartDirectory, ".shadekit")).Should().BeFalse();
    }

    [Fact]
    public async Task InitializeAsync_GitQueryThrows_PropagatesExceptionAndWritesNothing()
    {
        // Arrange
        var git = FakeGit.InWorkTree(RepositoryRoot);
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._))
            .ThrowsAsync(new InvalidOperationException("git failed"));
        var fileSystem = CreateRepositoryFileSystem();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new InitService(git, fileSystem, A.Fake<ITemplateSource>());

        // Act
        var act = () => sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("git failed");
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Theory]
    [Trait("Requirement", "FR-2")]
    [Trait("Requirement", "FR-3")]
    [Trait("Requirement", "FR-4")]
    [InlineData(false, false, ShadeKitCodes.NotAGitRepo)]
    [InlineData(true, true, ShadeKitCodes.BareRepo)]
    [InlineData(false, true, ShadeKitCodes.InsideGitDir)]
    public async Task InitializeAsync_PreconditionFails_FailsWithLocatorErrorAndWritesNothing(bool isBare,
        bool isInsideGitDir, string expectedCode)
    {
        // Arrange
        var git = FakeGit.Create(isBare, isInsideGitDir, workingTreeRoot: null);
        var fileSystem = CreateRepositoryFileSystem();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new InitService(git, fileSystem, A.Fake<ITemplateSource>());

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(expectedCode);
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task InitializeAsync_NullRequest_ThrowsArgumentNullException()
    {
        // Arrange
        var git = A.Fake<IGitClient>();
        var sut = new InitService(git, CreateRepositoryFileSystem(), A.Fake<ITemplateSource>());

        // Act
        var act = () => sut.InitializeAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
        A.CallTo(git).MustNotHaveHappened();
    }

    private static MockFileSystem CreateRepositoryFileSystem()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        fileSystem.AddFile(ExistingFile, new MockFileData("readme\n"));

        return fileSystem;
    }
}
