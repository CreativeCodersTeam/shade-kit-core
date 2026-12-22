using System.IO.Abstractions;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Skills;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

/// <summary>
/// Tests the behavior of <see cref="SkillFiles" /> that depends on the links, the rename, and the permissions of the
/// real file system, in a temporary directory.
/// </summary>
public sealed class SkillFilesOnDiskTests : IDisposable
{
    private const string Skill = "shade-kit-new";

    private readonly string _base = Directory.CreateTempSubdirectory("shade-kit-skill-files-").FullName;

    private readonly string _root;

    private readonly string _outside;

    public SkillFilesOnDiskTests()
    {
        _root = Path.Combine(_base, "skills");
        _outside = Path.Combine(_base, "outside");
        Directory.CreateDirectory(_root);
        Directory.CreateDirectory(_outside);
        File.WriteAllText(Path.Combine(_outside, "SKILL.md"), "outside");
    }

    public void Dispose()
    {
        Directory.Delete(_base, recursive: true);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-14")]
    public void WriteReadAndDelete_RootIsLink_FollowRoot()
    {
        // Arrange
        var linkedRoot = Path.Combine(_base, "linked-skills");
        Directory.CreateSymbolicLink(linkedRoot, _root);
        var sut = new SkillFiles(new FileSystem(), linkedRoot);

        // Act
        sut.WriteFile("shade-kit-new/SKILL.md", "new"u8.ToArray());
        var written = File.ReadAllText(PathOf("shade-kit-new/SKILL.md"));
        var state = sut.GetFolderKind(Skill);
        var read = sut.ReadFile("shade-kit-new/SKILL.md");
        sut.DeleteFiles(Skill, ["SKILL.md"]);

        // Assert
        written.Should().Be("new");
        state.Should().Be(SkillFolderKind.Folder);
        read.Should().Equal("new"u8.ToArray());
        Directory.Exists(PathOf(Skill)).Should().BeFalse();
        new DirectoryInfo(linkedRoot).LinkTarget.Should().Be(_root);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void WriteFile_ExistingFile_ReplacesFileAndLeavesNoTemporaryFile()
    {
        // Arrange
        Directory.CreateDirectory(PathOf(Skill));
        File.WriteAllText(PathOf("shade-kit-new/SKILL.md"), "old content");
        var sut = CreateSut();

        // Act
        sut.WriteFile("shade-kit-new/SKILL.md", "new"u8.ToArray());

        // Assert
        File.ReadAllText(PathOf("shade-kit-new/SKILL.md")).Should().Be("new");
        Directory.GetFileSystemEntries(PathOf(Skill)).Should().Equal(PathOf("shade-kit-new/SKILL.md"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void RemoveLinkOrFileAndWriteFile_LinkedSkillFolder_ReplaceLinkAndKeepTarget()
    {
        // Arrange
        Directory.CreateSymbolicLink(PathOf(Skill), _outside);
        var sut = CreateSut();

        // Act
        var kindBefore = sut.GetFolderKind(Skill);
        sut.RemoveLinkOrFile(Skill);
        sut.WriteFile("shade-kit-new/SKILL.md", "new"u8.ToArray());

        // Assert
        kindBefore.Should().Be(SkillFolderKind.LinkOrFile);
        new DirectoryInfo(PathOf(Skill)).LinkTarget.Should().BeNull();
        File.ReadAllText(PathOf("shade-kit-new/SKILL.md")).Should().Be("new");
        File.ReadAllText(Path.Combine(_outside, "SKILL.md")).Should().Be("outside");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Requirement", "cli-skill-install:FR-15")]
    public void GetFolderKindAndRemoveLinkOrFile_BrokenLink_SeeAndRemoveLink(bool isFolderLink)
    {
        // Arrange — a broken link must not count as missing
        var missingTarget = Path.Combine(_base, "missing");
        if (isFolderLink)
        {
            Directory.CreateSymbolicLink(PathOf(Skill), missingTarget);
        }
        else
        {
            File.CreateSymbolicLink(PathOf(Skill), missingTarget);
        }

        var sut = CreateSut();

        // Act
        var kindBefore = sut.GetFolderKind(Skill);
        sut.RemoveLinkOrFile(Skill);
        var kindAfter = sut.GetFolderKind(Skill);

        // Assert
        kindBefore.Should().Be(SkillFolderKind.LinkOrFile);
        kindAfter.Should().Be(SkillFolderKind.Missing);
        Directory.GetFileSystemEntries(_root).Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void AllMethods_LinkInsideSkillFolder_NeverFollowLink()
    {
        // Arrange
        Directory.CreateDirectory(PathOf(Skill));
        Directory.CreateSymbolicLink(PathOf("shade-kit-new/references"), _outside);
        File.CreateSymbolicLink(PathOf("shade-kit-new/SKILL.md"), Path.Combine(_outside, "SKILL.md"));
        var sut = CreateSut();

        // Act
        var readBehindLink = sut.ReadFile("shade-kit-new/references/SKILL.md");
        var readOfLink = sut.ReadFile("shade-kit-new/SKILL.md");
        var writeBehindLink = () => sut.WriteFile("shade-kit-new/references/new.md", "new"u8.ToArray());
        var writeOfLink = () => sut.WriteFile("shade-kit-new/SKILL.md", "new"u8.ToArray());
        sut.DeleteFiles(Skill, ["SKILL.md", "references/SKILL.md"]);

        // Assert
        readBehindLink.Should().BeNull();
        readOfLink.Should().BeNull();
        writeBehindLink.Should().Throw<FileOperationException>();
        writeOfLink.Should().Throw<FileOperationException>();
        Directory.GetFileSystemEntries(_outside).Should().Equal(Path.Combine(_outside, "SKILL.md"));
        File.ReadAllText(Path.Combine(_outside, "SKILL.md")).Should().Be("outside");
        Directory.GetFileSystemEntries(PathOf(Skill)).Should().HaveCount(2);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void WriteFile_RootIsBrokenLink_ThrowsAndKeepsLink()
    {
        // Arrange
        var linkedRoot = Path.Combine(_base, "linked-skills");
        Directory.CreateSymbolicLink(linkedRoot, Path.Combine(_base, "missing"));
        var sut = new SkillFiles(new FileSystem(), linkedRoot);

        // Act
        var act = () => sut.WriteFile("shade-kit-new/SKILL.md", "new"u8.ToArray());

        // Assert
        act.Should().Throw<FileOperationException>();
        Directory.Exists(Path.Combine(_base, "missing")).Should().BeFalse();
        new DirectoryInfo(linkedRoot).LinkTarget.Should().NotBeNull();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void GetFolderKind_SkillsFolderWithoutAccess_ThrowsInsteadOfMissing()
    {
        // Arrange — Windows has no Unix file modes, and root may read everything
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            Assert.Skip("Needs Unix file modes and a user without root rights.");

            return;
        }

        Directory.CreateDirectory(PathOf(Skill));
        File.WriteAllText(PathOf("shade-kit-new/SKILL.md"), "x");
        File.SetUnixFileMode(_root, UnixFileMode.None);
        var sut = CreateSut();

        try
        {
            // Act
            var act = () => sut.GetFolderKind(Skill);

            // Assert
            act.Should().Throw<FileOperationException>().WithMessage($"*({PathOf(Skill)})");
        }
        finally
        {
            File.SetUnixFileMode(_root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-22")]
    public void WriteFile_ReadOnlyFile_ReplacesFile()
    {
        // Arrange — Windows refuses to replace such a file
        CreateReadOnlyFile("shade-kit-new/SKILL.md");
        var sut = CreateSut();

        // Act
        sut.WriteFile("shade-kit-new/SKILL.md", "new"u8.ToArray());

        // Assert
        File.ReadAllText(PathOf("shade-kit-new/SKILL.md")).Should().Be("new");
        Directory.GetFileSystemEntries(PathOf(Skill)).Should().Equal(PathOf("shade-kit-new/SKILL.md"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-11")]
    public void DeleteFiles_ReadOnlyFile_DeletesFileAndFolder()
    {
        // Arrange — Windows refuses to delete such a file
        CreateReadOnlyFile("shade-kit-new/SKILL.md");
        var sut = CreateSut();

        // Act
        sut.DeleteFiles(Skill, ["SKILL.md"]);

        // Assert
        Directory.GetFileSystemEntries(_root).Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void RemoveLinkOrFile_ReadOnlyFile_RemovesFile()
    {
        // Arrange — a file has taken the place of the skill folder
        CreateReadOnlyFile(Skill);
        var sut = CreateSut();

        // Act
        sut.RemoveLinkOrFile(Skill);

        // Assert
        Directory.GetFileSystemEntries(_root).Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-20")]
    public void RemoveLinkOrFile_LinkToReadOnlyFile_KeepsTargetReadOnly()
    {
        // Arrange
        var target = Path.Combine(_outside, "SKILL.md");
        File.SetAttributes(target, FileAttributes.ReadOnly);
        Directory.CreateDirectory(PathOf(Skill));
        File.CreateSymbolicLink(PathOf("shade-kit-new/SKILL.md"), target);
        var sut = CreateSut();

        // Act
        sut.RemoveLinkOrFile("shade-kit-new/SKILL.md");
        var attributes = File.GetAttributes(target);
        File.SetAttributes(target, FileAttributes.Normal);

        // Assert
        Directory.GetFileSystemEntries(PathOf(Skill)).Should().BeEmpty();
        attributes.Should().HaveFlag(FileAttributes.ReadOnly);
    }

    private void CreateReadOnlyFile(string relativePath)
    {
        var fullPath = PathOf(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, "old");
        File.SetAttributes(fullPath, FileAttributes.ReadOnly);
    }

    private SkillFiles CreateSut()
    {
        return new SkillFiles(new FileSystem(), _root);
    }

    private string PathOf(string relativePath)
    {
        return Path.Combine(_root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
