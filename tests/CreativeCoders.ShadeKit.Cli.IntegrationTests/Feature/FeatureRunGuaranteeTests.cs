using System.Diagnostics;
using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Feature;

// Runs the built CLI as a child process and checks the run guarantees of the feature commands: no git side effects
// (P7), no failure because of an invalid config except for `feature new`, and no wait for input. Every `feature new`
// call uses a text source, so no test starts `gh` (NFR-9).
public class FeatureRunGuaranteeTests
{
    private const string JsonOption = "--json";

    private const string CurrentFeatureId = "a-1";

    private const string OtherFeatureId = "b-2";

    private const string ShadeKitDirectoryPrefix = ".shadekit/";

    private const string InvalidConfig = "{ \"schemaVersion\": 1, ";

    private const string PointerToCurrentFeature = """
                                                   {
                                                     "schemaVersion": 1,
                                                     "id": "a-1"
                                                   }

                                                   """;

    // Arguments and expected exit code: success runs of all six commands, the writing ones `new` and `set` in JSON and
    // text mode, two domain errors, and one usage error.
    public static TheoryData<string[], int> GitStateCases => new TheoryData<string[], int>
    {
        { ["feature", "new", "--source", "Add a CSV export", JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "new", "--source", "Add a CSV export"], ShadeKitExitCodes.Success },
        { ["feature", "current", JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "set", OtherFeatureId, JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "set", OtherFeatureId], ShadeKitExitCodes.Success },
        { ["feature", "list", JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "show", JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "show", OtherFeatureId, JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "drop", OtherFeatureId, "--yes", JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "drop", OtherFeatureId, JsonOption], ShadeKitExitCodes.Failure },
        { ["feature", "set", "unknown-id", JsonOption], ShadeKitExitCodes.Failure },
        { ["feature", "list", "--bogus", JsonOption], ShadeKitExitCodes.Usage }
    };

    // Arguments and expected exit code: every command in JSON and text mode, and the usage errors that a missing
    // required value causes, so no command prompts for it.
    public static TheoryData<string[], int> StandardInputCases => new TheoryData<string[], int>
    {
        { ["feature", "new", "--source", "Add a CSV export", JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "new", "--source", "Add a CSV export"], ShadeKitExitCodes.Success },
        { ["feature", "current", JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "current"], ShadeKitExitCodes.Success },
        { ["feature", "set", OtherFeatureId, JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "set", OtherFeatureId], ShadeKitExitCodes.Success },
        { ["feature", "list", JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "list"], ShadeKitExitCodes.Success },
        { ["feature", "show", JsonOption], ShadeKitExitCodes.Success },
        { ["feature", "show", OtherFeatureId], ShadeKitExitCodes.Success },
        { ["feature", "show", "unknown-id", JsonOption], ShadeKitExitCodes.Failure },
        { ["feature", "drop", OtherFeatureId, "--yes"], ShadeKitExitCodes.Success },
        { ["feature", "drop", OtherFeatureId, JsonOption], ShadeKitExitCodes.Failure },
        { ["feature", "drop", OtherFeatureId], ShadeKitExitCodes.Failure },
        { ["feature", "new", JsonOption], ShadeKitExitCodes.Usage },
        { ["feature", "new"], ShadeKitExitCodes.Usage },
        { ["feature", "set", JsonOption], ShadeKitExitCodes.Usage },
        { ["feature", "set"], ShadeKitExitCodes.Usage }
    };

    [Theory]
    [MemberData(nameof(GitStateCases))]
    [Trait("Requirement", "cli-feature-commands:AC-26")]
    public async Task FeatureCommands_AnyRun_LeaveGitStateUnchangedExceptShadeKitFiles(string[] args,
        int expectedExitCode)
    {
        // Arrange
        using var repository = await CreateRepositoryWithFeaturesAsync();
        // Everything except .shadekit/ is committed, including the agent files that init wrote, so the status lists
        // only the .shadekit/ files; they stay untracked, so a change to them never shows as a tracked change.
        await repository.WriteAsync("README.md", "# Readme\n");
        await repository.RunGitAsync("add", "README.md", "AGENTS.md", "CLAUDE.md");
        await repository.CommitAsync("Initial commit");
        var before = await GitStateSnapshot.CaptureAsync(repository);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.ExitCode.Should().Be(expectedExitCode, result.StandardOutput + result.StandardError);
        (await GitStateSnapshot.CaptureAsync(repository)).Should().Be(before);
        var statusLines = (await repository.RunGitAsync("status", "--porcelain=v1", "--untracked-files=all"))
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);
        statusLines.Should().NotBeEmpty()
            .And.AllSatisfy(line => line[3..].Should().StartWith(ShadeKitDirectoryPrefix));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-29")]
    public async Task FeatureCommands_InvalidConfig_OnlyNewFailsWithConfigInvalid()
    {
        // Arrange
        using var repository = await CreateRepositoryWithFeaturesAsync();
        await repository.WriteAsync(".shadekit/config.json", InvalidConfig);

        // Act
        var list = await ShadeKitProcess.RunAsync(repository.Root, "feature", "list", JsonOption);
        var current = await ShadeKitProcess.RunAsync(repository.Root, "feature", "current", JsonOption);
        var show = await ShadeKitProcess.RunAsync(repository.Root, "feature", "show", OtherFeatureId, JsonOption);
        var set = await ShadeKitProcess.RunAsync(repository.Root, "feature", "set", OtherFeatureId, JsonOption);
        var created = await ShadeKitProcess.RunAsync(repository.Root, "feature", "new", "--source",
            "Add a CSV export", JsonOption);

        // Assert
        foreach (var result in new[] { list, current, show, set })
        {
            result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
            using var document = JsonDocument.Parse(result.StandardOutput);
            document.RootElement.GetProperty("ok").GetBoolean().Should().BeTrue();
            document.RootElement.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
        }

        created.ExitCode.Should().Be(ShadeKitExitCodes.Failure, created.StandardOutput + created.StandardError);
        created.ErrorCode().Should().Be(ShadeKitCodes.ConfigInvalid);
    }

    [Theory]
    [MemberData(nameof(StandardInputCases))]
    [Trait("Requirement", "cli-feature-commands:NFR-3")]
    public async Task FeatureCommands_StandardInputOpen_CompleteWithoutReading(string[] args, int expectedExitCode)
    {
        // Arrange
        using var repository = await CreateRepositoryWithFeaturesAsync();

        // Act
        var run = await RunWithOpenStandardInputAsync(repository.Root, args);

        // Assert
        run.Exited.Should().BeTrue(
            "a command that reads standard input blocks, because the input stays open and empty");
        run.Result.ExitCode.Should().Be(expectedExitCode, run.Result.StandardOutput + run.Result.StandardError);
    }

    // Runs shade-kit like ShadeKitProcess, but keeps standard input open and empty until the process has exited or
    // ProcessRunner.Timeout has passed; then the process is killed and Exited is false.
    private static async Task<(bool Exited, ProcessResult Result)> RunWithOpenStandardInputAsync(
        string workingDirectory, string[] args)
    {
        var startInfo = ShadeKitProcess.CreateStartInfo(workingDirectory, args);
        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException("shade-kit could not be started.");

        var outputTask = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);

        bool exited;
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken))
        {
            timeout.CancelAfter(ProcessRunner.Timeout);
            try
            {
                await process.WaitForExitAsync(timeout.Token);
                exited = true;
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(TestContext.Current.CancellationToken);
                exited = false;
            }
        }

        process.StandardInput.Close();

        return (exited, new ProcessResult(process.ExitCode, await outputTask, await errorTask));
    }

    // An initialised repository with the valid features a-1 and b-2; the pointer names a-1 as the current feature.
    private static async Task<TempGitRepository> CreateRepositoryWithFeaturesAsync()
    {
        var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        try
        {
            await FeatureFixtures.WriteFeatureAsync(repository, CurrentFeatureId);
            await FeatureFixtures.WriteFeatureAsync(repository, OtherFeatureId,
                createdAt: "2026-11-29T15:00:00+01:00");
            await FeatureFixtures.WritePointerAsync(repository, PointerToCurrentFeature);

            return repository;
        }
        catch
        {
            repository.Dispose();
            throw;
        }
    }
}
