using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Skills;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

/// <summary>
/// Tests <see cref="SkillFolderResolver" /> on the real file system, because the mock does not follow links.
/// </summary>
public sealed class SkillFolderResolverTests : IDisposable
{
    private readonly string _temporaryFolder =
        Directory.CreateTempSubdirectory("shade-kit-skill-resolver-").FullName;

    private readonly SkillFolderResolver _sut = new SkillFolderResolver(new FileSystem());

    // The temporary folder itself can lie below a link, for example /var on macOS.
    private readonly string _base;

    public SkillFolderResolverTests()
    {
        _base = _sut.Resolve(_temporaryFolder);
    }

    public void Dispose()
    {
        Directory.Delete(_temporaryFolder, recursive: true);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_NoLink_ReturnsSamePath()
    {
        // Arrange
        var folder = CreateFolder("home/.claude/skills");

        // Act
        var resolved = _sut.Resolve(folder + Path.DirectorySeparatorChar);

        // Assert
        resolved.Should().Be(folder);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_LinkedFolder_ReturnsTarget()
    {
        // Arrange
        var target = CreateFolder("home/.agents/skills");
        var link = CreateLink("home/.claude/skills", target);

        // Act
        var resolved = _sut.Resolve(link);

        // Assert
        resolved.Should().Be(target);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_LinkedParent_ReturnsFolderBelowTarget()
    {
        // Arrange
        var target = CreateFolder("dotfiles/claude/skills");
        CreateLink("home/.claude", PathOf("dotfiles/claude"));

        // Act
        var resolved = _sut.Resolve(PathOf("home/.claude/skills"));

        // Assert
        resolved.Should().Be(target);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_ChainOfLinks_ReturnsLastTarget()
    {
        // Arrange — the target of a link lies below another link
        var target = CreateFolder("real/config/skills");
        CreateLink("dotfiles", PathOf("real"));
        CreateLink("second", PathOf("dotfiles/config"));
        CreateLink("home/.claude", PathOf("second"));

        // Act
        var resolved = _sut.Resolve(PathOf("home/.claude/skills"));

        // Assert
        resolved.Should().Be(target);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_RelativeTarget_IsRelativeToFolderOfLink()
    {
        // Arrange
        var target = CreateFolder("home/.agents/skills");
        CreateLink("home/.claude/skills", Path.Combine("..", ".agents", "skills"));

        // Act
        var resolved = _sut.Resolve(PathOf("home/.claude/skills"));

        // Assert
        resolved.Should().Be(target);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_ParentPartAfterLinkInTarget_LeavesTargetOfThatLink()
    {
        // Arrange — 'jump/..' is the folder above 'far/away', not the folder that holds 'jump'
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Not verified how Windows follows '..' behind a link in a link target.");

            return;
        }

        var target = CreateFolder("far/skills");
        CreateFolder("far/away");
        CreateLink("home/jump", PathOf("far/away"));
        CreateLink("home/skills", "jump/../skills");

        // Act
        var resolved = _sut.Resolve(PathOf("home/skills"));

        // Assert
        resolved.Should().Be(target);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_MissingParts_AreKept()
    {
        // Arrange — below a link, the parts that do not exist follow the target
        CreateFolder("dotfiles");
        CreateLink("home/.claude", PathOf("dotfiles"));

        // Act
        var belowLink = _sut.Resolve(PathOf("home/.claude/skills"));
        var withoutLink = _sut.Resolve(PathOf("home/.gemini/config/skills"));

        // Assert
        belowLink.Should().Be(PathOf("dotfiles/skills"));
        withoutLink.Should().Be(PathOf("home/.gemini/config/skills"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_BrokenLink_ReturnsMissingTarget()
    {
        // Arrange
        var link = CreateLink("home/skills", PathOf("missing/skills"));

        // Act
        var resolved = _sut.Resolve(link);

        // Assert
        resolved.Should().Be(PathOf("missing/skills"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_LinkLoop_ThrowsFileOperationException()
    {
        // Arrange
        CreateLink("home/first", PathOf("home/second"));
        CreateLink("home/second", PathOf("home/first"));

        // Act
        var act = () => _sut.Resolve(PathOf("home/first/skills"));

        // Assert
        act.Should().Throw<FileOperationException>().WithMessage($"*({PathOf("home/first/skills")})");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Resolve_FolderWithoutAccess_ThrowsFileOperationException()
    {
        // Arrange — Windows has no Unix file modes, and root may read everything
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            Assert.Skip("Needs Unix file modes and a user without root rights.");

            return;
        }

        var closed = CreateFolder("home/.claude");
        File.SetUnixFileMode(closed, UnixFileMode.None);

        try
        {
            // Act
            var act = () => _sut.Resolve(PathOf("home/.claude/skills"));

            // Assert
            act.Should().Throw<FileOperationException>();
        }
        finally
        {
            File.SetUnixFileMode(closed, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void ResolveAll_TwoFoldersAreSamePlace_ReturnsSamePathForBoth()
    {
        // Arrange
        var target = CreateFolder("home/.agents/skills");
        var link = CreateLink("home/.claude/skills", target);

        // Act
        var resolved = _sut.ResolveAll([link, target]);

        // Assert
        resolved.Should().Equal(new Dictionary<string, string> { [link] = target, [target] = target });
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_OtherSpellingInLinkTarget_ReturnsSpellingOnDisk()
    {
        // Arrange
        var folder = CreateFolder("home/.agents/skills");
        CaseInsensitiveVolume.SkipIfCaseSensitive(PathOf("home/.agents"));
        CreateLink("home/.claude/skills", PathOf("home/.Agents/Skills"));

        // Act
        var resolved = _sut.Resolve(PathOf("home/.claude/skills"));

        // Assert
        resolved.Should().Be(folder);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_OtherSpellingInPath_ReturnsSpellingOnDiskAndKeepsMissingParts()
    {
        // Arrange
        CreateFolder("home/.agents");
        CaseInsensitiveVolume.SkipIfCaseSensitive(PathOf("home"));

        // Act
        var resolved = _sut.Resolve(PathOf("HOME/.Agents/Skills"));

        // Assert
        resolved.Should().Be(PathOf("home/.agents/Skills"));
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_OtherUnicodeFormInPath_ReturnsSpellingOnDisk()
    {
        // Arrange — macOS takes a composed and a decomposed letter for the same name
        var folder = CreateFolder("J\u00fcrgen/skills");
        var otherForm = PathOf("J\u00fcrgen".Normalize(NormalizationForm.FormD) + "/skills");
        Assert.SkipUnless(Directory.Exists(otherForm), "On this volume, another Unicode form is another folder.");

        // Act
        var resolved = _sut.Resolve(otherForm);

        // Assert
        resolved.Should().Be(folder);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_OtherSpellingOnCaseSensitiveVolume_KeepsPath()
    {
        // Arrange — the mock is case-sensitive on Linux and macOS
        Assert.SkipWhen(OperatingSystem.IsWindows(), "On Windows, the mock is case-insensitive.");
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory("/home/.agents/skills");
        var sut = new SkillFolderResolver(fileSystem);

        // Act
        var resolved = sut.Resolve("/home/.Agents/skills");

        // Assert
        resolved.Should().Be("/home/.Agents/skills");
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void Resolve_FolderCannotBeListed_KeepsGivenSpelling()
    {
        // Arrange — Windows has no Unix file modes, and root may read everything
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            Assert.Skip("Needs Unix file modes and a user without root rights.");

            return;
        }

        var folder = CreateFolder("home/.claude/skills");
        var notListed = PathOf("home/.claude");
        File.SetUnixFileMode(notListed, UnixFileMode.UserExecute);

        try
        {
            // Act
            var resolved = _sut.Resolve(folder);

            // Assert
            resolved.Should().Be(folder);
        }
        finally
        {
            File.SetUnixFileMode(notListed, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-25")]
    public void Resolve_ListingFails_ThrowsFileOperationException()
    {
        // Arrange
        var inner = new MockFileSystem();
        var folder = MockUnixSupport.Path(@"C:\home\skills");
        inner.AddDirectory(folder);
        var directory = A.Fake<IDirectory>(options => options.Wrapping(inner.Directory));
        A.CallTo(() => directory.EnumerateFileSystemEntries(A<string>._)).Throws(new IOException("Device not ready."));
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(inner));
        A.CallTo(() => fileSystem.Directory).Returns(directory);
        var sut = new SkillFolderResolver(fileSystem);

        // Act
        var act = () => sut.Resolve(folder);

        // Assert
        act.Should().Throw<FileOperationException>().WithMessage("Device not ready. (*)");
    }

    private string PathOf(string relativePath)
    {
        return Path.Combine(_base, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    private string CreateFolder(string relativePath)
    {
        return Directory.CreateDirectory(PathOf(relativePath)).FullName;
    }

    private string CreateLink(string relativePath, string target)
    {
        var link = PathOf(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        Directory.CreateSymbolicLink(link, target);

        return link;
    }
}
