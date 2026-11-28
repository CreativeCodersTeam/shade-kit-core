using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Templates;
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
        var git = A.Fake<IGitClient>();
        A.CallTo(() => git.IsAvailableAsync(A<CancellationToken>._)).Returns(false);
        var fileSystem = CreateRepositoryFileSystem();
        var pathsBefore = fileSystem.AllPaths.ToList();
        var sut = new InitService(git, fileSystem, A.Fake<ITemplateSource>());

        // Act
        var outcome = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        outcome.Ok.Should().BeFalse();
        outcome.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
        outcome.Data.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
        fileSystem.AllPaths.Should().BeEquivalentTo(pathsBefore);
        var existingContent =
            await fileSystem.File.ReadAllTextAsync(ExistingFile, TestContext.Current.CancellationToken);
        existingContent.Should().Be("readme\n");
    }

    [Fact]
    [Trait("Requirement", "FR-1")]
    public async Task InitializeAsync_WorkTreeSubdirectory_SucceedsWithRootReportedByGit()
    {
        // Arrange
        var git = CreateGitInWorkTree(RepositoryRoot);
        var fileSystem = CreateRepositoryFileSystem();
        var sut = new InitService(git, fileSystem, A.Fake<ITemplateSource>());

        // Act
        var outcome = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert — the structure lands at the root reported by git, not in the start directory
        outcome.Ok.Should().BeTrue();
        outcome.ExitCode.Should().Be(ShadeKitExitCodes.Success);
        outcome.Error.Should().BeNull();
        outcome.Warnings.Should().BeEmpty();
        outcome.Data.Should().NotBeNull();
        outcome.Data.Root.Should().Be(RepositoryRoot);
        A.CallTo(() => git.GetWorkingTreeRootAsync(StartDirectory, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        fileSystem.Directory.Exists(Path.Combine(RepositoryRoot, ".shadekit")).Should().BeTrue();
        fileSystem.Directory.Exists(Path.Combine(StartDirectory, ".shadekit")).Should().BeFalse();
    }

    [Fact]
    public async Task InitializeAsync_GitQueryThrows_PropagatesExceptionAndWritesNothing()
    {
        // Arrange
        var git = CreateGitInWorkTree(RepositoryRoot);
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._))
            .ThrowsAsync(new InvalidOperationException("git failed"));
        var fileSystem = CreateRepositoryFileSystem();
        var pathsBefore = fileSystem.AllPaths.ToList();
        var sut = new InitService(git, fileSystem, A.Fake<ITemplateSource>());

        // Act
        var act = () => sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("git failed");
        fileSystem.AllPaths.Should().BeEquivalentTo(pathsBefore);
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
        var git = A.Fake<IGitClient>();
        A.CallTo(() => git.IsAvailableAsync(A<CancellationToken>._)).Returns(true);
        A.CallTo(() => git.IsBareRepositoryAsync(A<string>._, A<CancellationToken>._)).Returns(isBare);
        A.CallTo(() => git.IsInsideGitDirAsync(A<string>._, A<CancellationToken>._)).Returns(isInsideGitDir);
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._)).Returns((string?)null);
        var fileSystem = CreateRepositoryFileSystem();
        var pathsBefore = fileSystem.AllPaths.ToList();
        var sut = new InitService(git, fileSystem, A.Fake<ITemplateSource>());

        // Act
        var outcome = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        outcome.Ok.Should().BeFalse();
        outcome.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
        outcome.Data.Should().BeNull();
        outcome.Error.Should().NotBeNull();
        outcome.Error.Code.Should().Be(expectedCode);
        fileSystem.AllPaths.Should().BeEquivalentTo(pathsBefore);
    }

    [Fact]
    public async Task ToEnvelope_SuccessfulOutcome_ReturnsSuccessEnvelopeWithData()
    {
        // Arrange
        var sut = new InitService(CreateGitInWorkTree(RepositoryRoot), CreateRepositoryFileSystem(),
            A.Fake<ITemplateSource>());
        var outcome = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Act
        var envelope = outcome.ToEnvelope();

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().BeSameAs(outcome.Data);
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().BeNull();
    }

    [Fact]
    public void ToEnvelope_FailedOutcome_ReturnsFailureEnvelopeWithError()
    {
        // Arrange
        var error = new ShadeKitError(ShadeKitCodes.GitNotFound, "git cannot be started");
        var outcome = new InitOutcome(null, [], error);

        // Act
        var envelope = outcome.ToEnvelope();

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().BeSameAs(error);
    }

    [Fact]
    public void ToEnvelope_OutcomeWithWarnings_CarriesWarningsIntoEnvelope()
    {
        // Arrange
        IReadOnlyList<ShadeKitWarning> warnings =
            [new ShadeKitWarning(ShadeKitCodes.ManagedSectionMalformed, "AGENTS.md")];
        var success = new InitOutcome(new InitData(RepositoryRoot, []), warnings, null);
        var failure = new InitOutcome(null, warnings, new ShadeKitError(ShadeKitCodes.IoError, "disk full"));

        // Act
        var successEnvelope = success.ToEnvelope();
        var failureEnvelope = failure.ToEnvelope();

        // Assert
        successEnvelope.Warnings.Should().Equal(warnings);
        failureEnvelope.Warnings.Should().Equal(warnings);
    }

    [Fact]
    public void ToEnvelope_OutcomeWithoutDataAndError_ThrowsInvalidOperationException()
    {
        // Arrange
        var outcome = new InitOutcome(null, [], null);

        // Act
        var act = () => outcome.ToEnvelope();

        // Assert
        act.Should().Throw<InvalidOperationException>();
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

    private static IGitClient CreateGitInWorkTree(string root)
    {
        var git = A.Fake<IGitClient>();
        A.CallTo(() => git.IsAvailableAsync(A<CancellationToken>._)).Returns(true);
        A.CallTo(() => git.IsBareRepositoryAsync(A<string>._, A<CancellationToken>._)).Returns(false);
        A.CallTo(() => git.IsInsideGitDirAsync(A<string>._, A<CancellationToken>._)).Returns(false);
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._)).Returns(root);

        return git;
    }
}
