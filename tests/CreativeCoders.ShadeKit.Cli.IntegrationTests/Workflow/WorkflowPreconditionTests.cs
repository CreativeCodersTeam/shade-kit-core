using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Workflow;

public class WorkflowPreconditionTests
{
    private const string FeatureId = "a-1";

    private const string FeatureFile = $".shadekit/features/{FeatureId}/feature.json";

    private const string CurrentPointer = $$"""{ "schemaVersion": 1, "id": "{{FeatureId}}" }""";

    // Valid arguments for each command, so that the argument check of phase enter and step done passes and the
    // commands reach the check that is under test.
    private static readonly string[] Commands = ["phase enter spec", "step done research", "plan approve", "status"];

    [Theory]
    [Trait("Requirement", "cli-phase-commands:AC-14")]
    [InlineData("planApproved")]
    [InlineData("completedSteps")]
    [InlineData("phase")]
    public async Task WorkflowCommands_InvalidState_FailWithFeatureInvalidAndWriteNothing(string brokenField)
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await WriteFeatureWithBrokenFieldAsync(repository, brokenField);
        await FeatureFixtures.WritePointerAsync(repository, CurrentPointer);
        var before = SnapshotWorkTree(repository);

        foreach (var command in Commands)
        {
            // Act
            var outcome = await RunAsync(command, repository.Root);

            // Assert
            AssertFailed(outcome, command, ShadeKitCodes.FeatureInvalid);
            outcome.Error!.Message.Should().Contain($"the field '{brokenField}'", command);
            outcome.Warnings.Should().BeEmpty(command);
            AssertWorkTreeUnchanged(repository, before, command);
        }
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:AC-16")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WorkflowCommands_NoCurrentFeature_FailWithNoCurrentFeatureAndStalePointerWarning(
        bool withStalePointer)
    {
        // Arrange
        // The repository holds a valid feature, but neither the branch 'main' nor a pointer file makes it current.
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, FeatureId);

        if (withStalePointer)
        {
            await FeatureFixtures.WritePointerAsync(repository, """{ "schemaVersion": 1, "id": "b-2" }""");
        }

        var before = SnapshotWorkTree(repository);

        foreach (var command in Commands)
        {
            // Act
            var outcome = await RunAsync(command, repository.Root);

            // Assert
            AssertFailed(outcome, command, ShadeKitCodes.NoCurrentFeature);

            if (withStalePointer)
            {
                outcome.Warnings.Select(warning => warning.Code).Should()
                    .Equal([ShadeKitCodes.StalePointer], command);
                outcome.Warnings[0].Message.Should().Contain("'b-2'", command);
            }
            else
            {
                outcome.Warnings.Should().BeEmpty(command);
            }

            AssertWorkTreeUnchanged(repository, before, command);
        }
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:AC-23")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WorkflowCommands_NotInitialized_FailWithNotInitialized(bool withShadeKitFolder)
    {
        // Arrange
        using var repository = withShadeKitFolder
            ? await CreateRepositoryWithoutConfigAsync()
            : await TempGitRepository.CreateAsync();
        var before = SnapshotWorkTree(repository);

        foreach (var command in Commands)
        {
            // Act
            var outcome = await RunAsync(command, repository.Root);

            // Assert
            AssertFailed(outcome, command, ShadeKitCodes.NotInitialized);
            outcome.Warnings.Should().BeEmpty(command);
            AssertWorkTreeUnchanged(repository, before, command);
        }
    }

    private static async Task WriteFeatureWithBrokenFieldAsync(TempGitRepository repository, string brokenField)
    {
        switch (brokenField)
        {
            case "planApproved":
                await FeatureFixtures.WriteFeatureAsync(repository, FeatureId);
                var feature = JsonNode.Parse(await repository.ReadBytesAsync(FeatureFile))!.AsObject();
                feature["planApproved"] = "yes";
                await repository.WriteAsync(FeatureFile, ShadeKitJson.Serialize(feature));
                break;

            case "completedSteps":
                // refine is a step of the profile feature, not of the profile bugfix.
                await FeatureFixtures.WriteFeatureAsync(repository, FeatureId, phase: "spec", profile: "bugfix",
                    completedSteps: ["refine"]);
                break;

            case "phase":
                await FeatureFixtures.WriteFeatureAsync(repository, FeatureId, phase: "review");
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(brokenField), brokenField, "Unknown broken field.");
        }
    }

    private static async Task<TempGitRepository> CreateRepositoryWithoutConfigAsync()
    {
        // .shadekit/ exists with a feature that would be current, but .shadekit/config.json is missing.
        var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        try
        {
            await FeatureFixtures.WriteFeatureAsync(repository, FeatureId);
            await FeatureFixtures.WritePointerAsync(repository, CurrentPointer);
            File.Delete(repository.PathOf(".shadekit/config.json"));

            return repository;
        }
        catch
        {
            repository.Dispose();
            throw;
        }
    }

    private static async Task<CommandOutcome> RunAsync(string command, string root)
    {
        switch (command)
        {
            case "phase enter spec":
                return CommandOutcome.Of(
                    await InProcessWorkflow.EnterPhaseAsync(new PhaseEnterRequest(root, "spec")));

            case "step done research":
                return CommandOutcome.Of(
                    await InProcessWorkflow.StepDoneAsync(new StepDoneRequest(root, "research")));

            case "plan approve":
                return CommandOutcome.Of(await InProcessWorkflow.ApprovePlanAsync(root));

            case "status":
                return CommandOutcome.Of(await InProcessWorkflow.StatusAsync(root));

            default:
                throw new ArgumentOutOfRangeException(nameof(command), command, "Unknown command.");
        }
    }

    private static void AssertFailed(CommandOutcome outcome, string command, string expectedCode)
    {
        outcome.Ok.Should().BeFalse(command);
        outcome.HasData.Should().BeFalse(command);
        outcome.Error.Should().NotBeNull(command);
        outcome.Error.Code.Should().Be(expectedCode, command);
        ShadeKitExitCodes.For(outcome.Error).Should().Be(ShadeKitExitCodes.Failure, command);
    }

    private static void AssertWorkTreeUnchanged(TempGitRepository repository, Dictionary<string, byte[]> before,
        string command)
    {
        var after = SnapshotWorkTree(repository);
        after.Keys.Should().BeEquivalentTo(before.Keys, command);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, $"{command}: {entry.Key}"));
    }

    private static Dictionary<string, byte[]> SnapshotWorkTree(TempGitRepository repository)
    {
        var gitDirectory = Path.Combine(repository.Root, ".git") + Path.DirectorySeparatorChar;

        return Directory.EnumerateFileSystemEntries(repository.Root, "*", SearchOption.AllDirectories)
            .Where(path => !path.StartsWith(gitDirectory, StringComparison.Ordinal))
            .ToDictionary(
                path => Path.GetRelativePath(repository.Root, path),
                path => File.Exists(path) ? File.ReadAllBytes(path) : [],
                StringComparer.Ordinal);
    }

    private sealed record CommandOutcome(
        bool Ok,
        bool HasData,
        IReadOnlyList<ShadeKitWarning> Warnings,
        ShadeKitError? Error)
    {
        public static CommandOutcome Of<TData>(Envelope<TData> envelope)
            where TData : class
        {
            return new CommandOutcome(envelope.Ok, envelope.Data is not null, envelope.Warnings, envelope.Error);
        }
    }
}
