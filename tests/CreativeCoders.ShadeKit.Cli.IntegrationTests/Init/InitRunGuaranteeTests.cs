using System.Collections;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

public class InitRunGuaranteeTests
{
    private const string FreshRun = "fresh-run";

    private const string ReRun = "re-run";

    private const string MalformedAgentsMd = "malformed-agents-md";

    private const string UnknownOptionJson = "unknown-option-json";

    private const string InsideGitDirectory = "inside-git-dir";

    // The git object id of an empty blob: what `git hash-object --stdin` prints when standard input is closed.
    private const string EmptyBlobId = "e69de29bb2d1d6434b8b29ae775ad8c2e48c5391";

    private const string MalformedAgentsMdContent = "# Project\n\n<!-- shade-kit:begin -->\n## Section without end\n";

    [Theory]
    [InlineData(FreshRun, ShadeKitExitCodes.Success)]
    [InlineData(ReRun, ShadeKitExitCodes.Success)]
    [InlineData(MalformedAgentsMd, ShadeKitExitCodes.Success)]
    [InlineData(UnknownOptionJson, ShadeKitExitCodes.Usage)]
    [InlineData(InsideGitDirectory, ShadeKitExitCodes.Failure)]
    [Trait("Requirement", "AC-16")]
    public async Task Init_AnyRun_LeavesGitStateUnchanged(string scenario, int expectedExitCode)
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        await PrepareRepositoryAsync(repository, scenario);
        var before = await GitStateSnapshot.CaptureAsync(repository);

        // Act
        var result = await RunScenarioAsync(repository, scenario);

        // Assert
        result.ExitCode.Should().Be(expectedExitCode, result.StandardOutput + result.StandardError);
        (await GitStateSnapshot.CaptureAsync(repository)).Should().Be(before);
    }

    [Fact]
    [Trait("Requirement", "AC-19")]
    public async Task IntegrationSuite_Environment_RunsWithoutNetworkAndStdin()
    {
        // Arrange
        using var directory = TempDirectory.Create();
        var startInfo = ShadeKitProcess.CreateStartInfo(directory.Path, "init", "--json");
        var stdinProbe = ShadeKitProcess.CreateStartInfo(directory.Path);
        stdinProbe.FileName = "git";
        stdinProbe.ArgumentList.Clear();
        stdinProbe.ArgumentList.Add("hash-object");
        stdinProbe.ArgumentList.Add("--stdin");

        // Act
        var probeResult = await ShadeKitProcess.RunAsync(stdinProbe);

        // Assert
        startInfo.UseShellExecute.Should().BeFalse();
        startInfo.RedirectStandardInput.Should().BeTrue();
        startInfo.ArgumentList.Should().Equal(
            Path.Combine(AppContext.BaseDirectory, "shade-kit.dll"), "init", "--json");
        startInfo.Environment.Should().BeEquivalentTo(CurrentEnvironment(),
            "the child process may only inherit the environment of the test process, without network settings");
        startInfo.Environment[TempDirectory.GitCeilingDirectoriesVariable].Should().Be(TempDirectory.BasePath);

        probeResult.ExitCode.Should().Be(0, probeResult.StandardError);
        probeResult.StandardOutput.Trim().Should().Be(EmptyBlobId, "standard input must be closed right after start");
    }

    private static async Task PrepareRepositoryAsync(TempGitRepository repository, string scenario)
    {
        await WriteFileAsync(repository, "README.md", "# Readme\n");
        if (scenario == MalformedAgentsMd)
        {
            await WriteFileAsync(repository, "AGENTS.md", MalformedAgentsMdContent);
        }

        await repository.RunGitAsync("add", "--all");
        await repository.RunGitAsync("-c", "user.name=SHADE Kit Tests", "-c", "user.email=tests@example.invalid",
            "-c", "commit.gpgsign=false", "commit", "--quiet", "--no-verify", "--message", "Initial commit");

        // A modified and a staged file make the tracked status non-empty, so a change to the index would show.
        await WriteFileAsync(repository, "README.md", "# Readme\n\nChanged.\n");
        await WriteFileAsync(repository, "staged.txt", "staged\n");
        await repository.RunGitAsync("add", "staged.txt");

        if (scenario == ReRun)
        {
            var firstRun = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");
            firstRun.ExitCode.Should().Be(ShadeKitExitCodes.Success, firstRun.StandardOutput + firstRun.StandardError);
        }
    }

    private static Task<ProcessResult> RunScenarioAsync(TempGitRepository repository, string scenario)
    {
        return scenario switch
        {
            FreshRun or ReRun or MalformedAgentsMd => ShadeKitProcess.RunAsync(repository.Root, "init", "--json"),
            UnknownOptionJson => ShadeKitProcess.RunAsync(repository.Root, "init", "--bogus", "--json"),
            InsideGitDirectory => ShadeKitProcess.RunAsync(repository.GitDirectory, "init", "--json"),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown scenario.")
        };
    }

    private static Task WriteFileAsync(TempGitRepository repository, string relativePath, string content)
    {
        return File.WriteAllTextAsync(Path.Combine(repository.Root, relativePath), content,
            TestContext.Current.CancellationToken);
    }

    private static Dictionary<string, string?> CurrentEnvironment()
    {
        return Environment.GetEnvironmentVariables()
            .Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string?)entry.Value);
    }
}
