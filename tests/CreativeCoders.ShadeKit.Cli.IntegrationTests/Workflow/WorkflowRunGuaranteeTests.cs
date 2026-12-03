using System.Diagnostics;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Workflow;

// Runs the built CLI as a child process and checks the run guarantees of `step done`, `plan approve`, `phase enter`,
// and `status`: no git side effects (P7, AC-25) and no wait for input (NFR-3).
public class WorkflowRunGuaranteeTests
{
    private const string JsonOption = "--json";

    private const string FeatureId = "a-1";

    private const string FeatureFolder = $".shadekit/features/{FeatureId}";

    private const string ShadeKitDirectoryPrefix = ".shadekit/";

    private const string PointerToFeature = """
                                            {
                                              "schemaVersion": 1,
                                              "id": "a-1"
                                            }

                                            """;

    // The setups of CreateRepositoryAsync.
    private const string Pointer = "pointer";

    private const string Branch = "branch";

    private const string NoCurrentFeature = "no-current-feature";

    private const string NoGitUser = "no-git-user";

    private const string NotInitialized = "not-initialized";

    private static readonly string[] ImplementStepsUntilPlan = ["create-spec", "create-dev-plan"];

    private static readonly string[] AllImplementSteps = ["create-spec", "create-dev-plan", "implement-dev-plan"];

    // How the current feature a-1 is resolved (Pointer, Branch, NoCurrentFeature, NoGitUser, NotInitialized), its
    // phase, its completed steps, its planApproved, the arguments, the expected exit code, and the expected error
    // code of a JSON failure (null for a success or a text-mode run): a success run of every command and of every
    // phase transition in JSON and text mode, the FR-26 reset, runs without a git user and with branch resolution, one
    // domain error per command, a missing .shadekit/config.json, and one usage error.
    public static TheoryData<string, string, string[], bool, string[], int, string?> GitStateCases =>
        new TheoryData<string, string, string[], bool, string[], int, string?>
        {
            { Pointer, "new", [], false, ["phase", "enter", "spec", JsonOption], ShadeKitExitCodes.Success, null },
            { Pointer, "new", [], false, ["phase", "enter", "spec"], ShadeKitExitCodes.Success, null },
            {
                Pointer, "spec", ["create-spec"], false, ["phase", "enter", "implement", JsonOption],
                ShadeKitExitCodes.Success, null
            },
            {
                Pointer, "implement", [.. AllImplementSteps], true, ["phase", "enter", "done", JsonOption],
                ShadeKitExitCodes.Success, null
            },
            {
                Pointer, "implement", [.. AllImplementSteps], true, ["phase", "enter", "done"],
                ShadeKitExitCodes.Success, null
            },
            { Pointer, "spec", [], false, ["step", "done", "research", JsonOption], ShadeKitExitCodes.Success, null },
            { Pointer, "spec", [], false, ["step", "done", "research"], ShadeKitExitCodes.Success, null },
            {
                Pointer, "implement", [.. ImplementStepsUntilPlan], true,
                ["step", "done", "create-dev-plan", JsonOption], ShadeKitExitCodes.Success, null
            },
            {
                Pointer, "implement", [.. ImplementStepsUntilPlan], true,
                ["step", "done", "implement-dev-plan", JsonOption], ShadeKitExitCodes.Success, null
            },
            {
                Pointer, "implement", [.. ImplementStepsUntilPlan], false, ["plan", "approve", JsonOption],
                ShadeKitExitCodes.Success, null
            },
            {
                Pointer, "implement", [.. ImplementStepsUntilPlan], false, ["plan", "approve"],
                ShadeKitExitCodes.Success, null
            },
            { Pointer, "spec", ["research"], false, ["status", JsonOption], ShadeKitExitCodes.Success, null },
            { Pointer, "spec", ["research"], false, ["status"], ShadeKitExitCodes.Success, null },
            { Branch, "new", [], false, ["phase", "enter", "spec", JsonOption], ShadeKitExitCodes.Success, null },
            { Branch, "spec", [], false, ["status", JsonOption], ShadeKitExitCodes.Success, null },
            { NoGitUser, "new", [], false, ["phase", "enter", "spec", JsonOption], ShadeKitExitCodes.Success, null },
            { NoGitUser, "spec", [], false, ["step", "done", "research"], ShadeKitExitCodes.Success, null },
            {
                Pointer, "new", [], false, ["phase", "enter", "done", JsonOption], ShadeKitExitCodes.Failure,
                ShadeKitCodes.PhaseTransitionInvalid
            },
            { Pointer, "new", [], false, ["phase", "enter", "done"], ShadeKitExitCodes.Failure, null },
            {
                Pointer, "new", [], false, ["step", "done", "create-spec", JsonOption], ShadeKitExitCodes.Failure,
                ShadeKitCodes.StepNotAllowed
            },
            {
                Pointer, "spec", [], false, ["plan", "approve", JsonOption], ShadeKitExitCodes.Failure,
                ShadeKitCodes.WrongPhase
            },
            {
                NoCurrentFeature, "new", [], false, ["status", JsonOption], ShadeKitExitCodes.Failure,
                ShadeKitCodes.NoCurrentFeature
            },
            {
                NotInitialized, "new", [], false, ["phase", "enter", "spec", JsonOption], ShadeKitExitCodes.Failure,
                ShadeKitCodes.NotInitialized
            },
            {
                Pointer, "new", [], false, ["phase", "enter", "new", JsonOption], ShadeKitExitCodes.Usage,
                ShadeKitCodes.UsageError
            }
        };

    // The same setup as GitStateCases, the arguments, and the expected exit code: every command in JSON and text
    // mode, one domain error per command, and the usage errors that a missing, invalid, or extra value causes, so no
    // command prompts for a value.
    public static TheoryData<string, string, string[], bool, string[], int> StandardInputCases =>
        new TheoryData<string, string, string[], bool, string[], int>
        {
            { Pointer, "new", [], false, ["phase", "enter", "spec", JsonOption], ShadeKitExitCodes.Success },
            { Pointer, "new", [], false, ["phase", "enter", "spec"], ShadeKitExitCodes.Success },
            {
                Pointer, "implement", [.. AllImplementSteps], true, ["phase", "enter", "done"],
                ShadeKitExitCodes.Success
            },
            { Pointer, "spec", [], false, ["step", "done", "research", JsonOption], ShadeKitExitCodes.Success },
            { Pointer, "spec", [], false, ["step", "done", "research"], ShadeKitExitCodes.Success },
            {
                Pointer, "implement", [.. ImplementStepsUntilPlan], true, ["step", "done", "create-dev-plan"],
                ShadeKitExitCodes.Success
            },
            {
                Pointer, "implement", [.. ImplementStepsUntilPlan], false, ["plan", "approve", JsonOption],
                ShadeKitExitCodes.Success
            },
            {
                Pointer, "implement", [.. ImplementStepsUntilPlan], false, ["plan", "approve"],
                ShadeKitExitCodes.Success
            },
            { Pointer, "spec", ["research"], false, ["status", JsonOption], ShadeKitExitCodes.Success },
            { Pointer, "spec", ["research"], false, ["status"], ShadeKitExitCodes.Success },
            { Branch, "spec", [], false, ["status"], ShadeKitExitCodes.Success },
            { NoGitUser, "new", [], false, ["phase", "enter", "spec"], ShadeKitExitCodes.Success },
            { NoGitUser, "spec", [], false, ["step", "done", "research", JsonOption], ShadeKitExitCodes.Success },
            { Pointer, "new", [], false, ["phase", "enter", "done", JsonOption], ShadeKitExitCodes.Failure },
            { Pointer, "new", [], false, ["step", "done", "create-spec"], ShadeKitExitCodes.Failure },
            { Pointer, "spec", [], false, ["plan", "approve", JsonOption], ShadeKitExitCodes.Failure },
            { NoCurrentFeature, "new", [], false, ["status"], ShadeKitExitCodes.Failure },
            { NotInitialized, "new", [], false, ["status"], ShadeKitExitCodes.Failure },
            { Pointer, "new", [], false, ["step", "done", JsonOption], ShadeKitExitCodes.Usage },
            { Pointer, "new", [], false, ["step", "done"], ShadeKitExitCodes.Usage },
            { Pointer, "new", [], false, ["step", "done", "bogus"], ShadeKitExitCodes.Usage },
            { Pointer, "new", [], false, ["phase", "enter", JsonOption], ShadeKitExitCodes.Usage },
            { Pointer, "new", [], false, ["phase", "enter"], ShadeKitExitCodes.Usage },
            { Pointer, "new", [], false, ["plan", "approve", "--foo"], ShadeKitExitCodes.Usage },
            { Pointer, "new", [], false, ["status", "extra"], ShadeKitExitCodes.Usage }
        };

    [Theory]
    [MemberData(nameof(GitStateCases))]
    [Trait("Requirement", "cli-phase-commands:AC-25")]
    public async Task WorkflowCommands_AnyRun_LeaveGitStateUnchangedExceptShadeKitFiles(string setup, string phase,
        string[] completedSteps, bool planApproved, string[] args, int expectedExitCode, string? expectedErrorCode)
    {
        // Arrange
        using var repository = await CreateRepositoryAsync(setup, phase, completedSteps, planApproved);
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
        if (expectedErrorCode is not null)
        {
            result.ErrorCode().Should().Be(expectedErrorCode);
        }

        (await GitStateSnapshot.CaptureAsync(repository)).Should().Be(before);
        var statusLines = (await repository.RunGitAsync("status", "--porcelain=v1", "--untracked-files=all"))
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);
        statusLines.Should().NotBeEmpty()
            .And.AllSatisfy(line => line[3..].Should().StartWith(ShadeKitDirectoryPrefix));
    }

    [Theory]
    [MemberData(nameof(StandardInputCases))]
    [Trait("Requirement", "cli-phase-commands:NFR-3")]
    public async Task WorkflowCommands_StandardInputOpen_CompleteWithoutReading(string setup, string phase,
        string[] completedSteps, bool planApproved, string[] args, int expectedExitCode)
    {
        // Arrange
        using var repository = await CreateRepositoryAsync(setup, phase, completedSteps, planApproved);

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

    // An initialised repository with the valid feature a-1 in the specified state and with non-empty research.md,
    // plan.md, and verification.md. The setup decides how a-1 becomes current: Pointer writes a pointer to a-1; Branch
    // switches to the branch feature/a-1 and writes no pointer; NoCurrentFeature writes no pointer and stays on main;
    // NoGitUser writes the pointer and clears the local git user; NotInitialized writes the pointer and deletes
    // .shadekit/config.json.
    private static async Task<TempGitRepository> CreateRepositoryAsync(string setup, string phase,
        IReadOnlyList<string> completedSteps, bool planApproved)
    {
        var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        try
        {
            await FeatureFixtures.WriteFeatureAsync(repository, FeatureId, phase, completedSteps: completedSteps,
                planApproved: planApproved);
            await repository.WriteAsync($"{FeatureFolder}/research.md", "Research\n");
            await repository.WriteAsync($"{FeatureFolder}/plan.md", "Plan\n");
            await repository.WriteAsync($"{FeatureFolder}/verification.md", "Verification\n");

            switch (setup)
            {
                case Pointer:
                    await FeatureFixtures.WritePointerAsync(repository, PointerToFeature);
                    break;
                case Branch:
                    await repository.RunGitAsync("switch", "--quiet", "--create", $"feature/{FeatureId}");
                    break;
                case NoCurrentFeature:
                    break;
                case NoGitUser:
                    await FeatureFixtures.WritePointerAsync(repository, PointerToFeature);
                    // Empty local values hide any global user.name and user.email and count as missing.
                    await repository.RunGitAsync("config", "--local", "user.name", "");
                    await repository.RunGitAsync("config", "--local", "user.email", "");
                    break;
                case NotInitialized:
                    await FeatureFixtures.WritePointerAsync(repository, PointerToFeature);
                    File.Delete(repository.PathOf(".shadekit/config.json"));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(setup), setup, "Unknown setup.");
            }

            return repository;
        }
        catch
        {
            repository.Dispose();
            throw;
        }
    }
}
