using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Init;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Init;

// MockFileSystem resolves a relative link target against its current directory when it creates the link, so every
// link in these tests uses an absolute target.
public class RepositoryLinkGuardTests
{
    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string OutsideDirectory = MockUnixSupport.Path(@"C:\outside");

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void EnsureInsideRoot_NoLinks_DoesNotThrow()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.AddFile(FullPath("docs/AGENTS.md"), new MockFileData("# Agents\n"));
        var sut = new RepositoryLinkGuard(fileSystem);

        // Act
        var act = () => sut.EnsureInsideRoot(Root, FullPath("docs/AGENTS.md"));

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void EnsureInsideRoot_MissingPath_DoesNotThrow()
    {
        // Arrange
        var sut = new RepositoryLinkGuard(CreateFileSystem());

        // Act
        var act = () => sut.EnsureInsideRoot(Root, FullPath(".shadekit/templates/checks/definition-of-done.md"));

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void EnsureInsideRoot_FileLinkInsideRoot_DoesNotThrow()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.AddFile(FullPath("AGENTS.md"), new MockFileData("# Agents\n"));
        fileSystem.File.CreateSymbolicLink(FullPath("CLAUDE.md"), FullPath("AGENTS.md"));
        var sut = new RepositoryLinkGuard(fileSystem);

        // Act
        var act = () => sut.EnsureInsideRoot(Root, FullPath("CLAUDE.md"));

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void EnsureInsideRoot_DirectoryLinkToRoot_DoesNotThrow()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.Directory.CreateSymbolicLink(FullPath(".shadekit"), Root);
        var sut = new RepositoryLinkGuard(fileSystem);

        // Act
        var act = () => sut.EnsureInsideRoot(Root, FullPath(".shadekit/config.json"));

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void EnsureInsideRoot_FileLinkOutsideRoot_ThrowsIOExceptionNamingLink()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        var outsideFile = Path.Combine(OutsideDirectory, "outside.txt");
        fileSystem.AddFile(outsideFile, new MockFileData("outside\n"));
        fileSystem.File.CreateSymbolicLink(FullPath("AGENTS.md"), outsideFile);
        var sut = new RepositoryLinkGuard(fileSystem);

        // Act
        var act = () => sut.EnsureInsideRoot(Root, FullPath("AGENTS.md"));

        // Assert
        act.Should().Throw<IOException>()
            .WithMessage("'AGENTS.md' is a link to a path outside the repository root.");
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void EnsureInsideRoot_DirectoryLinkOutsideRootInParentChain_ThrowsIOExceptionNamingLink()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.AddDirectory(FullPath(".shadekit"));
        fileSystem.Directory.CreateSymbolicLink(FullPath(".shadekit/templates"), OutsideDirectory);
        var sut = new RepositoryLinkGuard(fileSystem);

        // Act
        var act = () => sut.EnsureInsideRoot(Root, FullPath(".shadekit/templates/checks/definition-of-done.md"));

        // Assert
        act.Should().Throw<IOException>()
            .WithMessage("'.shadekit/templates' is a link to a path outside the repository root.");
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void EnsureInsideRoot_LinkInsideRootToLinkOutsideRoot_ThrowsIOExceptionNamingOutsideLink()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        var outsideFile = Path.Combine(OutsideDirectory, "outside.txt");
        fileSystem.AddFile(outsideFile, new MockFileData("outside\n"));
        fileSystem.File.CreateSymbolicLink(FullPath("AGENTS.md"), outsideFile);
        fileSystem.File.CreateSymbolicLink(FullPath("CLAUDE.md"), FullPath("AGENTS.md"));
        var sut = new RepositoryLinkGuard(fileSystem);

        // Act
        var act = () => sut.EnsureInsideRoot(Root, FullPath("CLAUDE.md"));

        // Assert
        act.Should().Throw<IOException>()
            .WithMessage("'AGENTS.md' is a link to a path outside the repository root.");
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void EnsureInsideRoot_LinkTargetBelowLinkedDirectoryOutsideRoot_ThrowsIOException()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.AddFile(FullPath("shared/AGENTS.md"), new MockFileData("# Agents\n"));
        fileSystem.File.CreateSymbolicLink(FullPath("AGENTS.md"), FullPath("shared/AGENTS.md"));
        // The link target stays inside the root as a string, but its parent directory becomes a link to outside.
        fileSystem.Directory.Delete(FullPath("shared"), recursive: true);
        fileSystem.Directory.CreateSymbolicLink(FullPath("shared"), OutsideDirectory);
        var sut = new RepositoryLinkGuard(fileSystem);

        // Act
        var act = () => sut.EnsureInsideRoot(Root, FullPath("AGENTS.md"));

        // Assert
        act.Should().Throw<IOException>()
            .WithMessage("'shared' is a link to a path outside the repository root.");
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void EnsureInsideRoot_LinkCycle_ThrowsIOException()
    {
        // Arrange
        var fileSystem = CreateFileSystem();
        fileSystem.AddFile(FullPath("b.md"), new MockFileData("b\n"));
        fileSystem.File.CreateSymbolicLink(FullPath("a.md"), FullPath("b.md"));
        fileSystem.File.Delete(FullPath("b.md"));
        fileSystem.File.CreateSymbolicLink(FullPath("b.md"), FullPath("a.md"));
        var sut = new RepositoryLinkGuard(fileSystem);

        // Act
        var act = () => sut.EnsureInsideRoot(Root, FullPath("a.md"));

        // Assert
        act.Should().Throw<IOException>().WithMessage("'*' has too many levels of links.");
    }

    [Fact]
    public void EnsureInsideRoot_PathNotBelowRoot_ThrowsArgumentException()
    {
        // Arrange
        var sut = new RepositoryLinkGuard(CreateFileSystem());

        // Act
        var act = () => sut.EnsureInsideRoot(Root, Path.Combine(OutsideDirectory, "AGENTS.md"));

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void EnsureInsideRoot_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new RepositoryLinkGuard(CreateFileSystem());

        // Act
        var withoutRoot = () => sut.EnsureInsideRoot(null!, FullPath("AGENTS.md"));
        var withoutPath = () => sut.EnsureInsideRoot(Root, null!);

        // Assert
        withoutRoot.Should().Throw<ArgumentNullException>();
        withoutPath.Should().Throw<ArgumentNullException>();
    }

    private static MockFileSystem CreateFileSystem()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        fileSystem.AddDirectory(OutsideDirectory);

        return fileSystem;
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
