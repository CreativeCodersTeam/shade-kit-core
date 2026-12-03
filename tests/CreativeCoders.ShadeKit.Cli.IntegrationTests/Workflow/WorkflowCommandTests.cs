using System.Text.Json;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Workflow;

// Runs the built CLI as a child process and checks only the CLI contract of `step done`, `plan approve`,
// `phase enter`, and `status`: arguments, exit codes, and stdout.
public class WorkflowCommandTests
{
    private const string JsonOption = "--json";

    private const string FeatureId = "a-1";

    private const string PointerToFeature = """
                                            {
                                              "schemaVersion": 1,
                                              "id": "a-1"
                                            }

                                            """;

    private static readonly string[] EnvelopeProperties = ["ok", "data", "warnings", "error"];

    // Every form of spec §6.1, with and without --json, and with --json before the positional value.
    public static TheoryData<string[]> SpecifiedForms => new TheoryData<string[]>
    {
        { ["step", "done", "research"] },
        { ["step", "done", "research", JsonOption] },
        { ["step", "done", JsonOption, "research"] },
        { ["step", "done", "refine", JsonOption] },
        { ["step", "done", "diagnose-bug", JsonOption] },
        { ["step", "done", "create-spec", JsonOption] },
        { ["step", "done", "create-dev-plan", JsonOption] },
        { ["step", "done", "implement-dev-plan", JsonOption] },
        { ["plan", "approve"] },
        { ["plan", "approve", JsonOption] },
        { ["phase", "enter", "spec"] },
        { ["phase", "enter", "spec", JsonOption] },
        { ["phase", "enter", JsonOption, "spec"] },
        { ["phase", "enter", "implement", JsonOption] },
        { ["phase", "enter", "done", JsonOption] },
        { ["status"] },
        { ["status", JsonOption] }
    };

    // Phase of the current feature, whether the local user.email is cleared, arguments, expected exit code, and the
    // expected error code (or, for a success, the expected warning code).
    public static TheoryData<string, bool, string[], int, string?> ExitCodeCases =>
        new TheoryData<string, bool, string[], int, string?>
        {
            {
                "new", false, ["step", "done", "research", JsonOption], ShadeKitExitCodes.Failure,
                ShadeKitCodes.StepNotAllowed
            },
            { "new", false, ["plan", "approve", JsonOption], ShadeKitExitCodes.Failure, ShadeKitCodes.WrongPhase },
            { "new", false, ["phase", "enter", "new", JsonOption], ShadeKitExitCodes.Usage, ShadeKitCodes.UsageError },
            { "new", false, ["phase", "enter", JsonOption], ShadeKitExitCodes.Usage, ShadeKitCodes.UsageError },
            {
                "new", true, ["phase", "enter", "spec", JsonOption], ShadeKitExitCodes.Success,
                ShadeKitCodes.GitUserMissing
            },
            { "new", false, ["status", JsonOption], ShadeKitExitCodes.Success, null }
        };

    // The arguments of AC-3.
    public static TheoryData<string[]> InvalidOrMissingArguments => new TheoryData<string[]>
    {
        { ["phase", "enter", "new", JsonOption] },
        { ["phase", "enter", "foo", JsonOption] },
        { ["step", "done", "foo", JsonOption] },
        { ["step", "done", JsonOption] }
    };

    // Arguments and whether the call must end with a usage error: every command once with --json, then --feature x,
    // --foo, and a stray positional value on every command, an unknown option before the positional value, and an
    // empty positional value.
    public static TheoryData<string[], bool> JsonAndUnknownOptionCases => new TheoryData<string[], bool>
    {
        { ["step", "done", "research", JsonOption], false },
        { ["plan", "approve", JsonOption], false },
        { ["phase", "enter", "spec", JsonOption], false },
        { ["status", JsonOption], false },
        { ["step", "done", "research", "--feature", "x", JsonOption], true },
        { ["plan", "approve", "--feature", "x", JsonOption], true },
        { ["phase", "enter", "spec", "--feature", "x", JsonOption], true },
        { ["status", "--feature", "x", JsonOption], true },
        { ["step", "done", "research", "--foo", JsonOption], true },
        { ["plan", "approve", "--foo", JsonOption], true },
        { ["phase", "enter", "spec", "--foo", JsonOption], true },
        { ["status", "--foo", JsonOption], true },
        { ["step", "done", "research", "stray", JsonOption], true },
        { ["plan", "approve", "stray", JsonOption], true },
        { ["phase", "enter", "spec", "stray", JsonOption], true },
        { ["status", "stray", JsonOption], true },
        { ["step", "done", "--foo", "research", JsonOption], true },
        { ["phase", "enter", "--foo", "spec", JsonOption], true },
        { ["step", "done", "", JsonOption], true },
        { ["phase", "enter", "", JsonOption], true }
    };

    [Theory]
    [MemberData(nameof(SpecifiedForms))]
    [Trait("Requirement", "cli-phase-commands:IF-1")]
    public async Task WorkflowCommands_SpecifiedArguments_AreAccepted(string[] args)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync("spec");

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        // Accepted means the parser and the argument check pass; the state may still refuse the call (exit 1).
        result.ExitCode.Should().BeOneOf([ShadeKitExitCodes.Success, ShadeKitExitCodes.Failure],
            result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        if (args.Contains(JsonOption))
        {
            using var document = JsonDocument.Parse(result.StandardOutput);
            var error = document.RootElement.GetProperty("error");
            if (error.ValueKind != JsonValueKind.Null)
            {
                error.GetProperty("code").GetString().Should().NotBe(ShadeKitCodes.UsageError);
            }
        }
    }

    [Theory]
    [MemberData(nameof(ExitCodeCases))]
    [Trait("Requirement", "cli-phase-commands:FR-4")]
    public async Task WorkflowCommands_DomainOrUsageErrors_ExitWithOneOrTwo(string phase, bool clearUserEmail,
        string[] args, int expectedExitCode, string? expectedCode)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync(phase);
        if (clearUserEmail)
        {
            // An empty local value hides any global user.email and counts as missing.
            await repository.RunGitAsync("config", "--local", "user.email", "");
        }

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.ExitCode.Should().Be(expectedExitCode, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        if (expectedExitCode == ShadeKitExitCodes.Success)
        {
            envelope.GetProperty("ok").GetBoolean().Should().BeTrue();
            envelope.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
            var warningCodes = envelope.GetProperty("warnings").EnumerateArray()
                .Select(warning => warning.GetProperty("code").GetString())
                .ToList();
            if (expectedCode is null)
            {
                warningCodes.Should().BeEmpty();
            }
            else
            {
                warningCodes.Should().Contain(expectedCode);
            }
        }
        else
        {
            envelope.GetProperty("ok").GetBoolean().Should().BeFalse();
            result.ErrorCode().Should().Be(expectedCode);
        }
    }

    [Theory]
    [MemberData(nameof(InvalidOrMissingArguments))]
    [Trait("Requirement", "cli-phase-commands:AC-3")]
    public async Task StepDoneAndPhaseEnter_InvalidOrMissingArgument_ExitWithUsageErrorEnvelope(string[] args)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync("spec");

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Usage, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.GetProperty("ok").GetBoolean().Should().BeFalse();
        envelope.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
        envelope.GetProperty("error").GetProperty("code").GetString().Should().Be(ShadeKitCodes.UsageError);
    }

    [Theory]
    [MemberData(nameof(JsonAndUnknownOptionCases))]
    [Trait("Requirement", "cli-phase-commands:AC-21")]
    public async Task WorkflowCommands_JsonOrUnknownOption_WriteExactlyOneEnvelope(string[] args,
        bool expectUsageError)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync("spec");

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.StandardError.Should().BeEmpty();
        result.StandardOutput.Should().StartWith("{").And.EndWith("}\n");
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.EnumerateObject().Select(property => property.Name).Should().Equal(EnvelopeProperties);
        if (expectUsageError)
        {
            result.ExitCode.Should().Be(ShadeKitExitCodes.Usage, result.StandardOutput);
            envelope.GetProperty("ok").GetBoolean().Should().BeFalse();
            result.ErrorCode().Should().Be(ShadeKitCodes.UsageError);
        }
        else
        {
            var expectedExitCode = envelope.GetProperty("error").ValueKind == JsonValueKind.Null
                ? ShadeKitExitCodes.Success
                : ShadeKitExitCodes.For(new ShadeKitError(result.ErrorCode(), string.Empty));
            result.ExitCode.Should().Be(expectedExitCode, result.StandardOutput);
        }
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-22")]
    public async Task StatusAndStepDone_WithoutJson_PrintStepTableAndRecordedLine()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync("spec");
        await repository.WriteAsync($".shadekit/features/{FeatureId}/research.md", "Research\n");

        // Act
        var status = await ShadeKitProcess.RunAsync(repository.Root, "status");
        var stepDone = await ShadeKitProcess.RunAsync(repository.Root, "step", "done", "research");

        // Assert
        status.ExitCode.Should().Be(ShadeKitExitCodes.Success, status.StandardOutput + status.StandardError);
        status.StandardError.Should().BeEmpty();
        var statusLines = status.StandardOutput.Split('\n');
        statusLines.Should().NotContain(line => line.StartsWith('{'));
        statusLines.Should().ContainSingle(line => Regex.IsMatch(line, @"\WPhase\W+Step\W+Done\W"));
        statusLines.Should().ContainSingle(line => Regex.IsMatch(line, @"\Wspec\W+research\W+no\W"));
        statusLines.Should().ContainSingle(line => Regex.IsMatch(line, @"\Wimplement\W+create-dev-plan\W+no\W"));
        statusLines.Select(line => line.Trim()).Should().Contain("/shade-kit-research (recommended)");

        stepDone.ExitCode.Should().Be(ShadeKitExitCodes.Success, stepDone.StandardOutput + stepDone.StandardError);
        stepDone.StandardError.Should().BeEmpty();
        stepDone.StandardOutput.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0)
            .Should().Equal($"Step research recorded for {FeatureId}.");
    }

    // An initialised repository with the valid feature a-1 in the specified phase, which the pointer names as the
    // current feature.
    private static async Task<TempGitRepository> CreateRepositoryWithCurrentFeatureAsync(string phase)
    {
        var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        try
        {
            await FeatureFixtures.WriteFeatureAsync(repository, FeatureId, phase);
            await FeatureFixtures.WritePointerAsync(repository, PointerToFeature);

            return repository;
        }
        catch
        {
            repository.Dispose();
            throw;
        }
    }
}
