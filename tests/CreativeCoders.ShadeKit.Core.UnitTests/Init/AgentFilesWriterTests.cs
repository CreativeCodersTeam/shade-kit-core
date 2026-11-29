using System.IO.Abstractions.TestingHelpers;
using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.AgentFiles;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Init;

public class AgentFilesWriterTests
{
    private const string AgentsMdPath = "AGENTS.md";

    private const string ClaudeMdPath = "CLAUDE.md";

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly string AgentsMdFullPath = Path.Combine(Root, AgentsMdPath);

    private static readonly string ClaudeMdFullPath = Path.Combine(Root, ClaudeMdPath);

    private static readonly DateTime FixedPastWriteTime = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private static readonly byte[] Utf8Bom = Encoding.UTF8.Preamble.ToArray();

    [Fact]
    [Trait("Requirement", "FR-12")]
    public void WriteAgentsMd_Missing_CreatesFileWithOnlySection()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(AgentsMdPath, EntryResult.Created), Warning: null));
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should().Equal(Utf8(ManagedSection.Text + "\n"));
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    public void WriteAgentsMd_OutdatedSection_ReplacesSectionAndReportsUpdated()
    {
        // Arrange
        const string prefix = "# Project\n\n";
        const string suffix = "\n\nKeep me.\n";
        var content = prefix + ManagedSection.BeginMarker + "\nold\n" + ManagedSection.EndMarker + suffix;
        var fileSystem = CreateRootWithAgentsMd(Utf8(content));
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(AgentsMdPath, EntryResult.Updated), Warning: null));
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should().Equal(Utf8(prefix + ManagedSection.Text + suffix));
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    public void WriteAgentsMd_CurrentSection_DoesNotWriteAndReportsUnchanged()
    {
        // Arrange
        var content = Utf8("# Project\n\n" + ManagedSection.Text + "\n");
        var fileSystem = CreateRootWithAgentsMd(content);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(AgentsMdPath, EntryResult.Unchanged), Warning: null));
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should().Equal(content);
        fileSystem.File.GetLastWriteTimeUtc(AgentsMdFullPath).Should().Be(FixedPastWriteTime);
    }

    [Theory]
    [Trait("Requirement", "FR-18")]
    [InlineData("", "")]
    [InlineData("# Project\n", "# Project\n\n")]
    [InlineData("# Project", "# Project\n\n")]
    public void WriteAgentsMd_NoMarkers_AppendsSectionAndReportsUpdated(string content, string expectedPrefix)
    {
        // Arrange
        var fileSystem = CreateRootWithAgentsMd(Utf8(content));
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(AgentsMdPath, EntryResult.Updated), Warning: null));
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should()
            .Equal(Utf8(expectedPrefix + ManagedSection.Text + "\n"));
    }

    [Theory]
    [Trait("Requirement", "FR-19")]
    [InlineData("# Project\n<!-- shade-kit:begin -->\n")]
    [InlineData("# Project\n<!-- shade-kit:end -->\n")]
    [InlineData("# Project\n<!-- shade-kit:end -->\n<!-- shade-kit:begin -->\n")]
    [InlineData("<!-- shade-kit:begin -->\n<!-- shade-kit:end -->\n<!-- shade-kit:begin -->\n<!-- shade-kit:end -->\n")]
    public void WriteAgentsMd_MalformedMarkers_LeavesFileUntouchedAndWarns(string content)
    {
        // Arrange
        var bytes = Utf8(content);
        var fileSystem = CreateRootWithAgentsMd(bytes);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        result.Entry.Should().Be(new InitEntry(AgentsMdPath, EntryResult.Skipped));
        result.Warning.Should().NotBeNull();
        result.Warning.Code.Should().Be(ShadeKitCodes.ManagedSectionMalformed);
        result.Warning.Message.Should().Contain(AgentsMdPath);
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should().Equal(bytes);
        fileSystem.File.GetLastWriteTimeUtc(AgentsMdFullPath).Should().Be(FixedPastWriteTime);
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    public void WriteAgentsMd_Utf8Bom_KeepsBomAndContentOutsideSection()
    {
        // Arrange
        const string text = "# Project with umlauts: äöü\n";
        var fileSystem = CreateRootWithAgentsMd([.. Utf8Bom, .. Utf8(text)]);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        result.Entry.Result.Should().Be(EntryResult.Updated);
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should()
            .Equal([.. Utf8Bom, .. Utf8(text + "\n" + ManagedSection.Text + "\n")]);
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    public void WriteAgentsMd_Utf8BomAndCurrentSection_ReportsUnchanged()
    {
        // Arrange
        byte[] content = [.. Utf8Bom, .. Utf8(ManagedSection.Text + "\n")];
        var fileSystem = CreateRootWithAgentsMd(content);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        result.Entry.Result.Should().Be(EntryResult.Unchanged);
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should().Equal(content);
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    public void WriteAgentsMd_Utf8BomAndCrLfOutdatedSection_KeepsBomAndReplacesInCrLf()
    {
        // Arrange
        const string prefix = "# Project\r\n\r\n";
        const string suffix = "\r\nKeep me.\r\n";
        var content = prefix + ManagedSection.BeginMarker + "\r\nold\r\n" + ManagedSection.EndMarker + suffix;
        var fileSystem = CreateRootWithAgentsMd([.. Utf8Bom, .. Utf8(content)]);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        result.Entry.Result.Should().Be(EntryResult.Updated);
        var crLfSection = ManagedSection.Text.Replace("\n", "\r\n", StringComparison.Ordinal);
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should()
            .Equal([.. Utf8Bom, .. Utf8(prefix + crLfSection + suffix)]);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public void WriteAgentsMd_OnlyUtf8Bom_AppendsSectionAfterBom()
    {
        // Arrange
        var fileSystem = CreateRootWithAgentsMd(Utf8Bom);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        result.Entry.Result.Should().Be(EntryResult.Updated);
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should().Equal([.. Utf8Bom, .. Utf8(ManagedSection.Text + "\n")]);
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public void WriteAgentsMd_Utf8BomAndMalformedMarkers_LeavesFileUntouched()
    {
        // Arrange
        byte[] content = [.. Utf8Bom, .. Utf8("# Project\n" + ManagedSection.BeginMarker + "\n")];
        var fileSystem = CreateRootWithAgentsMd(content);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        result.Entry.Result.Should().Be(EntryResult.Skipped);
        result.Warning.Should().NotBeNull();
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should().Equal(content);
        fileSystem.File.GetLastWriteTimeUtc(AgentsMdFullPath).Should().Be(FixedPastWriteTime);
    }

    [Fact]
    [Trait("Requirement", "FR-24")]
    public void WriteAgentsMd_InvalidUtf8_ThrowsAndLeavesFileUntouched()
    {
        // Arrange
        byte[] content = [.. Utf8("# Project\n"), 0xC3, 0x28, .. Utf8("\n")];
        var fileSystem = CreateRootWithAgentsMd(content);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        act.Should().Throw<FileOperationException>()
            .WithMessage("AGENTS.md is not valid UTF-8, so its managed section cannot be updated. (AGENTS.md)")
            .WithInnerException<IOException>()
            .WithInnerException<DecoderFallbackException>();
        fileSystem.File.ReadAllBytes(AgentsMdFullPath).Should().Equal(content);
        fileSystem.File.GetLastWriteTimeUtc(AgentsMdFullPath).Should().Be(FixedPastWriteTime);
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void WriteAgentsMd_LinkToOutsideRoot_ThrowsAndLeavesTargetUntouched()
    {
        // Arrange
        var outsideFullPath = MockUnixSupport.Path(@"C:\outside.txt");
        var outsideContent = Utf8("outside\n");
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        fileSystem.AddFile(outsideFullPath, new MockFileData(outsideContent) { LastWriteTime = FixedPastWriteTime });
        fileSystem.File.CreateSymbolicLink(AgentsMdFullPath, outsideFullPath);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => AgentFilesWriter.WriteAgentsMd(files);

        // Assert
        act.Should().Throw<FileOperationException>()
            .WithMessage("'AGENTS.md' is a link to a path outside the repository root. (AGENTS.md)")
            .Which.RelativePath.Should().Be("AGENTS.md");
        fileSystem.File.ReadAllBytes(outsideFullPath).Should().Equal(outsideContent);
        fileSystem.File.GetLastWriteTimeUtc(outsideFullPath).Should().Be(FixedPastWriteTime);
    }

    [Fact]
    public void WriteAgentsMd_NullFiles_ThrowsArgumentNullException()
    {
        // Arrange — no files are given

        // Act
        var act = () => AgentFilesWriter.WriteAgentsMd(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("files");
    }

    [Fact]
    [Trait("Requirement", "FR-13")]
    public void WriteClaudeMd_ExistingWithoutImport_AppliesSection()
    {
        // Arrange
        const string content = "# Claude\n\nProject notes.\n";
        var fileSystem = CreateRootWithFile(ClaudeMdFullPath, Utf8(content));
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(ClaudeMdPath, EntryResult.Updated), Warning: null));
        fileSystem.File.ReadAllBytes(ClaudeMdFullPath).Should()
            .Equal(Utf8(content + "\n" + ManagedSection.Text + "\n"));
    }

    public static TheoryData<string, EntryResult, string> ImportLineCases =>
        new TheoryData<string, EntryResult, string>
        {
            { "@AGENTS.md\n", EntryResult.Skipped, "@AGENTS.md\n" },
            { "# Claude\n\n  @AGENTS.md  \n", EntryResult.Skipped, "# Claude\n\n  @AGENTS.md  \n" },
            {
                "# Claude\r\n\r\n\t@AGENTS.md\r\nMore notes.\r\n", EntryResult.Skipped,
                "# Claude\r\n\r\n\t@AGENTS.md\r\nMore notes.\r\n"
            },
            { "@AGENTS.md", EntryResult.Skipped, "@AGENTS.md" },
            { "see @AGENTS.md\n", EntryResult.Updated, "see @AGENTS.md\n\n" + ManagedSection.Text + "\n" },
            { "@AGENTS.md.\n", EntryResult.Updated, "@AGENTS.md.\n\n" + ManagedSection.Text + "\n" },
            { "@agents.md\n", EntryResult.Updated, "@agents.md\n\n" + ManagedSection.Text + "\n" }
        };

    [Theory]
    [Trait("Requirement", "FR-14")]
    [MemberData(nameof(ImportLineCases))]
    public void WriteClaudeMd_ImportLine_SkipsFile(string content, EntryResult expectedResult, string expectedContent)
    {
        // Arrange
        var fileSystem = CreateRootWithFile(ClaudeMdFullPath, Utf8(content));
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(ClaudeMdPath, expectedResult), Warning: null));
        fileSystem.File.ReadAllBytes(ClaudeMdFullPath).Should().Equal(Utf8(expectedContent));
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public void WriteClaudeMd_ImportLine_DoesNotWriteFile()
    {
        // Arrange
        var content = Utf8("# Claude\n\n@AGENTS.md\n");
        var fileSystem = CreateRootWithFile(ClaudeMdFullPath, content);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        result.Entry.Result.Should().Be(EntryResult.Skipped);
        fileSystem.File.ReadAllBytes(ClaudeMdFullPath).Should().Equal(content);
        fileSystem.File.GetLastWriteTimeUtc(ClaudeMdFullPath).Should().Be(FixedPastWriteTime);
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public void WriteClaudeMd_Utf8BomBeforeImportLine_SkipsFile()
    {
        // Arrange
        byte[] content = [.. Utf8Bom, .. Utf8("@AGENTS.md\n")];
        var fileSystem = CreateRootWithFile(ClaudeMdFullPath, content);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(ClaudeMdPath, EntryResult.Skipped), Warning: null));
        fileSystem.File.ReadAllBytes(ClaudeMdFullPath).Should().Equal(content);
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public void WriteClaudeMd_ImportLineAndMalformedMarkers_SkipsWithoutWarning()
    {
        // Arrange
        var content = Utf8("@AGENTS.md\n" + ManagedSection.BeginMarker + "\n");
        var fileSystem = CreateRootWithFile(ClaudeMdFullPath, content);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(ClaudeMdPath, EntryResult.Skipped), Warning: null));
        fileSystem.File.ReadAllBytes(ClaudeMdFullPath).Should().Equal(content);
    }

    [Fact]
    [Trait("Requirement", "FR-13")]
    public void WriteClaudeMd_CurrentSectionWithoutImport_ReportsUnchanged()
    {
        // Arrange
        var content = Utf8("# Claude\n\n" + ManagedSection.Text + "\n");
        var fileSystem = CreateRootWithFile(ClaudeMdFullPath, content);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(ClaudeMdPath, EntryResult.Unchanged), Warning: null));
        fileSystem.File.ReadAllBytes(ClaudeMdFullPath).Should().Equal(content);
        fileSystem.File.GetLastWriteTimeUtc(ClaudeMdFullPath).Should().Be(FixedPastWriteTime);
    }

    [Fact]
    [Trait("Requirement", "FR-13")]
    public void WriteClaudeMd_OutdatedSectionWithoutImport_ReplacesSection()
    {
        // Arrange
        const string prefix = "# Claude\n\n";
        const string suffix = "\n\nKeep me.\n";
        var content = prefix + ManagedSection.BeginMarker + "\nold\n" + ManagedSection.EndMarker + suffix;
        var fileSystem = CreateRootWithFile(ClaudeMdFullPath, Utf8(content));
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(ClaudeMdPath, EntryResult.Updated), Warning: null));
        fileSystem.File.ReadAllBytes(ClaudeMdFullPath).Should().Equal(Utf8(prefix + ManagedSection.Text + suffix));
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public void WriteClaudeMd_MalformedMarkersWithoutImport_LeavesFileUntouchedAndWarns()
    {
        // Arrange
        var content = Utf8("# Claude\n" + ManagedSection.EndMarker + "\n");
        var fileSystem = CreateRootWithFile(ClaudeMdFullPath, content);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        result.Entry.Should().Be(new InitEntry(ClaudeMdPath, EntryResult.Skipped));
        result.Warning.Should().NotBeNull();
        result.Warning.Code.Should().Be(ShadeKitCodes.ManagedSectionMalformed);
        result.Warning.Message.Should().StartWith(ClaudeMdPath).And.NotContain(AgentsMdPath);
        fileSystem.File.ReadAllBytes(ClaudeMdFullPath).Should().Equal(content);
        fileSystem.File.GetLastWriteTimeUtc(ClaudeMdFullPath).Should().Be(FixedPastWriteTime);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public void WriteClaudeMd_Missing_CreatesImportLineOnly()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var result = AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        result.Should().Be(new AgentFileResult(new InitEntry(ClaudeMdPath, EntryResult.Created), Warning: null));
        fileSystem.File.ReadAllBytes(ClaudeMdFullPath).Should().Equal(Utf8("@AGENTS.md\n"));
    }

    [Fact]
    [Trait("Requirement", "FR-24")]
    public void WriteClaudeMd_InvalidUtf8_ThrowsAndLeavesFileUntouched()
    {
        // Arrange
        byte[] content = [.. Utf8("# Claude\n"), 0xFF, .. Utf8("\n")];
        var fileSystem = CreateRootWithFile(ClaudeMdFullPath, content);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        act.Should().Throw<FileOperationException>()
            .WithMessage("CLAUDE.md is not valid UTF-8, so its managed section cannot be updated. (CLAUDE.md)")
            .Which.RelativePath.Should().Be("CLAUDE.md");
        fileSystem.File.ReadAllBytes(ClaudeMdFullPath).Should().Equal(content);
        fileSystem.File.GetLastWriteTimeUtc(ClaudeMdFullPath).Should().Be(FixedPastWriteTime);
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void WriteClaudeMd_LinkToOutsideRoot_ThrowsAndLeavesTargetUntouched()
    {
        // Arrange
        var outsideFullPath = MockUnixSupport.Path(@"C:\outside.md");
        var outsideContent = Utf8("# Outside\n");
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        fileSystem.AddFile(outsideFullPath, new MockFileData(outsideContent) { LastWriteTime = FixedPastWriteTime });
        fileSystem.File.CreateSymbolicLink(ClaudeMdFullPath, outsideFullPath);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => AgentFilesWriter.WriteClaudeMd(files);

        // Assert
        act.Should().Throw<FileOperationException>()
            .WithMessage("'CLAUDE.md' is a link to a path outside the repository root. (CLAUDE.md)")
            .Which.RelativePath.Should().Be("CLAUDE.md");
        fileSystem.File.ReadAllBytes(outsideFullPath).Should().Equal(outsideContent);
        fileSystem.File.GetLastWriteTimeUtc(outsideFullPath).Should().Be(FixedPastWriteTime);
    }

    [Fact]
    public void WriteClaudeMd_NullFiles_ThrowsArgumentNullException()
    {
        // Arrange — no files are given

        // Act
        var act = () => AgentFilesWriter.WriteClaudeMd(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("files");
    }

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    private static MockFileSystem CreateRootWithAgentsMd(byte[] content)
    {
        return CreateRootWithFile(AgentsMdFullPath, content);
    }

    private static MockFileSystem CreateRootWithFile(string fullPath, byte[] content)
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);
        fileSystem.AddFile(fullPath, new MockFileData(content) { LastWriteTime = FixedPastWriteTime });

        return fileSystem;
    }
}
