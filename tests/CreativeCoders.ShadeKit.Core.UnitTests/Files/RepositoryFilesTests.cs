using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Files;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Files;

public class RepositoryFilesTests
{
    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string OutsideDirectory = MockUnixSupport.Path(@"C:\outside");

    [Theory]
    [InlineData("dir", true)]
    [InlineData("dir/file.md", false)]
    [InlineData("missing", false)]
    public void DirectoryExists_Path_ReturnsWhetherDirectoryExists(string relativePath, bool expected)
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath("dir/file.md"), new MockFileData("x"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var exists = sut.DirectoryExists(relativePath);

        // Assert
        exists.Should().Be(expected);
    }

    [Fact]
    public void ListDirectories_Directory_ReturnsSubdirectoryNamesSortedOrdinal()
    {
        // Arrange
        // MockFileSystem is case-insensitive on Windows, so no two names may differ only in case. Ordinal sorting puts
        // "C" before "a" and "b"; a culture-aware sort would put it last.
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(FullPath("features/b"));
        fileSystem.AddDirectory(FullPath("features/C"));
        fileSystem.AddDirectory(FullPath("features/.hidden"));
        fileSystem.AddFile(FullPath("features/a/nested/file.md"), new MockFileData("x"));
        fileSystem.AddFile(FullPath("features/current-feature.json"), new MockFileData("{}"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var names = sut.ListDirectories("features");

        // Assert
        names.Should().Equal(".hidden", "C", "a", "b");
    }

    [Fact]
    public void ListFiles_Directory_ReturnsFilesRecursiveRelativeWithSlashSortedOrdinal()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath("features/a-1/request.md"), new MockFileData("x"));
        fileSystem.AddFile(FullPath("features/a-1/feature.json"), new MockFileData("x"));
        fileSystem.AddFile(FullPath("features/a-1/notes/Z.md"), new MockFileData("x"));
        fileSystem.AddFile(FullPath("features/a-1/notes/.keep"), new MockFileData("x"));
        fileSystem.AddDirectory(FullPath("features/a-1/empty"));
        fileSystem.AddFile(FullPath("features/other.md"), new MockFileData("x"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var files = sut.ListFiles("features/a-1");

        // Assert
        files.Should().Equal(
            "features/a-1/feature.json",
            "features/a-1/notes/.keep",
            "features/a-1/notes/Z.md",
            "features/a-1/request.md");
    }

    [Fact]
    public void ListFiles_SubdirectoryIsLink_DoesNotFollowLink()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath("features/a-1/feature.json"), new MockFileData("x"));
        fileSystem.AddFile(Path.Combine(OutsideDirectory, "secret.md"), new MockFileData("x"));
        fileSystem.Directory.CreateSymbolicLink(FullPath("features/a-1/linked"), OutsideDirectory);
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var files = sut.ListFiles("features/a-1");

        // Assert
        files.Should().Equal("features/a-1/feature.json");
    }

    [Fact]
    public void ListFiles_DirectoryBehindLinkOutsideRoot_ThrowsFileOperationException()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(Path.Combine(OutsideDirectory, "a-1", "feature.json"), new MockFileData("x"));
        fileSystem.AddDirectory(FullPath("features"));
        fileSystem.Directory.CreateSymbolicLink(FullPath("features/a-1"), Path.Combine(OutsideDirectory, "a-1"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => sut.ListFiles("features/a-1");

        // Assert
        act.Should().Throw<FileOperationException>().Which.RelativePath.Should().Be("features/a-1");
    }

    [Fact]
    public void ListDirectories_MissingDirectory_ThrowsFileOperationException()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => sut.ListDirectories("missing");

        // Assert
        act.Should().Throw<FileOperationException>().Which.RelativePath.Should().Be("missing");
    }

    [Fact]
    public void DeleteDirectory_DirectoryWithContent_RemovesItRecursively()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath("features/a-1/notes/file.md"), new MockFileData("x"));
        fileSystem.AddFile(FullPath("features/b-2/feature.json"), new MockFileData("x"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        sut.DeleteDirectory("features/a-1");

        // Assert
        fileSystem.Directory.Exists(FullPath("features/a-1")).Should().BeFalse();
        fileSystem.File.Exists(FullPath("features/b-2/feature.json")).Should().BeTrue();
    }

    [Fact]
    public void DeleteDirectory_MissingDirectory_ThrowsFileOperationException()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => sut.DeleteDirectory("features/a-1");

        // Assert
        act.Should().Throw<FileOperationException>().Which.RelativePath.Should().Be("features/a-1");
    }

    [Fact]
    public void DeleteDirectory_LinkOutsideRoot_ThrowsAndKeepsTarget()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(Path.Combine(OutsideDirectory, "secret.md"), new MockFileData("x"));
        fileSystem.AddDirectory(FullPath("features"));
        fileSystem.Directory.CreateSymbolicLink(FullPath("features/a-1"), OutsideDirectory);
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => sut.DeleteDirectory("features/a-1");

        // Assert
        act.Should().Throw<FileOperationException>().Which.RelativePath.Should().Be("features/a-1");
        fileSystem.File.Exists(Path.Combine(OutsideDirectory, "secret.md")).Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("..")]
    public void DeleteDirectory_RootOrAbove_ThrowsInvalidOperationException(string relativePath)
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath("features/a-1/feature.json"), new MockFileData("x"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => sut.DeleteDirectory(relativePath);

        // Assert
        act.Should().Throw<InvalidOperationException>();
        fileSystem.File.Exists(FullPath("features/a-1/feature.json")).Should().BeTrue();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-9")]
    public void DeleteFile_ExistingFile_DeletesOnlyThisFile()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath("features/current-feature.json"), new MockFileData("x"));
        fileSystem.AddFile(FullPath("features/b-2/feature.json"), new MockFileData("x"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        sut.DeleteFile("features/current-feature.json");

        // Assert
        fileSystem.File.Exists(FullPath("features/current-feature.json")).Should().BeFalse();
        fileSystem.File.Exists(FullPath("features/b-2/feature.json")).Should().BeTrue();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-8")]
    public void DeleteFile_LinkOutsideRoot_ThrowsAndKeepsTarget()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(Path.Combine(OutsideDirectory, "secret.md"), new MockFileData("x"));
        fileSystem.AddDirectory(Root);
        fileSystem.Directory.CreateSymbolicLink(FullPath("features"), OutsideDirectory);
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => sut.DeleteFile("features/secret.md");

        // Assert
        act.Should().Throw<FileOperationException>().Which.RelativePath.Should().Be("features/secret.md");
        fileSystem.File.Exists(Path.Combine(OutsideDirectory, "secret.md")).Should().BeTrue();
    }

    [Fact]
    public void ListFiles_MissingDirectory_ThrowsFileOperationException()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => sut.ListFiles("missing");

        // Assert
        act.Should().Throw<FileOperationException>().Which.RelativePath.Should().Be("missing");
    }

    [Fact]
    public void ListDirectories_DirectoryBehindLinkOutsideRoot_ThrowsFileOperationException()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Path.Combine(OutsideDirectory, "a-1"));
        fileSystem.AddDirectory(Root);
        fileSystem.Directory.CreateSymbolicLink(FullPath("features"), OutsideDirectory);
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => sut.ListDirectories("features");

        // Assert
        act.Should().Throw<FileOperationException>().Which.RelativePath.Should().Be("features");
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:FR-23")]
    [InlineData("features/a-1/spec.md", 3L)]
    [InlineData("features/a-1/empty.md", 0L)]
    [InlineData("features/a-1/notes", null)]
    [InlineData("features/a-1/missing.md", null)]
    [InlineData("features/missing/spec.md", null)]
    public void GetFileLength_FileEmptyFileDirectoryOrMissing_ReturnsLengthOrNull(string relativePath,
        long? expected)
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath("features/a-1/spec.md"), new MockFileData("abc"));
        fileSystem.AddFile(FullPath("features/a-1/empty.md"), new MockFileData([]));
        fileSystem.AddDirectory(FullPath("features/a-1/notes"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var length = sut.GetFileLength(relativePath);

        // Assert
        length.Should().Be(expected);
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:NFR-7")]
    [InlineData("file-link")]
    [InlineData("directory-link")]
    public void GetFileLength_LinkOutsideRoot_ThrowsFileOperationException(string scenario)
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(Path.Combine(OutsideDirectory, "a-1", "spec.md"), new MockFileData("secret"));
        fileSystem.AddDirectory(FullPath("features"));
        if (scenario == "file-link")
        {
            fileSystem.AddDirectory(FullPath("features/a-1"));
            fileSystem.File.CreateSymbolicLink(FullPath("features/a-1/spec.md"),
                Path.Combine(OutsideDirectory, "a-1", "spec.md"));
        }
        else
        {
            fileSystem.Directory.CreateSymbolicLink(FullPath("features/a-1"), Path.Combine(OutsideDirectory, "a-1"));
        }

        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => sut.GetFileLength("features/a-1/spec.md");

        // Assert
        act.Should().Throw<FileOperationException>().Which.RelativePath.Should().Be("features/a-1/spec.md");
    }

    [Fact]
    public void GetFileLength_LinkToFileInsideRoot_ReturnsLengthOfTarget()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath("docs/spec.md"), new MockFileData("12345"));
        fileSystem.AddDirectory(FullPath("features/a-1"));
        fileSystem.File.CreateSymbolicLink(FullPath("features/a-1/spec.md"), FullPath("docs/spec.md"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var length = sut.GetFileLength("features/a-1/spec.md");

        // Assert
        length.Should().Be(5);
    }

    // A dangling link is not covered here: MockFileSystem cannot resolve one (ResolveLinkTarget throws a
    // NullReferenceException), while the real file system returns a FileInfo that does not exist.
    [Fact]
    public void GetFileLength_LinkInsideRootToDirectory_ReturnsNull()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(FullPath("docs"));
        fileSystem.AddDirectory(FullPath("features/a-1"));
        fileSystem.File.CreateSymbolicLink(FullPath("features/a-1/spec.md"), FullPath("docs"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var length = sut.GetFileLength("features/a-1/spec.md");

        // Assert
        length.Should().BeNull();
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
