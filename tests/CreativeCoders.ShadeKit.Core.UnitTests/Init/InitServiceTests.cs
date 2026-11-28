using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Templates;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Init;

public class InitServiceTests
{
    private const string CliVersion = "1.2.0+abc123";

    private static readonly string RepositoryRoot = MockUnixSupport.Path(@"C:\repo");

    private static readonly string StartDirectory = MockUnixSupport.Path(@"C:\repo\src\app");

    private static readonly string[] LeadingStructurePaths = [".shadekit/config.json", ".shadekit/.gitignore"];

    private static readonly string[] TrailingStructurePaths =
        [".shadekit/features/.gitkeep", ".shadekit/discussions/.gitkeep"];

    [Fact]
    [Trait("Requirement", "NFR-1")]
    public async Task InitializeAsync_FreshRoot_ReportsRootRelativeSlashPaths()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        var templates = new EmbeddedTemplateSource();
        var sut = new InitService(CreateGitInWorkTree(RepositoryRoot), fileSystem, templates);

        // Act
        var outcome = await sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        outcome.Ok.Should().BeTrue();
        outcome.Data.Should().NotBeNull();
        outcome.Data.Root.Should().Be(RepositoryRoot);
        Path.IsPathRooted(outcome.Data.Root).Should().BeTrue();

        var expectedStructurePaths = LeadingStructurePaths
            .Concat(templates.GetTemplates().Select(template => ".shadekit/templates/" + template.RelativePath))
            .Concat(TrailingStructurePaths);
        outcome.Data.Entries.Select(entry => entry.Path).Should().StartWith(expectedStructurePaths);
        outcome.Data.Entries.Should().AllSatisfy(entry =>
        {
            entry.Path.Should().NotContain("\\");
            entry.Path.Should().NotStartWith("/");
            Path.IsPathRooted(entry.Path).Should().BeFalse(entry.Path);
            fileSystem.File.Exists(Path.Combine(RepositoryRoot, entry.Path)).Should().BeTrue(entry.Path);
        });
        fileSystem.Directory.Exists(Path.Combine(StartDirectory, ".shadekit")).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "NFR-7")]
    public async Task InitializeAsync_TemplateLeavingTemplatesDirectory_ThrowsBeforeFirstWrite()
    {
        // Arrange
        var fileSystem = new MockFileSystem();
        fileSystem.AddDirectory(StartDirectory);
        var pathsBefore = fileSystem.AllPaths.ToList();
        var templates = A.Fake<ITemplateSource>();
        A.CallTo(() => templates.GetTemplates()).Returns(
        [
            new ShippedTemplate("spec.md", "# Spec\n"u8.ToArray()),
            new ShippedTemplate("../evil.md", "evil\n"u8.ToArray())
        ]);
        var sut = new InitService(CreateGitInWorkTree(RepositoryRoot), fileSystem, templates);

        // Act
        var act = () => sut.InitializeAsync(new InitRequest(StartDirectory, CliVersion),
            TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        fileSystem.AllPaths.Should().BeEquivalentTo(pathsBefore);
    }

    private static IGitClient CreateGitInWorkTree(string root)
    {
        var git = A.Fake<IGitClient>();
        A.CallTo(() => git.IsAvailableAsync(A<CancellationToken>._)).Returns(true);
        A.CallTo(() => git.IsBareRepositoryAsync(A<string>._, A<CancellationToken>._)).Returns(false);
        A.CallTo(() => git.IsInsideGitDirAsync(A<string>._, A<CancellationToken>._)).Returns(false);
        A.CallTo(() => git.GetWorkingTreeRootAsync(A<string>._, A<CancellationToken>._)).Returns(root);

        return git;
    }
}
