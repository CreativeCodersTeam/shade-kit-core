using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Templates;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Init;

public class InitServiceIoErrorTests
{
    private const string CliVersion = "1.2.0+abc123";

    private const string AgentsMdPath = "AGENTS.md";

    private const string ClaudeMdPath = "CLAUDE.md";

    private static readonly string RepositoryRoot = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src\app");

    private static readonly EmbeddedTemplateSource Templates = new EmbeddedTemplateSource();

    // The paths that init writes on a fresh root, in write order.
    private static readonly string[] WritePaths =
    [
        ".shadekit/config.json",
        ".shadekit/.gitignore",
        .. Templates.GetTemplates().Select(template => ".shadekit/templates/" + template.RelativePath),
        ".shadekit/features/.gitkeep",
        ".shadekit/discussions/.gitkeep",
        AgentsMdPath,
        ClaudeMdPath
    ];

    public static TheoryData<int> FailingWriteNumbers => [1, 5, WritePaths.Length];

    [Fact]
    [Trait("Requirement", "FR-24")]
    public async Task InitializeAsync_WriteFails_StopsAtFailingPathWithIoError()
    {
        // Arrange
        const int failingWriteNumber = 3;
        var mockFileSystem = CreateFreshRoot();
        var sut = new InitService(FakeGit.InWorkTree(RepositoryRoot), FaultyFileSystem.FailOnWrite(mockFileSystem, failingWriteNumber),
            Templates);

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        var failingPath = WritePaths[failingWriteNumber - 1];
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            $"{FaultyFileSystem.FailureMessage} ({failingPath})"));
        envelope.Warnings.Should().BeEmpty();
        WritePaths.Take(failingWriteNumber - 1).Should()
            .AllSatisfy(path => mockFileSystem.File.Exists(FullPath(path)).Should().BeTrue(path));
        WritePaths.Skip(failingWriteNumber - 1).Should()
            .AllSatisfy(path => mockFileSystem.File.Exists(FullPath(path)).Should().BeFalse(path));
    }

    [Theory]
    [Trait("Requirement", "AC-15")]
    [MemberData(nameof(FailingWriteNumbers))]
    public async Task InitializeAsync_NthWriteFailsThenRerun_KeepsWrittenFilesAndCreatesRest(int failingWriteNumber)
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        var git = FakeGit.InWorkTree(RepositoryRoot);
        var faultySut = new InitService(git, FaultyFileSystem.FailOnWrite(mockFileSystem, failingWriteNumber),
            Templates);
        var request = new InitRequest(StartDirectory, CliVersion);

        // Act
        var failedEnvelope = await faultySut.InitializeAsync(request, TestContext.Current.CancellationToken);
        var contentsAfterFailure = WritePaths.Take(failingWriteNumber - 1)
            .ToDictionary(path => path, path => mockFileSystem.File.ReadAllBytes(FullPath(path)));
        var rerunEnvelope = await new InitService(git, mockFileSystem, Templates)
            .InitializeAsync(request, TestContext.Current.CancellationToken);

        // Assert
        var failingPath = WritePaths[failingWriteNumber - 1];
        failedEnvelope.Data.Should().BeNull();
        failedEnvelope.Error.Should().NotBeNull();
        failedEnvelope.Error.Code.Should().Be(ShadeKitCodes.IoError);
        failedEnvelope.Error.Message.Should().EndWith($"({failingPath})");

        rerunEnvelope.Ok.Should().BeTrue();
        rerunEnvelope.Data.Should().NotBeNull();
        rerunEnvelope.Data.Entries.Select(entry => entry.Path).Should().Equal(WritePaths);
        rerunEnvelope.Data.Entries.Take(failingWriteNumber - 1).Should().AllSatisfy(entry =>
        {
            entry.Result.Should().BeOneOf([EntryResult.Skipped, EntryResult.Unchanged], entry.Path);
            mockFileSystem.File.ReadAllBytes(FullPath(entry.Path)).Should().Equal(contentsAfterFailure[entry.Path],
                entry.Path);
        });
        rerunEnvelope.Data.Entries.Skip(failingWriteNumber - 1).Should().AllSatisfy(entry =>
        {
            entry.Result.Should().Be(EntryResult.Created, entry.Path);
            mockFileSystem.File.Exists(FullPath(entry.Path)).Should().BeTrue(entry.Path);
        });
    }

    [Fact]
    public async Task InitializeAsync_AgentsMdNotReadable_FailsWithIoError()
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        mockFileSystem.AddFile(FullPath(AgentsMdPath), new MockFileData("# Project\n"u8.ToArray()));
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(FullPath(AgentsMdPath)))
            .Throws(new UnauthorizedAccessException("Access denied."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new InitService(FakeGit.InWorkTree(RepositoryRoot), fileSystem, Templates);

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError, $"Access denied. ({AgentsMdPath})"));
        (await mockFileSystem.File.ReadAllBytesAsync(FullPath(AgentsMdPath), TestContext.Current.CancellationToken))
            .Should().Equal("# Project\n"u8.ToArray());
        mockFileSystem.File.Exists(FullPath(".shadekit/config.json")).Should().BeTrue();
        mockFileSystem.File.Exists(FullPath(ClaudeMdPath)).Should().BeFalse();
    }

    [Fact]
    public async Task InitializeAsync_AgentsMdNotWritable_FailsWithIoErrorAndLeavesFileUntouched()
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        var existingContent = "# Project\n"u8.ToArray();
        // MockFileSystem denies writes to a read-only file. FaultyFileSystem cannot serve this case: the update writes
        // through IFile.WriteAllBytes(string, ReadOnlySpan<byte>), which a FakeItEasy proxy cannot intercept.
        mockFileSystem.AddFile(FullPath(AgentsMdPath),
            new MockFileData(existingContent) { Attributes = FileAttributes.ReadOnly });
        var sut = new InitService(FakeGit.InWorkTree(RepositoryRoot), mockFileSystem, Templates);

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.IoError);
        envelope.Error.Message.Should().EndWith($" ({AgentsMdPath})");
        (await mockFileSystem.File.ReadAllBytesAsync(FullPath(AgentsMdPath), TestContext.Current.CancellationToken))
            .Should().Equal(existingContent);
        mockFileSystem.File.Exists(FullPath(ClaudeMdPath)).Should().BeFalse();
    }

    [Fact]
    public async Task InitializeAsync_WriteFailsAfterWarning_KeepsWarningCollectedBefore()
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        mockFileSystem.AddFile(FullPath(AgentsMdPath), new MockFileData("# Project\n<!-- shade-kit:begin -->\n"u8.ToArray()));
        // AGENTS.md is left untouched because of its malformed markers, so CLAUDE.md takes its write number.
        var claudeMdWriteNumber = WritePaths.Length - 1;
        var sut = new InitService(FakeGit.InWorkTree(RepositoryRoot),
            FaultyFileSystem.FailOnWrite(mockFileSystem, claudeMdWriteNumber), Templates);

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            $"{FaultyFileSystem.FailureMessage} ({ClaudeMdPath})"));
        envelope.Warnings.Should().ContainSingle()
            .Which.Code.Should().Be(ShadeKitCodes.ManagedSectionMalformed);
    }

    [Fact]
    public async Task InitializeAsync_StructureDirectoryBlockedByFile_FailsWithIoErrorAtFirstFileBelowIt()
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        mockFileSystem.AddFile(FullPath(".shadekit"), new MockFileData("not a directory\n"u8.ToArray()));
        var sut = new InitService(FakeGit.InWorkTree(RepositoryRoot), mockFileSystem, Templates);

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeNull();
        envelope.Error.Should().NotBeNull();
        envelope.Error.Code.Should().Be(ShadeKitCodes.IoError);
        envelope.Error.Message.Should().EndWith($" ({WritePaths[0]})");
        mockFileSystem.File.Exists(FullPath(AgentsMdPath)).Should().BeFalse();
    }

    [Fact]
    public async Task InitializeAsync_StructureAccessDenied_FailsWithIoError()
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.Open(FullPath(WritePaths[1]), A<FileMode>._, A<FileAccess>._, A<FileShare>._))
            .Throws(new UnauthorizedAccessException("Access denied."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new InitService(FakeGit.InWorkTree(RepositoryRoot), fileSystem, Templates);

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError, $"Access denied. ({WritePaths[1]})"));
        mockFileSystem.File.Exists(FullPath(WritePaths[0])).Should().BeTrue();
        mockFileSystem.File.Exists(FullPath(WritePaths[2])).Should().BeFalse();
    }

    [Fact]
    public async Task InitializeAsync_ClaudeMdNotReadable_FailsWithIoErrorNamingClaudeMd()
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        mockFileSystem.AddFile(FullPath(ClaudeMdPath), new MockFileData("# Claude\n"u8.ToArray()));
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.ReadAllBytes(FullPath(ClaudeMdPath))).Throws(new IOException("Read failed."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new InitService(FakeGit.InWorkTree(RepositoryRoot), fileSystem, Templates);

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError, $"Read failed. ({ClaudeMdPath})"));
        mockFileSystem.File.Exists(FullPath(AgentsMdPath)).Should().BeTrue();
    }

    [Fact]
    [Trait("Requirement", "FR-24")]
    public async Task InitializeAsync_AgentsMdInvalidUtf8_FailsWithIoErrorAndLeavesFileUntouched()
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        byte[] existingContent = [0x23, 0xFF, 0x0A];
        mockFileSystem.AddFile(FullPath(AgentsMdPath), new MockFileData(existingContent));
        var sut = new InitService(FakeGit.InWorkTree(RepositoryRoot), mockFileSystem, Templates);

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            $"{AgentsMdPath} is not valid UTF-8, so its managed section cannot be updated. ({AgentsMdPath})"));
        (await mockFileSystem.File.ReadAllBytesAsync(FullPath(AgentsMdPath), TestContext.Current.CancellationToken))
            .Should().Equal(existingContent);
        mockFileSystem.File.Exists(FullPath(ClaudeMdPath)).Should().BeFalse();
    }

    [Theory]
    [Trait("Requirement", "FR-24")]
    [Trait("Requirement", "FR-10")]
    [InlineData(".shadekit/config.json")]
    [InlineData(AgentsMdPath)]
    [InlineData(ClaudeMdPath)]
    public async Task InitializeAsync_ContentWriteFailsAfterCreate_RemovesIncompleteFileAndRerunCreatesIt(
        string failingPath)
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        var git = FakeGit.InWorkTree(RepositoryRoot);
        var faultySut = new InitService(git, FaultyFileSystem.FailOnContentWrite(mockFileSystem, FullPath(failingPath)),
            Templates);
        var request = new InitRequest(StartDirectory, CliVersion);

        // Act
        var failedEnvelope = await faultySut.InitializeAsync(request, TestContext.Current.CancellationToken);
        var existsAfterFailure = mockFileSystem.File.Exists(FullPath(failingPath));
        var rerunEnvelope = await new InitService(git, mockFileSystem, Templates)
            .InitializeAsync(request, TestContext.Current.CancellationToken);

        // Assert
        failedEnvelope.Data.Should().BeNull();
        failedEnvelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            $"{FaultyFileSystem.FailureMessage} ({failingPath})"));
        existsAfterFailure.Should().BeFalse();

        rerunEnvelope.Ok.Should().BeTrue();
        rerunEnvelope.Data.Should().NotBeNull();
        rerunEnvelope.Data.Entries.Should().ContainSingle(entry => entry.Path == failingPath)
            .Which.Result.Should().Be(EntryResult.Created);
        (await mockFileSystem.File.ReadAllBytesAsync(FullPath(failingPath), TestContext.Current.CancellationToken))
            .Should().NotBeEmpty();
    }

    [Fact]
    [Trait("Requirement", "FR-24")]
    public async Task InitializeAsync_ContentWriteAndCleanupFail_ReportsWriteError()
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        var failingPath = WritePaths[0];
        var sut = new InitService(FakeGit.InWorkTree(RepositoryRoot),
            FaultyFileSystem.FailOnContentWrite(mockFileSystem, FullPath(failingPath), deleteFails: true), Templates);

        // Act
        var envelope = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeNull();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            $"{FaultyFileSystem.FailureMessage} ({failingPath})"));
        mockFileSystem.File.Exists(FullPath(WritePaths[1])).Should().BeFalse();
    }

    [Fact]
    public async Task InitializeAsync_NonIoExceptionDuringWrite_IsNotMapped()
    {
        // Arrange
        var mockFileSystem = CreateFreshRoot();
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.Open(A<string>._, A<FileMode>._, A<FileAccess>._, A<FileShare>._))
            .Throws(new InvalidOperationException("Unexpected."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = new InitService(FakeGit.InWorkTree(RepositoryRoot), fileSystem, Templates);

        // Act
        var act = () => sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Unexpected.");
    }

    private static MockFileSystem CreateFreshRoot()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);

        return fileSystem;
    }

    private static string FullPath(string relativePath)
    {
        return ShadeKitPaths.Resolve(RepositoryRoot, relativePath);
    }
}
