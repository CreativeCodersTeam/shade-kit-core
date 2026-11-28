using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

public class InitPreconditionTests
{
    [Fact]
    [Trait("Requirement", "AC-3")]
    public async Task Init_NotARepository_FailsWithNotAGitRepoAndLeavesDirectoryUnchanged()
    {
        // Arrange
        using var directory = TempDirectory.Create();
        Directory.CreateDirectory(Path.Combine(directory.Path, "docs"));
        await File.WriteAllTextAsync(Path.Combine(directory.Path, "docs", "notes.md"), "notes\n",
            TestContext.Current.CancellationToken);
        var before = CaptureSnapshot(directory.Path);

        // Act
        var result = await ShadeKitProcess.RunAsync(directory.Path, "init", "--json");

        // Assert
        ReadErrorCode(result).Should().Be(ShadeKitCodes.NotAGitRepo);
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
        CaptureSnapshot(directory.Path).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "AC-4")]
    public async Task Init_BareRepository_FailsWithBareRepoAndWritesNothing()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateBareAsync();
        var before = CaptureSnapshot(repository.Root);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        ReadErrorCode(result).Should().Be(ShadeKitCodes.BareRepo);
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
        CaptureSnapshot(repository.Root).Should().BeEquivalentTo(before);
    }

    [Fact]
    [Trait("Requirement", "AC-5")]
    public async Task Init_InsideGitDirectory_FailsWithInsideGitDirAndWritesNothing()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var before = CaptureSnapshot(repository.Root);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.GitDirectory, "init", "--json");

        // Assert
        ReadErrorCode(result).Should().Be(ShadeKitCodes.InsideGitDir);
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
        CaptureSnapshot(repository.Root).Should().BeEquivalentTo(before);
    }

    private static string? ReadErrorCode(ProcessResult result)
    {
        using var document = JsonDocument.Parse(result.StandardOutput);

        return document.RootElement.GetProperty("error").GetProperty("code").GetString();
    }

    /// <summary>
    /// Captures every file and directory below <paramref name="root"/>: relative path and, for files, the bytes.
    /// </summary>
    private static Dictionary<string, byte[]?> CaptureSnapshot(string root)
    {
        return new DirectoryInfo(root)
            .EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
            .ToDictionary(
                entry => Path.GetRelativePath(root, entry.FullName),
                entry => entry is FileInfo file ? File.ReadAllBytes(file.FullName) : null,
                StringComparer.Ordinal);
    }
}
