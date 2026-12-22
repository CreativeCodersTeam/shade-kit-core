using System.IO.Abstractions.TestingHelpers;
using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

// MockFileSystem cannot hold a broken link and does not follow a linked folder, so SkillFilesOnDiskTests covers what
// depends on real links.
public class SkillFilesTests
{
    private const string Skill = "shade-kit-new";

    private static readonly string Root = MockUnixSupport.Path(@"C:\Users\me\.claude\skills");

    private static readonly string OutsideDirectory = MockUnixSupport.Path(@"C:\outside");

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void GetFolderKind_NothingAtPath_ReturnsMissing()
    {
        // Arrange — not even the skills folder exists
        var sut = new SkillFiles(new MockFileSystem(), Root);

        // Act
        var state = sut.GetFolderKind(Skill);

        // Assert
        state.Should().Be(SkillFolderKind.Missing);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void GetFolderKind_OnlyEmptySubfolders_ReturnsMissing()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(FullPath("shade-kit-new/references/deep"));
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        var state = sut.GetFolderKind(Skill);

        // Assert
        state.Should().Be(SkillFolderKind.Missing);
    }

    [Theory]
    [InlineData("shade-kit-new/SKILL.md")]
    [InlineData("shade-kit-new/references/deep/.hidden")]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void GetFolderKind_FolderWithFile_ReturnsFolder(string file)
    {
        // Arrange
        var fileSystem = CreateFileSystem((file, "x"));
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        var state = sut.GetFolderKind(Skill);

        // Assert
        state.Should().Be(SkillFolderKind.Folder);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void GetFolderKind_FolderWithOnlyALink_ReturnsFolder()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.AddDirectory(FullPath(Skill));
        fileSystem.Directory.CreateSymbolicLink(FullPath("shade-kit-new/references"), OutsideDirectory);
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        var state = sut.GetFolderKind(Skill);

        // Assert
        state.Should().Be(SkillFolderKind.Folder);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void GetFolderKind_LinkAtPath_ReturnsLinkOrFile()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.Directory.CreateSymbolicLink(FullPath(Skill), OutsideDirectory);
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        var state = sut.GetFolderKind(Skill);

        // Assert
        state.Should().Be(SkillFolderKind.LinkOrFile);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void GetFolderKind_FileAtPath_ReturnsLinkOrFile()
    {
        // Arrange
        var sut = new SkillFiles(CreateFileSystem((Skill, "x")), Root);

        // Act
        var state = sut.GetFolderKind(Skill);

        // Assert
        state.Should().Be(SkillFolderKind.LinkOrFile);
    }

    [Theory]
    [InlineData("shade-kit-new/SKILL.md", "shade-kit-new/SKILL.md", nameof(SkillPathKind.File))]
    [InlineData("shade-kit-new/SKILL.md/below/a.md", "shade-kit-new/SKILL.md", nameof(SkillPathKind.File))]
    [InlineData("shade-kit-new/references", "shade-kit-new/references", nameof(SkillPathKind.Folder))]
    [InlineData("shade-kit-new/linked", "shade-kit-new/linked", nameof(SkillPathKind.Link))]
    [InlineData("shade-kit-new/linked/secret.md", "shade-kit-new/linked", nameof(SkillPathKind.Link))]
    [Trait("Requirement", "cli-skill-install:FR-19")]
    public void FindOccupant_PathOrPartAboveIsTaken_ReturnsWhatStandsThere(string relativePath, string expectedPath,
        string expectedKind)
    {
        // Arrange
        var fileSystem = CreateFileSystem(("shade-kit-new/SKILL.md", "x"), ("shade-kit-new/references/a.md", "x"));
        fileSystem.Directory.CreateSymbolicLink(FullPath("shade-kit-new/linked"), OutsideDirectory);
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        var occupant = sut.FindOccupant(relativePath);

        // Assert
        occupant.Should().Be(new SkillPathOccupant(expectedPath, Enum.Parse<SkillPathKind>(expectedKind)));
    }

    [Theory]
    [InlineData("shade-kit-new/references/b.md")]
    [InlineData("shade-kit-new/other/deep/b.md")]
    [InlineData("shade-kit-done/SKILL.md")]
    [Trait("Requirement", "cli-skill-install:FR-19")]
    public void FindOccupant_FreePath_ReturnsNull(string relativePath)
    {
        // Arrange
        var sut = new SkillFiles(CreateFileSystem(("shade-kit-new/references/a.md", "x")), Root);

        // Act
        var occupant = sut.FindOccupant(relativePath);

        // Assert
        occupant.Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void ReadFile_File_ReturnsBytes()
    {
        // Arrange
        var sut = new SkillFiles(CreateFileSystem(("shade-kit-new/references/a.md", "ä\r\n")), Root);

        // Act
        var content = sut.ReadFile("shade-kit-new/references/a.md");

        // Assert
        content.Should().Equal(Encoding.UTF8.GetBytes("ä\r\n"));
    }

    [Theory]
    [InlineData("shade-kit-new/missing.md")]
    [InlineData("shade-kit-new/references")]
    [InlineData("shade-kit-new/linked.md")]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void ReadFile_NoRegularFile_ReturnsNull(string relativePath)
    {
        // Arrange
        var fileSystem = CreateFileSystem(("shade-kit-new/references/a.md", "x"));
        var target = Path.Combine(OutsideDirectory, "secret.md");
        fileSystem.File.CreateSymbolicLink(FullPath("shade-kit-new/linked.md"), target);
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        var content = sut.ReadFile(relativePath);

        // Assert
        content.Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void ReadFile_UnreadableFile_ThrowsFileOperationExceptionNamingFullPath()
    {
        // Arrange
        var inner = CreateFileSystem(("shade-kit-new/SKILL.md", "x"));
        var fullPath = FullPath("shade-kit-new/SKILL.md");
        var sut = new SkillFiles(FaultyFileSystem.FailOnReadOf(inner, fullPath), Root);

        // Act
        var act = () => sut.ReadFile("shade-kit-new/SKILL.md");

        // Assert
        act.Should().Throw<FileOperationException>()
            .WithMessage($"{FaultyFileSystem.FailureMessage} ({fullPath})");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void WriteFile_NewFile_CreatesFoldersAndLeavesNoTemporaryFile()
    {
        // Arrange — not even the skills folder exists
        var fileSystem = new MockFileSystem();
        var sut = new SkillFiles(fileSystem, Root);
        byte[] content = [0, 1, 0xFF];

        // Act
        sut.WriteFile("shade-kit-new/references/a.md", content);

        // Assert
        fileSystem.File.ReadAllBytes(FullPath("shade-kit-new/references/a.md")).Should().Equal(content);
        fileSystem.AllFiles.Should().ContainSingle();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void WriteFile_ExistingFile_ReplacesContentAndLeavesNoTemporaryFile()
    {
        // Arrange — the new content is shorter than the old one
        var fileSystem = CreateFileSystem(("shade-kit-new/SKILL.md", "old content"));
        var filesBefore = fileSystem.AllFiles.ToList();
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        sut.WriteFile("shade-kit-new/SKILL.md", "new"u8.ToArray());

        // Assert
        ReadText(fileSystem, "shade-kit-new/SKILL.md").Should().Be("new");
        fileSystem.AllFiles.Should().BeEquivalentTo(filesBefore);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void WriteFile_InterruptedBeforeRename_KeepsOldContent()
    {
        // Arrange
        var inner = CreateFileSystem(("shade-kit-new/SKILL.md", "old"));
        var before = FileSystemSnapshot.Capture(inner);
        var sut = new SkillFiles(FaultyFileSystem.FailOnMove(inner), Root);

        // Act
        var act = () => sut.WriteFile("shade-kit-new/SKILL.md", "new"u8.ToArray());

        // Assert
        act.Should().Throw<FileOperationException>()
            .WithMessage($"{FaultyFileSystem.FailureMessage} ({FullPath("shade-kit-new/SKILL.md")})");
        FileSystemSnapshot.Capture(inner).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void WriteFile_FailedContentWrite_KeepsOldContentAndNoTemporaryFile()
    {
        // Arrange
        var inner = CreateFileSystem(("shade-kit-new/SKILL.md", "old"));
        var before = FileSystemSnapshot.Capture(inner);
        var sut = new SkillFiles(FaultyFileSystem.FailOnEveryContentWrite(inner), Root);

        // Act
        var act = () => sut.WriteFile("shade-kit-new/SKILL.md", "new content"u8.ToArray());

        // Assert
        act.Should().Throw<FileOperationException>()
            .WithMessage($"{FaultyFileSystem.FailureMessage} ({FullPath("shade-kit-new/SKILL.md")})");
        FileSystemSnapshot.Capture(inner).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void WriteFile_TemporaryFileCannotBeDeleted_ReportsFailedRename()
    {
        // Arrange
        var fileSystem = FaultyFileSystem.FailOnMove(CreateFileSystem(("shade-kit-new/SKILL.md", "old")));
        A.CallTo(() => fileSystem.File.Delete(A<string>._))
            .Throws(new IOException(FaultyFileSystem.DeleteFailureMessage));
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        var act = () => sut.WriteFile("shade-kit-new/SKILL.md", "new"u8.ToArray());

        // Assert
        act.Should().Throw<FileOperationException>().WithMessage($"{FaultyFileSystem.FailureMessage} *");
    }

    [Theory]
    [InlineData("shade-kit-new/linked/a.md")]
    [InlineData("shade-kit-new/linked.md")]
    [InlineData("shade-kit-new/SKILL.md/a.md")]
    [InlineData("shade-kit-new/references")]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void WriteFile_PathIsTaken_ThrowsAndChangesNothing(string relativePath)
    {
        // Arrange
        var fileSystem = CreateFileSystem(("shade-kit-new/SKILL.md", "x"), ("shade-kit-new/references/a.md", "x"));
        fileSystem.Directory.CreateSymbolicLink(FullPath("shade-kit-new/linked"), OutsideDirectory);
        fileSystem.File.CreateSymbolicLink(FullPath("shade-kit-new/linked.md"),
            Path.Combine(OutsideDirectory, "secret.md"));
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        var act = () => sut.WriteFile(relativePath, "new"u8.ToArray());

        // Assert
        act.Should().Throw<FileOperationException>().WithMessage($"*{FullPath(relativePath)}*");
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-21")]
    public void WriteFile_FolderWithoutFilesAtPath_ReplacesFolder()
    {
        // Arrange — such a skill folder counts as missing, so it must be writable without --force
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(FullPath("shade-kit-new/SKILL.md/deep"));
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        sut.WriteFile("shade-kit-new/SKILL.md", "new"u8.ToArray());

        // Assert
        ReadText(fileSystem, "shade-kit-new/SKILL.md").Should().Be("new");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void RemoveLinkOrFile_LinkedSkillFolder_RemovesLinkAndKeepsTarget()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.Directory.CreateSymbolicLink(FullPath(Skill), OutsideDirectory);
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        sut.RemoveLinkOrFile(Skill);

        // Assert
        sut.FindOccupant(Skill).Should().BeNull();
        fileSystem.File.ReadAllText(Path.Combine(OutsideDirectory, "secret.md")).Should().Be("secret");
    }

    [Theory]
    [InlineData("shade-kit-new", "shade-kit-new")]
    [InlineData("shade-kit-new/references", "shade-kit-new/references")]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void RemoveLinkOrFile_File_RemovesFile(string file, string relativePath)
    {
        // Arrange
        var fileSystem = CreateFileSystem((file, "x"));
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        sut.RemoveLinkOrFile(relativePath);

        // Assert
        fileSystem.File.Exists(FullPath(file)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void RemoveLinkOrFile_NothingAtPath_ChangesNothing()
    {
        // Arrange
        var fileSystem = CreateFileSystem(("shade-kit-new/SKILL.md", "x"));
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        sut.RemoveLinkOrFile("shade-kit-new/references");

        // Assert
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("shade-kit-new")]
    [InlineData("shade-kit-new/linked/secret.md")]
    [InlineData("shade-kit-new/SKILL.md/below")]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void RemoveLinkOrFile_FolderOrPathBehindLinkOrFile_ThrowsAndChangesNothing(string relativePath)
    {
        // Arrange
        var fileSystem = CreateFileSystem(("shade-kit-new/SKILL.md", "x"));
        fileSystem.Directory.CreateSymbolicLink(FullPath("shade-kit-new/linked"), OutsideDirectory);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        var act = () => sut.RemoveLinkOrFile(relativePath);

        // Assert
        act.Should().Throw<FileOperationException>().WithMessage($"*{FullPath(relativePath)}*");
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-21")]
    public void DeleteFiles_AllFiles_DeletesEmptyFoldersAndKeepsSkillsFolder()
    {
        // Arrange
        var fileSystem = CreateFileSystem(("shade-kit-new/SKILL.md", "x"), ("shade-kit-new/a/b/c.md", "x"),
            ("shade-kit-new/a/d.md", "x"));
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        sut.DeleteFiles(Skill, ["SKILL.md", "a/b/c.md", "a/d.md"]);

        // Assert
        fileSystem.Directory.Exists(FullPath(Skill)).Should().BeFalse();
        fileSystem.Directory.Exists(Root).Should().BeTrue();
    }

    [Theory]
    [InlineData("shade-kit-new/notes.md")]
    [InlineData("shade-kit-new/references/notes.md")]
    [Trait("Requirement", "cli-skill-install:FR-21")]
    public void DeleteFiles_ExtraFileInFolder_KeepsFileAndFolder(string extraFile)
    {
        // Arrange
        var fileSystem = CreateFileSystem(("shade-kit-new/SKILL.md", "x"), ("shade-kit-new/references/a.md", "x"),
            (extraFile, "mine"));
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        sut.DeleteFiles(Skill, ["SKILL.md", "references/a.md"]);

        // Assert
        ReadText(fileSystem, extraFile).Should().Be("mine");
        fileSystem.AllFiles.Should().BeEquivalentTo(FullPath(extraFile), Path.Combine(OutsideDirectory, "secret.md"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void DeleteFiles_SomeFiles_KeepsOtherFilesAndDeletesFolderThatBecameEmpty()
    {
        // Arrange
        var fileSystem = CreateFileSystem(("shade-kit-new/SKILL.md", "x"), ("shade-kit-new/references/a.md", "x"));
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        sut.DeleteFiles(Skill, ["references/a.md"]);

        // Assert
        fileSystem.File.Exists(FullPath("shade-kit-new/SKILL.md")).Should().BeTrue();
        fileSystem.Directory.Exists(FullPath("shade-kit-new/references")).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-21")]
    public void DeleteFiles_MissingFiles_DeletesRemainingFilesAndEmptyFolders()
    {
        // Arrange — an earlier run was interrupted after it had deleted references/a.md
        var fileSystem = CreateFileSystem(("shade-kit-new/SKILL.md", "x"));
        fileSystem.AddDirectory(FullPath("shade-kit-new/references"));
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        sut.DeleteFiles(Skill, ["SKILL.md", "other/b.md", "references/a.md"]);

        // Assert
        sut.FindOccupant(Skill).Should().BeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-21")]
    public void DeleteFiles_LinksAtAndAbovePaths_KeepsLinksAndTargets()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.AddDirectory(FullPath(Skill));
        var target = Path.Combine(OutsideDirectory, "secret.md");
        fileSystem.File.CreateSymbolicLink(FullPath("shade-kit-new/SKILL.md"), target);
        fileSystem.Directory.CreateSymbolicLink(FullPath("shade-kit-new/references"), OutsideDirectory);
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        sut.DeleteFiles(Skill, ["SKILL.md", "references/secret.md"]);

        // Assert
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void DeleteFiles_FileCannotBeDeleted_ThrowsFileOperationExceptionNamingFullPath()
    {
        // Arrange
        var fileSystem = FaultyFileSystem.FailOnMove(CreateFileSystem(("shade-kit-new/SKILL.md", "x")));
        A.CallTo(() => fileSystem.File.Delete(A<string>._))
            .Throws(new IOException(FaultyFileSystem.DeleteFailureMessage));
        var sut = new SkillFiles(fileSystem, Root);

        // Act
        var act = () => sut.DeleteFiles(Skill, ["SKILL.md"]);

        // Assert
        act.Should().Throw<FileOperationException>()
            .WithMessage($"{FaultyFileSystem.DeleteFailureMessage} ({FullPath("shade-kit-new/SKILL.md")})");
    }

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("../skills")]
    [InlineData("shade-kit-new/../../other")]
    [Trait("Requirement", "cli-skill-install:FR-14")]
    public void Methods_RootOrPathOutsideRoot_ThrowInvalidOperationException(string relativePath)
    {
        // Arrange
        var fileSystem = CreateFileSystem(("shade-kit-new/SKILL.md", "x"));
        var before = FileSystemSnapshot.Capture(fileSystem);
        var sut = new SkillFiles(fileSystem, Root);
        Action[] acts =
        [
            () => sut.GetFolderKind(relativePath),
            () => sut.FindOccupant(relativePath),
            () => sut.ReadFile(relativePath),
            () => sut.WriteFile(relativePath, "x"u8.ToArray()),
            () => sut.RemoveLinkOrFile(relativePath),
            () => sut.DeleteFiles(relativePath, [])
        ];

        // Act & Assert
        acts.Should().AllSatisfy(act => act.Should().Throw<InvalidOperationException>());
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    private static MockFileSystem CreateFileSystem(params (string RelativePath, string Content)[] files)
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        fileSystem.AddFile(Path.Combine(OutsideDirectory, "secret.md"), new MockFileData("secret"));

        foreach (var (relativePath, content) in files)
        {
            fileSystem.AddFile(FullPath(relativePath), new MockFileData(content));
        }

        return fileSystem;
    }

    private static string ReadText(MockFileSystem fileSystem, string relativePath)
    {
        return fileSystem.File.ReadAllText(FullPath(relativePath));
    }

    private static string FullPath(string relativePath)
    {
        return Path.GetFullPath(Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar)));
    }
}
