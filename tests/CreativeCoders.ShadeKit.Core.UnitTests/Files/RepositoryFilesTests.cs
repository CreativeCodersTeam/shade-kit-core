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
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(FullPath("features/b"));
        fileSystem.AddDirectory(FullPath("features/B"));
        fileSystem.AddDirectory(FullPath("features/.hidden"));
        fileSystem.AddFile(FullPath("features/a/nested/file.md"), new MockFileData("x"));
        fileSystem.AddFile(FullPath("features/current-feature.json"), new MockFileData("{}"));
        var sut = new RepositoryFiles(fileSystem, Root);

        // Act
        var names = sut.ListDirectories("features");

        // Assert
        names.Should().Equal(".hidden", "B", "a", "b");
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

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
