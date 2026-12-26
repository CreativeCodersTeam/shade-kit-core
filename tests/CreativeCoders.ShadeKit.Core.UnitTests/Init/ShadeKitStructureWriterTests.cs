using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Templates;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Init;

public class ShadeKitStructureWriterTests
{
    private const string CliVersion = "1.2.0";

    private const string ExpectedConfigJson = """
                                              {
                                                "schemaVersion": 1,
                                                "defaultProfile": "feature",
                                                "trackers": {
                                                  "github.com": "gh"
                                                },
                                                "report": "ask",
                                                "coverageThreshold": null,
                                                "initializedWith": "1.2.0",
                                                "reviewSkill": null,
                                                "simplifySkill": null
                                              }

                                              """;

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    // FR-7, in the order of data.entries (spec cli-init-command §6.5, decision P-1): files only, no directories.
    private static readonly string[] ExpectedStructurePaths =
    [
        ".shadekit/config.json",
        ".shadekit/.gitignore",
        ".shadekit/templates/spec.md",
        ".shadekit/templates/research.md",
        ".shadekit/templates/diagnosis.md",
        ".shadekit/templates/plan.md",
        ".shadekit/templates/review.md",
        ".shadekit/templates/verification.md",
        ".shadekit/templates/report.md",
        ".shadekit/templates/discussion.md",
        ".shadekit/templates/checks/definition-of-ready.md",
        ".shadekit/templates/checks/definition-of-done.md",
        ".shadekit/features/.gitkeep",
        ".shadekit/discussions/.gitkeep"
    ];

    [Fact]
    [Trait("Requirement", "FR-7")]
    public void Write_EmptyRoot_CreatesEveryStructurePath()
    {
        // Arrange
        var fileSystem = CreateEmptyRoot();
        var templates = new EmbeddedTemplateSource().GetTemplates();
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var entries = ShadeKitStructureWriter.Write(files, templates, CliVersion);

        // Assert
        entries.Should().Equal(ExpectedStructurePaths.Select(path => new InitEntry(path, EntryResult.Created)));
        foreach (var path in ExpectedStructurePaths)
        {
            fileSystem.File.Exists(FullPath(path)).Should().BeTrue(path);
        }

        foreach (var template in templates)
        {
            fileSystem.File.ReadAllBytes(FullPath(".shadekit/templates/" + template.RelativePath)).Should()
                .Equal(template.Content.ToArray(), template.RelativePath);
        }

        fileSystem.File.ReadAllText(FullPath(".shadekit/config.json")).Should().Be(ExpectedConfigJson);
        fileSystem.File.ReadAllText(FullPath(".shadekit/.gitignore")).Should().Be("features/current-feature.json\n");
        fileSystem.File.ReadAllBytes(FullPath(".shadekit/features/.gitkeep")).Should().BeEmpty();
        fileSystem.File.ReadAllBytes(FullPath(".shadekit/discussions/.gitkeep")).Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public void Write_ExistingPaths_SkipsThemAndCreatesMissing()
    {
        // Arrange
        var fileSystem = CreateEmptyRoot();
        var existing = new Dictionary<string, byte[]>
        {
            [".shadekit/config.json"] = "{ \"schemaVersion\": 1, \"team\": true }\r\n"u8.ToArray(),
            [".shadekit/templates/spec.md"] = "# Our own spec template\n"u8.ToArray(),
            [".shadekit/features/.gitkeep"] = "keep\n"u8.ToArray()
        };
        foreach (var (path, content) in existing)
        {
            fileSystem.AddFile(FullPath(path), new MockFileData(content));
        }

        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var entries = ShadeKitStructureWriter.Write(files, new EmbeddedTemplateSource().GetTemplates(), CliVersion);

        // Assert
        entries.Should().Equal(ExpectedStructurePaths.Select(path =>
            new InitEntry(path, existing.ContainsKey(path) ? EntryResult.Skipped : EntryResult.Created)));
        foreach (var (path, content) in existing)
        {
            fileSystem.File.ReadAllBytes(FullPath(path)).Should().Equal(content, path);
        }

        foreach (var path in ExpectedStructurePaths)
        {
            fileSystem.File.Exists(FullPath(path)).Should().BeTrue(path);
        }
    }

    [Fact]
    public void Write_SecondRun_SkipsEveryPathAndChangesNothing()
    {
        // Arrange
        var fileSystem = CreateEmptyRoot();
        var templates = new EmbeddedTemplateSource().GetTemplates();
        var files = new RepositoryFiles(fileSystem, Root);
        ShadeKitStructureWriter.Write(files, templates, CliVersion);
        var before = FileSystemSnapshot.Capture(fileSystem);

        // Act
        var entries = ShadeKitStructureWriter.Write(files, templates, "9.9.9");

        // Assert
        entries.Should().Equal(ExpectedStructurePaths.Select(path => new InitEntry(path, EntryResult.Skipped)));
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    public void Write_DirectoryAtFilePath_SkipsIt()
    {
        // Arrange
        var fileSystem = CreateEmptyRoot();
        fileSystem.AddDirectory(FullPath(".shadekit/features/.gitkeep"));
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var entries = ShadeKitStructureWriter.Write(files, new EmbeddedTemplateSource().GetTemplates(), CliVersion);

        // Assert
        entries.Should().ContainSingle(entry => entry.Result == EntryResult.Skipped)
            .Which.Path.Should().Be(".shadekit/features/.gitkeep");
        fileSystem.Directory.Exists(FullPath(".shadekit/features/.gitkeep")).Should().BeTrue();
    }

    [Fact]
    [Trait("Requirement", "FR-11")]
    public void Write_InvalidExistingConfig_LeavesItUnchangedWithoutDiagnostics()
    {
        // Arrange
        var fileSystem = CreateEmptyRoot();
        var invalidConfig = "{ this is not json\n"u8.ToArray();
        // FileShare.None makes every attempt to open the file fail, so the test also proves it is never read.
        fileSystem.AddFile(FullPath(".shadekit/config.json"),
            new MockFileData(invalidConfig) { AllowedFileShare = FileShare.None });
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => ShadeKitStructureWriter.Write(files, new EmbeddedTemplateSource().GetTemplates(), CliVersion);

        // Assert
        var entries = act.Should().NotThrow().Subject;
        entries.Should().ContainSingle(entry => entry.Path == ".shadekit/config.json")
            .Which.Result.Should().Be(EntryResult.Skipped);
        fileSystem.GetFile(FullPath(".shadekit/config.json")).Contents.Should().Equal(invalidConfig);
    }

    [Fact]
    [Trait("Requirement", "NFR-4")]
    public void Write_EmptyRoot_WritesUtf8WithoutBomAndLf()
    {
        // Arrange
        var fileSystem = CreateEmptyRoot();
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var entries = ShadeKitStructureWriter.Write(files, new EmbeddedTemplateSource().GetTemplates(), CliVersion);

        // Assert
        entries.Should().NotBeEmpty();
        foreach (var entry in entries)
        {
            var bytes = fileSystem.File.ReadAllBytes(FullPath(entry.Path));
            bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble).Should().BeFalse(entry.Path);
            bytes.Should().NotContain((byte)'\r', entry.Path);
            var decode = () => new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes);
            decode.Should().NotThrow(entry.Path);
        }

        var config = fileSystem.File.ReadAllText(FullPath(".shadekit/config.json"));
        config.Should().EndWith("}\n");
        config.Split('\n')[1].Should().StartWith("  \"").And.NotStartWith("   ");
    }

    [Theory]
    [Trait("Requirement", "NFR-7")]
    [InlineData("../evil.md")]
    [InlineData("checks/../../evil.md")]
    [InlineData("../../evil.md")]
    [InlineData("../../../evil.md")]
    [InlineData("../templates-evil/evil.md")]
    [InlineData("")]
    [InlineData("checks/..")]
    public void Write_TemplatePathLeavingTemplatesDirectory_IsRejectedBeforeFirstWrite(string templatePath)
    {
        // Arrange
        var fileSystem = CreateEmptyRoot();
        var before = FileSystemSnapshot.Capture(fileSystem);
        IReadOnlyList<ShippedTemplate> templates =
        [
            new ShippedTemplate("spec.md", "# Spec\n"u8.ToArray()),
            new ShippedTemplate(templatePath, "evil\n"u8.ToArray())
        ];
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => ShadeKitStructureWriter.Write(files, templates, CliVersion);

        // Assert
        act.Should().Throw<InvalidOperationException>();
        FileSystemSnapshot.Capture(fileSystem).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public void Write_ShadeKitDirectoryLinkToOutsideRoot_ThrowsAtFirstFileAndCreatesNothingOutside()
    {
        // Arrange
        var fileSystem = CreateEmptyRoot();
        var outsideDirectory = MockUnixSupport.Path(@"C:\outside");
        fileSystem.AddDirectory(outsideDirectory);
        fileSystem.Directory.CreateSymbolicLink(FullPath(".shadekit"), outsideDirectory);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => ShadeKitStructureWriter.Write(files, new EmbeddedTemplateSource().GetTemplates(), CliVersion);

        // Assert
        var exception = act.Should().Throw<FileOperationException>().Which;
        exception.Path.Should().Be(".shadekit/config.json");
        exception.InnerException.Should().BeOfType<IOException>()
            .Which.Message.Should().Be("'.shadekit' is a link to a path outside the repository root.");
        fileSystem.Directory.EnumerateFileSystemEntries(outsideDirectory).Should().BeEmpty();
    }

    [Fact]
    public void Write_FileAppearsAfterExistenceCheck_DoesNotOverwriteIt()
    {
        // Arrange
        var mockFileSystem = CreateEmptyRoot();
        var configPath = FullPath(".shadekit/config.json");
        var concurrentContent = "{ \"written\": \"concurrently\" }\n"u8.ToArray();
        mockFileSystem.AddFile(configPath, new MockFileData(concurrentContent));
        // The existence check misses the file, as if another process created it right after the check.
        var file = A.Fake<IFile>(options => options.Wrapping(mockFileSystem.File));
        A.CallTo(() => file.Exists(configPath)).Returns(false);
        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(mockFileSystem));
        A.CallTo(() => fileSystem.File).Returns(file);
        var files = new RepositoryFiles(fileSystem, Root);

        // Act
        var act = () => ShadeKitStructureWriter.Write(files, new EmbeddedTemplateSource().GetTemplates(), CliVersion);

        // Assert
        act.Should().Throw<IOException>();
        mockFileSystem.GetFile(configPath).Contents.Should().Equal(concurrentContent);
    }

    [Fact]
    public void Write_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange
        var files = new RepositoryFiles(CreateEmptyRoot(), Root);
        IReadOnlyList<ShippedTemplate> templates = [];

        // Act
        var withoutFiles = () => ShadeKitStructureWriter.Write(null!, templates, CliVersion);
        var withoutTemplates = () => ShadeKitStructureWriter.Write(files, null!, CliVersion);
        var withoutVersion = () => ShadeKitStructureWriter.Write(files, templates, null!);

        // Assert
        withoutFiles.Should().Throw<ArgumentNullException>().WithParameterName("files");
        withoutTemplates.Should().Throw<ArgumentNullException>();
        withoutVersion.Should().Throw<ArgumentNullException>();
    }

    private static MockFileSystem CreateEmptyRoot()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(Root);

        return fileSystem;
    }

    private static string FullPath(string relativePath)
    {
        return ShadeKitPaths.Resolve(Root, relativePath);
    }
}
