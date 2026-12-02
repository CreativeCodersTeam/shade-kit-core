using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class InitializedRepositoryLocatorTests
{
    private static readonly string RepositoryRoot = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src");

    private static readonly string ShadeKitDirectory = MockUnixSupport.Path(@"C:\repo\.shadekit");

    private static readonly string ConfigFile = MockUnixSupport.Path(@"C:\repo\.shadekit\config.json");

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-1")]
    [InlineData("bare", ShadeKitCodes.BareRepo)]
    [InlineData("inside-git-dir", ShadeKitCodes.InsideGitDir)]
    [InlineData("no-repository", ShadeKitCodes.NotAGitRepo)]
    [InlineData("git-missing", ShadeKitCodes.GitNotFound)]
    public async Task LocateAsync_RepositoryCheckFails_ReturnsLocatorError(string scenario, string expectedCode)
    {
        // Arrange
        var git = scenario switch
        {
            "bare" => FakeGit.Create(isBare: true, isInsideGitDir: true, workingTreeRoot: null),
            "inside-git-dir" => FakeGit.Create(isBare: false, isInsideGitDir: true, workingTreeRoot: null),
            "no-repository" => FakeGit.Create(isBare: false, isInsideGitDir: false, workingTreeRoot: null),
            _ => FakeGit.Missing()
        };
        var sut = new InitializedRepositoryLocator(git, CreateInitializedFileSystem());

        // Act
        var result = await sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        result.Repository.Should().BeNull();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(expectedCode);
        result.Error.Message.Should().Contain(StartDirectory);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-2")]
    [InlineData("no-shadekit-directory")]
    [InlineData("no-config-file")]
    [InlineData("config-is-directory")]
    [InlineData("shadekit-is-file")]
    public async Task LocateAsync_ShadeKitFolderOrConfigMissing_ReturnsNotInitialized(string scenario)
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        switch (scenario)
        {
            case "no-config-file":
                fileSystem.AddDirectory(ShadeKitDirectory);
                break;
            case "config-is-directory":
                fileSystem.AddDirectory(ConfigFile);
                break;
            case "shadekit-is-file":
                fileSystem.AddFile(ShadeKitDirectory, new MockFileData("not a directory"));
                break;
        }

        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new InitializedRepositoryLocator(FakeGit.InWorkTree(RepositoryRoot), fileSystem);

        // Act
        var result = await sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        result.Repository.Should().BeNull();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(ShadeKitCodes.NotInitialized);
        result.Error.Message.Should().Contain("shade-kit init");
        result.Error.Message.Should().Contain(RepositoryRoot);
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:FR-2")]
    [InlineData("""{ "schemaVersion": 1 }""")]
    [InlineData("{ not json")]
    public async Task LocateAsync_ConfigFileExists_ReturnsRepositoryAtRootReportedByGit(string configContent)
    {
        // Arrange — only the existence of config.json is checked, not its content
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        fileSystem.AddFile(ConfigFile, new MockFileData(configContent));
        var git = FakeGit.InWorkTree(RepositoryRoot);
        var sut = new InitializedRepositoryLocator(git, fileSystem);

        // Act
        var result = await sut.LocateAsync(StartDirectory, TestContext.Current.CancellationToken);

        // Assert
        result.Error.Should().BeNull();
        result.Repository.Should().NotBeNull();
        result.Repository.Root.Should().Be(RepositoryRoot);
        result.Repository.Files.Root.Should().Be(RepositoryRoot);
        result.Repository.Files.FileExists(".shadekit/config.json").Should().BeTrue();
        A.CallTo(() => git.GetWorkingTreeRootAsync(StartDirectory, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task LocateAsync_NullStartDirectory_ThrowsArgumentNullException()
    {
        // Arrange
        var git = A.Fake<IGitClient>();
        var sut = new InitializedRepositoryLocator(git, CreateInitializedFileSystem());

        // Act
        var act = () => sut.LocateAsync(null!, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
        A.CallTo(git).MustNotHaveHappened();
    }

    private static MockFileSystem CreateInitializedFileSystem()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        fileSystem.AddFile(ConfigFile, new MockFileData("""{ "schemaVersion": 1 }"""));

        return fileSystem;
    }
}
