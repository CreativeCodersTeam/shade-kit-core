using System.IO.Abstractions.TestingHelpers;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using CreativeCoders.ShadeKit.Core.Workflow;
using Microsoft.Extensions.Time.Testing;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class WorkflowServiceIoErrorTests
{
    private const string FeatureId = "20261129-1415-csv-export";

    private const string FeatureBranch = "feature/" + FeatureId;

    private const string FeatureFolder = $".shadekit/features/{FeatureId}";

    private const string FeatureFile = $"{FeatureFolder}/feature.json";

    private static readonly string Root = MockUnixSupport.Path(@"C:\repo");

    private static readonly TimeZoneInfo PlusOneHour =
        TimeZoneInfo.CreateCustomTimeZone("ShadeKit+01:00", TimeSpan.FromHours(1), "UTC+01:00", "UTC+01:00");

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-20")]
    public async Task WritingCommands_FeatureJsonWriteFails_ReturnIoErrorNamingPath()
    {
        // Arrange
        var expectedError = new ShadeKitError(ShadeKitCodes.IoError,
            $"{FaultyFileSystem.FailureMessage} ({FeatureFile})");
        var cancellationToken = TestContext.Current.CancellationToken;

        var enterFiles = CreateInitializedRepository();
        FeatureFolders.WriteFeature(enterFiles, Root, FeatureId);
        var enterBefore = FileSystemSnapshot.Capture(enterFiles);
        var enterService = CreateService(enterFiles);

        var stepFiles = CreateInitializedRepository();
        FeatureFolders.WriteFeature(stepFiles, Root, FeatureId, phase: "spec");
        stepFiles.AddFile(FullPath($"{FeatureFolder}/research.md"), new MockFileData("# Research\n"));
        var stepBefore = FileSystemSnapshot.Capture(stepFiles);
        var stepService = CreateService(stepFiles);

        var approveFiles = CreateInitializedRepository();
        FeatureFolders.WriteFeature(approveFiles, Root, FeatureId, phase: "implement",
            completedSteps: ["research", "create-spec", "create-dev-plan"]);
        approveFiles.AddFile(FullPath($"{FeatureFolder}/plan.md"), new MockFileData("# Plan\n"));
        var approveBefore = FileSystemSnapshot.Capture(approveFiles);
        var approveService = CreateService(approveFiles);

        // Act
        var entered = await enterService.EnterPhaseAsync(new PhaseEnterRequest(Root, "spec"), cancellationToken);
        var stepDone = await stepService.StepDoneAsync(new StepDoneRequest(Root, "research"), cancellationToken);
        var approved = await approveService.ApprovePlanAsync(Root, cancellationToken);

        // Assert
        entered.Ok.Should().BeFalse();
        entered.Data.Should().BeNull();
        entered.Error.Should().Be(expectedError);
        entered.Warnings.Should().BeEmpty();
        FileSystemSnapshot.Capture(enterFiles).Should().BeEquivalentTo(enterBefore);

        stepDone.Ok.Should().BeFalse();
        stepDone.Data.Should().BeNull();
        stepDone.Error.Should().Be(expectedError);
        stepDone.Warnings.Should().BeEmpty();
        FileSystemSnapshot.Capture(stepFiles).Should().BeEquivalentTo(stepBefore);

        approved.Ok.Should().BeFalse();
        approved.Data.Should().BeNull();
        approved.Error.Should().Be(expectedError);
        approved.Warnings.Should().BeEmpty();
        FileSystemSnapshot.Capture(approveFiles).Should().BeEquivalentTo(approveBefore);
    }

    private static WorkflowService CreateService(MockFileSystem mockFileSystem)
    {
        var fileSystem = FaultyFileSystem.FailOnWriteTo(mockFileSystem, FullPath(FeatureFile));

        return new WorkflowService(FakeGit.InWorkTree(Root, FeatureBranch), fileSystem, CreateTime());
    }

    private static MockFileSystem CreateInitializedRepository()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(FullPath(".shadekit/config.json"), new MockFileData("{ \"schemaVersion\": 1 }\n"));

        return fileSystem;
    }

    private static FakeTimeProvider CreateTime()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero));
        time.SetLocalTimeZone(PlusOneHour);

        return time;
    }

    private static string FullPath(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
