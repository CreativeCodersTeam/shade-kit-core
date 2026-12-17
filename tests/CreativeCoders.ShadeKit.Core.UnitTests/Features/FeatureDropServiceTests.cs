using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Features;

public class FeatureDropServiceTests
{
    private const string PointerFile = ".shadekit/features/current-feature.json";

    private const string FeatureFolder = ".shadekit/features/a-1";

    private const string PointerToA1 = """{ "schemaVersion": 1, "id": "a-1" }""";

    private const string PointerToB2 = """{ "schemaVersion": 1, "id": "b-2" }""";

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src");

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-8")]
    public async Task DropAsync_Confirmed_DeletesFolderAndKeepsOtherFeatures()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        fileSystem.AddFile(FullPath($"{FeatureFolder}/reviews/review-1.md"), new MockFileData("Review"));
        var expected = FileSystemSnapshot.Capture(fileSystem)
            .Where(entry => !entry.Key.StartsWith(FullPath(FeatureFolder), StringComparison.Ordinal))
            .ToDictionary(StringComparer.Ordinal);
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(expected);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-13")]
    public async Task DropAsync_Confirmed_ReturnsFeatureAndDeletedFiles()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        fileSystem.AddFile(FullPath($"{FeatureFolder}/reviews/review-1.md"), new MockFileData("Review"));
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data.Should().BeEquivalentTo(new FeatureDropData("a-1", "Title of a-1", "new", FeatureFolder,
            [
                $"{FeatureFolder}/feature.json",
                $"{FeatureFolder}/request.md",
                $"{FeatureFolder}/reviews/review-1.md"
            ], PointerRemoved: false), options => options.WithStrictOrdering());
    }

    [Theory]
    [Trait("Requirement", "cli-feature-drop:FR-2")]
    [InlineData("new")]
    [InlineData("spec")]
    [InlineData("implement")]
    [InlineData("done")]
    public async Task DropAsync_AnyPhase_DeletesFolder(string phase)
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1", phase);
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Phase.Should().Be(phase);
        fileSystem.Directory.Exists(FullPath(FeatureFolder)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-2")]
    public async Task DropAsync_InvalidFeatureFolder_DeletesFolderWithoutTitleAndPhase()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteRaw(fileSystem, Root, "a-1", "{ broken");
        FeatureFolders.WritePointer(fileSystem, Root, PointerToA1);
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().BeEquivalentTo(new FeatureDropData("a-1", Title: null, Phase: null, FeatureFolder,
            [$"{FeatureFolder}/feature.json"], PointerRemoved: true));
        envelope.Warnings.Should().BeEmpty("a folder that is not a valid feature was never the current feature");
        fileSystem.Directory.Exists(FullPath(FeatureFolder)).Should().BeFalse();
        fileSystem.FileExists(FullPath(PointerFile)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-11")]
    public async Task DropAsync_FolderWithoutFeatureJson_DeletesFolder()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        fileSystem.AddDirectory(FullPath($"{FeatureFolder}/reviews"));
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Files.Should().BeEmpty();
        fileSystem.Directory.Exists(FullPath(FeatureFolder)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-6")]
    [Trait("Requirement", "cli-feature-drop:FR-7")]
    public async Task DropAsync_NotConfirmedAndPromptNotAllowed_FailsWithoutAsking()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var prompt = PromptAnswering(true);
        var sut = CreateSut(fileSystem, prompt);

        // Act
        var envelope = await sut.DropAsync(
            new FeatureDropRequest(StartDirectory, "a-1", Confirmed: false, AllowPrompt: false),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.ConfirmationRequired,
            "The feature 'a-1' (\"Title of a-1\", phase new) would be dropped, which deletes .shadekit/features/a-1 " +
            "(2 files). Files that are not committed to git cannot be restored. Nothing was deleted: confirm with " +
            "--yes."));
        A.CallTo(prompt).MustNotHaveHappened();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-6")]
    public async Task DropAsync_PromptDeclined_FailsWithConfirmationRequired()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        FeatureFolders.WritePointer(fileSystem, Root, PointerToA1);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = CreateSut(fileSystem, PromptAnswering(false));

        // Act
        var envelope = await sut.DropAsync(WithPrompt("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error!.Code.Should().Be(ShadeKitCodes.ConfirmationRequired);
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-4")]
    [Trait("Requirement", "cli-feature-drop:FR-7")]
    public async Task DropAsync_PromptAccepted_DeletesFolder()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        FeatureFolders.WritePointer(fileSystem, Root, PointerToA1);
        var prompt = PromptAnswering(true);
        var sut = CreateSut(fileSystem, prompt);

        // Act
        var envelope = await sut.DropAsync(WithPrompt("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        fileSystem.Directory.Exists(FullPath(FeatureFolder)).Should().BeFalse();
        A.CallTo(() => prompt.ConfirmAsync(
            "The feature 'a-1' (\"Title of a-1\", phase new), the current feature, would be dropped, which deletes " +
            ".shadekit/features/a-1 (2 files). Files that are not committed to git cannot be restored. Drop it?",
            A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-7")]
    public async Task DropAsync_InvalidFeatureNotConfirmed_MessageSaysFolderHoldsNoValidFeature()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteRaw(fileSystem, Root, "a-1", "{ broken");
        var sut = CreateSut(fileSystem, PromptAnswering(false));

        // Act
        var envelope = await sut.DropAsync(WithPrompt("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Error!.Message.Should().StartWith(
            "The feature 'a-1' (no valid feature.json) would be dropped, which deletes .shadekit/features/a-1 " +
            "(1 file).");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-9")]
    [Trait("Requirement", "cli-feature-drop:FR-16")]
    public async Task DropAsync_PointerAndFilesChangeDuringQuestion_UsesStateAfterAnswer()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        FeatureFolders.WritePointer(fileSystem, Root, PointerToA1);
        var prompt = PromptAnswering(true, () =>
        {
            FeatureFolders.WritePointer(fileSystem, Root, PointerToB2);
            fileSystem.AddFile(FullPath($"{FeatureFolder}/spec.md"), new MockFileData("Spec"));
        });
        var sut = CreateSut(fileSystem, prompt);

        // Act
        var envelope = await sut.DropAsync(WithPrompt("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.PointerRemoved.Should().BeFalse();
        envelope.Data.Files.Should().Contain($"{FeatureFolder}/spec.md");
        envelope.Warnings.Should().BeEmpty("b-2 is the current feature when a-1 is deleted");
        fileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(PointerToB2);
        fileSystem.Directory.Exists(FullPath(FeatureFolder)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-16")]
    public async Task DropAsync_FolderDisappearsDuringQuestion_FailsWithFeatureNotFound()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        var prompt = PromptAnswering(true, () => fileSystem.Directory.Delete(FullPath(FeatureFolder), true));
        var sut = CreateSut(fileSystem, prompt);

        // Act
        var envelope = await sut.DropAsync(WithPrompt("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error!.Code.Should().Be(ShadeKitCodes.FeatureNotFound);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-7")]
    public async Task DropAsync_ControlCharactersInTitle_AsksWithoutThem()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteRaw(fileSystem, Root, "a-1", """
                                                         {
                                                           "schemaVersion": 1, "id": "a-1", "profile": "feature",
                                                           "title": "Evil\u001b[2J\r\n\u009btitle", "phase": "new\u0007",
                                                           "createdAt": "2026-11-29T14:15:00+01:00"
                                                         }
                                                         """);
        var prompt = PromptAnswering(false);
        var sut = CreateSut(fileSystem, prompt);

        // Act
        var envelope = await sut.DropAsync(WithPrompt("a-1"), TestContext.Current.CancellationToken);

        // Assert
        A.CallTo(() => prompt.ConfirmAsync(
                A<string>.That.Matches(question => question.Contains("(\"Evil [2J   title\", phase new )")
                                                   && !question.Any(char.IsControl)),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        envelope.Error!.Message.Any(char.IsControl).Should().BeFalse();
    }

    [Theory]
    [Trait("Requirement", "cli-feature-drop:FR-7")]
    [InlineData(0x061C)]
    [InlineData(0x200E)]
    [InlineData(0x200F)]
    [InlineData(0x2028)]
    [InlineData(0x2029)]
    [InlineData(0x202A)]
    [InlineData(0x202E)]
    [InlineData(0x2066)]
    [InlineData(0x2069)]
    public async Task DropAsync_DirectionOrSeparatorCharacterInTitle_AsksWithoutIt(int codePoint)
    {
        // Arrange — the code point is a number, so no test name or source line contains the invisible character
        var character = (char)codePoint;
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteRaw(fileSystem, Root, "a-1", $$"""
                                                           {
                                                             "schemaVersion": 1, "id": "a-1", "profile": "feature",
                                                             "title": "Say{{character}}hi", "phase": "new",
                                                             "createdAt": "2026-11-29T14:15:00+01:00"
                                                           }
                                                           """);
        var prompt = PromptAnswering(false);
        var sut = CreateSut(fileSystem, prompt);

        // Act
        await sut.DropAsync(WithPrompt("a-1"), TestContext.Current.CancellationToken);

        // Assert
        A.CallTo(() => prompt.ConfirmAsync(
                A<string>.That.Matches(question => question.Contains("(\"Say hi\", phase new)")),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-4")]
    public async Task DropAsync_Confirmed_NeverAsks()
    {
        // Arrange
        var prompt = PromptAnswering(false);
        var sut = CreateSut(CreateRepositoryWithFeatures(), prompt);

        // Act
        var envelope = await sut.DropAsync(
            new FeatureDropRequest(StartDirectory, "a-1", Confirmed: true, AllowPrompt: true),
            TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        A.CallTo(prompt).MustNotHaveHappened();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-9")]
    [Trait("Requirement", "cli-feature-drop:FR-10")]
    public async Task DropAsync_PointerNamesFeature_DeletesPointerAndWarns()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        FeatureFolders.WritePointer(fileSystem, Root, PointerToA1);
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.PointerRemoved.Should().BeTrue();
        envelope.Warnings.Should().Equal(new ShadeKitWarning(ShadeKitCodes.CurrentFeatureDropped,
            "The dropped feature 'a-1' was the current feature."));
        fileSystem.FileExists(FullPath(PointerFile)).Should().BeFalse();
    }

    [Theory]
    [Trait("Requirement", "cli-feature-drop:FR-9")]
    [InlineData(PointerToB2)]
    [InlineData("""{ "schemaVersion": 1, "id": "gh-999-missing" }""")]
    [InlineData("""{ "schemaVersion": 2, "id": "a-1" }""")]
    [InlineData("{ broken")]
    public async Task DropAsync_PointerDoesNotNameFeature_KeepsPointerUnchanged(string pointerContent)
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        FeatureFolders.WritePointer(fileSystem, Root, pointerContent);
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.PointerRemoved.Should().BeFalse();
        envelope.Warnings.Should().BeEmpty();
        fileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(pointerContent);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-10")]
    public async Task DropAsync_BranchNamesFeature_WarnsCurrentFeatureDropped()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        FeatureFolders.WritePointer(fileSystem, Root, PointerToB2);
        var sut = CreateSut(fileSystem, git: FakeGit.InWorkTree(Root, "feature/a-1"));

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.PointerRemoved.Should().BeFalse();
        envelope.Warnings.Should().Equal(new ShadeKitWarning(ShadeKitCodes.CurrentFeatureDropped,
            "The dropped feature 'a-1' was the current feature. The current branch still names it; SHADE Kit does " +
            "not delete branches."));
        fileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(PointerToB2);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-9")]
    public async Task DropAsync_BranchNamesOtherFeature_DeletesPointerWithoutWarning()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        FeatureFolders.WritePointer(fileSystem, Root, PointerToA1);
        var sut = CreateSut(fileSystem, git: FakeGit.InWorkTree(Root, "feature/b-2"));

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Data!.PointerRemoved.Should().BeTrue();
        envelope.Warnings.Should().BeEmpty("the branch makes b-2 the current feature");
        fileSystem.FileExists(FullPath(PointerFile)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-12")]
    [Trait("Requirement", "cli-feature-drop:FR-14")]
    public async Task DropAsync_PointerCannotBeDeleted_SucceedsWithStalePointer()
    {
        // Arrange
        var mockFileSystem = CreateRepositoryWithFeatures();
        FeatureFolders.WritePointer(mockFileSystem, Root, PointerToA1);
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.Delete(FullPath(PointerFile))).Throws(new UnauthorizedAccessException("Access denied."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data!.PointerRemoved.Should().BeFalse();
        envelope.Warnings.Should().Equal(
            new ShadeKitWarning(ShadeKitCodes.CurrentFeatureDropped,
                "The dropped feature 'a-1' was the current feature."),
            new ShadeKitWarning(ShadeKitCodes.StalePointer,
                $"{PointerFile} still names the dropped feature 'a-1', because it cannot be deleted: Access denied. " +
                $"({PointerFile})"));
        mockFileSystem.Directory.Exists(FullPath(FeatureFolder)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-11")]
    public async Task DropAsync_FolderCannotBeDeleted_FailsWithIoErrorAndKeepsPointer()
    {
        // Arrange
        var mockFileSystem = CreateRepositoryWithFeatures();
        FeatureFolders.WritePointer(mockFileSystem, Root, PointerToA1);
        var directory = A.Fake<IDirectory>(options => options.Wrapping(mockFileSystem.Directory));
        A.CallTo(() => directory.Delete(FullPath(FeatureFolder), true)).Throws(new IOException("File in use."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.Directory).Returns(directory);
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError, $"File in use. ({FeatureFolder})"));
        mockFileSystem.GetFile(FullPath(PointerFile)).TextContents.Should().Be(PointerToA1);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-8")]
    public async Task DropAsync_FolderIsLinkOutsideRoot_FailsWithIoErrorAndKeepsTarget()
    {
        // Arrange
        var fileSystem = CreateInitializedRoot();
        fileSystem.AddDirectory(FullPath(".shadekit/features"));
        var target = MockUnixSupport.Path(@"C:\outside");
        var targetFile = Path.Combine(target, "keep.txt");
        fileSystem.AddFile(targetFile, new MockFileData("keep"));
        fileSystem.Directory.CreateSymbolicLink(FullPath(FeatureFolder), target);
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error!.Code.Should().Be(ShadeKitCodes.IoError);
        fileSystem.FileExists(targetFile).Should().BeTrue();
    }

    [Theory]
    [Trait("Requirement", "cli-feature-drop:FR-1")]
    [InlineData("../x")]
    [InlineData("..")]
    [InlineData("A-1")]
    [InlineData("a/1")]
    [InlineData("a-1\n")]
    [InlineData("")]
    [InlineData(" ")]
    public async Task DropAsync_InvalidId_FailsWithUsageErrorWithoutTouchingFiles(string id)
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed(id), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.UsageError,
            $"The feature ID '{id}' is not valid: use lower-case letters a-z and digits 0-9 in words separated by " +
            "single hyphens."));
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-2")]
    [Trait("Requirement", "cli-feature-drop:FR-3")]
    public async Task DropAsync_UnknownId_FailsWithFeatureNotFoundWithoutAsking()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var prompt = PromptAnswering(true);
        var sut = CreateSut(fileSystem, prompt);

        // Act
        var envelope = await sut.DropAsync(WithPrompt("unknown-id"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error.Should().Be(new ShadeKitError(ShadeKitCodes.FeatureNotFound,
            "The feature 'unknown-id' does not exist in .shadekit/features/unknown-id."));
        A.CallTo(prompt).MustNotHaveHappened();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-1")]
    public async Task DropAsync_NotInitialized_FailsWithNotInitialized()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        var sut = CreateSut(fileSystem);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error!.Code.Should().Be(ShadeKitCodes.NotInitialized);
        fileSystem.Directory.Exists(FullPath(FeatureFolder)).Should().BeTrue();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-3")]
    public async Task DropAsync_GitNotFoundWhileReadingBranch_FailsWithoutDeleting()
    {
        // Arrange
        var fileSystem = CreateRepositoryWithFeatures();
        var before = FileSystemSnapshot.Capture(fileSystem);
        var git = FakeGit.InWorkTree(Root);
        A.CallTo(() => git.GetCurrentBranchAsync(A<string>._, A<CancellationToken>._))
            .Throws(new GitNotFoundException("git cannot be started"));
        var sut = CreateSut(fileSystem, git: git);

        // Act
        var envelope = await sut.DropAsync(Confirmed("a-1"), TestContext.Current.CancellationToken);

        // Assert
        envelope.Ok.Should().BeFalse();
        envelope.Error!.Code.Should().Be(ShadeKitCodes.GitNotFound);
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task DropAsync_NullRequestOrStartDirectory_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateSut(CreateInitializedRoot());

        // Act
        var nullRequest = () => sut.DropAsync(null!, TestContext.Current.CancellationToken);
        var nullDirectory = () => sut.DropAsync(
            new FeatureDropRequest(null!, "a-1", Confirmed: true, AllowPrompt: false),
            TestContext.Current.CancellationToken);

        // Assert
        await nullRequest.Should().ThrowAsync<ArgumentNullException>();
        await nullDirectory.Should().ThrowAsync<ArgumentNullException>();
    }

    private static FeatureDropRequest Confirmed(string id)
    {
        return new FeatureDropRequest(StartDirectory, id, Confirmed: true, AllowPrompt: false);
    }

    private static FeatureDropRequest WithPrompt(string id)
    {
        return new FeatureDropRequest(StartDirectory, id, Confirmed: false, AllowPrompt: true);
    }

    private static FeatureDropService CreateSut(IFileSystem fileSystem, IConfirmationPrompt? prompt = null,
        IGitClient? git = null)
    {
        return new FeatureDropService(git ?? FakeGit.InWorkTree(Root, "main"), fileSystem,
            prompt ?? A.Fake<IConfirmationPrompt>(options => options.Strict()));
    }

    // whileAsking runs before the answer, like a change that another session makes while the question is open.
    private static IConfirmationPrompt PromptAnswering(bool answer, Action? whileAsking = null)
    {
        var prompt = A.Fake<IConfirmationPrompt>();
        A.CallTo(() => prompt.ConfirmAsync(A<string>._, A<CancellationToken>._))
            .Invokes(() => whileAsking?.Invoke())
            .Returns(answer);

        return prompt;
    }

    private static MockFileSystem CreateRepositoryWithFeatures()
    {
        var fileSystem = CreateInitializedRoot();
        FeatureFolders.WriteFeature(fileSystem, Root, "a-1");
        FeatureFolders.WriteFeature(fileSystem, Root, "b-2");

        return fileSystem;
    }

    private static MockFileSystem CreateInitializedRoot()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{}"));
        fileSystem.AddDirectory(StartDirectory);

        return fileSystem;
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine([Root, .. relativePath.Split('/')]);
    }
}
