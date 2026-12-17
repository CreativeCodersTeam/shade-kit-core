using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Feature;

public class FeatureDropTests
{
    private const string JsonOption = "--json";

    private const string YesOption = "--yes";

    private const string FeatureId = "a-1";

    private const string OtherFeatureId = "b-2";

    private const string FeatureFolder = ".shadekit/features/a-1";

    private const string PointerFile = ".shadekit/features/current-feature.json";

    // Every position of --yes and --json around the ID; a bare flag must not take the ID as its value.
    public static TheoryData<string[]> ConfirmedForms => new TheoryData<string[]>
    {
        { ["feature", "drop", FeatureId, YesOption, JsonOption] },
        { ["feature", "drop", YesOption, FeatureId, JsonOption] },
        { ["feature", "drop", JsonOption, YesOption, FeatureId] }
    };

    public static TheoryData<string[]> UsageErrors => new TheoryData<string[]>
    {
        { ["feature", "drop", YesOption, JsonOption] },
        { ["feature", "drop", FeatureId, YesOption, "--bogus", JsonOption] },
        { ["feature", "drop", FeatureId, OtherFeatureId, YesOption, JsonOption] },
        { ["feature", "drop", "../a-1", YesOption, JsonOption] }
    };

    [Theory]
    [MemberData(nameof(ConfirmedForms))]
    [Trait("Requirement", "cli-feature-drop:FR-1")]
    [Trait("Requirement", "cli-feature-drop:FR-13")]
    public async Task Drop_JsonWithYes_WritesOneEnvelopeAndExitsWithZero(string[] args)
    {
        // Arrange
        using var repository = await CreateRepositoryWithFeaturesAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        using var document = JsonDocument.Parse(result.StandardOutput);
        var data = document.RootElement.GetProperty("data");
        data.GetProperty("id").GetString().Should().Be(FeatureId);
        data.GetProperty("path").GetString().Should().Be(FeatureFolder);
        data.GetProperty("pointerRemoved").GetBoolean().Should().BeTrue();
        document.RootElement.GetProperty("warnings")[0].GetProperty("code").GetString()
            .Should().Be(ShadeKitCodes.CurrentFeatureDropped);
        Directory.Exists(repository.PathOf(FeatureFolder)).Should().BeFalse();
        File.Exists(repository.PathOf(PointerFile)).Should().BeFalse();
        Directory.Exists(repository.PathOf($".shadekit/features/{OtherFeatureId}")).Should().BeTrue();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-1")]
    public async Task Drop_YesWithoutJson_PrintsDroppedFeatureAsText()
    {
        // Arrange
        using var repository = await CreateRepositoryWithFeaturesAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "feature", "drop", OtherFeatureId, YesOption);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardOutput.Should().StartWith($"Dropped feature: {OtherFeatureId}{Environment.NewLine}");
        Directory.Exists(repository.PathOf($".shadekit/features/{OtherFeatureId}")).Should().BeFalse();
    }

    [Theory]
    [MemberData(nameof(UsageErrors))]
    [Trait("Requirement", "cli-feature-drop:FR-1")]
    public async Task Drop_UnknownOptionMissingOrInvalidId_ExitsWithUsageError(string[] args)
    {
        // Arrange
        using var repository = await CreateRepositoryWithFeaturesAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Usage, result.StandardOutput + result.StandardError);
        result.ErrorCode().Should().Be(ShadeKitCodes.UsageError);
        Directory.Exists(repository.PathOf(FeatureFolder)).Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Requirement", "cli-feature-drop:FR-5")]
    [Trait("Requirement", "cli-feature-drop:FR-6")]
    public async Task Drop_NoTerminalWithoutYes_FailsWithoutAskingAndKeepsFolder(bool json)
    {
        // Arrange
        using var repository = await CreateRepositoryWithFeaturesAsync();
        string[] args = ["feature", "drop", FeatureId];

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, json ? [.. args, JsonOption] : args);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure, result.StandardOutput + result.StandardError);
        result.StandardOutput.Should().Contain(ShadeKitCodes.ConfirmationRequired).And.NotContain("Drop it?");
        Directory.Exists(repository.PathOf(FeatureFolder)).Should().BeTrue();
        File.Exists(repository.PathOf(PointerFile)).Should().BeTrue();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:AC-7")]
    public async Task Drop_FeatureOfCurrentBranch_KeepsBranchAndCommits()
    {
        // Arrange
        using var repository = await CreateRepositoryWithFeaturesAsync();
        await repository.WriteAsync("README.md", "# Readme\n");
        await repository.RunGitAsync("add", "README.md");
        await repository.CommitAsync("Initial commit");
        await repository.RunGitAsync("switch", "--quiet", "--create", $"feature/{FeatureId}");
        var before = await GitStateSnapshot.CaptureAsync(repository);

        // Act
        var envelope = await InProcessFeature.DropAsync(Confirmed(repository));

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Warnings.Should().ContainSingle().Which.Message.Should().Contain("The current branch still names it");
        (await GitStateSnapshot.CaptureAsync(repository)).Should().Be(before);
        (await repository.RunGitAsync("branch", "--show-current")).Trim().Should().Be($"feature/{FeatureId}");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:AC-7")]
    public async Task Drop_CommittedFeature_LeavesDeletionUnstaged()
    {
        // Arrange
        using var repository = await CreateRepositoryWithFeaturesAsync();
        await repository.RunGitAsync("add", FeatureFolder);
        await repository.CommitAsync("Add feature");
        var head = await repository.RunGitAsync("rev-parse", "HEAD");

        // Act
        var envelope = await InProcessFeature.DropAsync(Confirmed(repository));

        // Assert
        envelope.Ok.Should().BeTrue();
        (await repository.RunGitAsync("rev-parse", "HEAD")).Should().Be(head);
        (await repository.RunGitAsync("diff", "--cached", "--name-only")).Trim().Should().BeEmpty();
        (await repository.RunGitAsync("ls-files", "--deleted")).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Should().BeEquivalentTo(envelope.Data!.Files, "git can restore the committed files");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-8")]
    public async Task Drop_FolderWithReadOnlyFile_DeletesFolder()
    {
        // Arrange — only Windows refuses to delete a read-only file; elsewhere the directory permissions decide
        using var repository = await CreateRepositoryWithFeaturesAsync();
        File.SetAttributes(repository.PathOf($"{FeatureFolder}/feature.json"), FileAttributes.ReadOnly);

        // Act
        var envelope = await InProcessFeature.DropAsync(Confirmed(repository));

        // Assert
        envelope.Ok.Should().BeTrue(envelope.Error?.Message);
        Directory.Exists(repository.PathOf(FeatureFolder)).Should().BeFalse();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-drop:FR-8")]
    public async Task Drop_FolderWithLink_DeletesFolderAndKeepsLinkTarget()
    {
        // Arrange
        using var repository = await CreateRepositoryWithFeaturesAsync();
        Directory.CreateDirectory(repository.PathOf("docs"));
        await repository.WriteAsync("docs/keep.md", "keep\n");
        Directory.CreateSymbolicLink(repository.PathOf($"{FeatureFolder}/linked"), repository.PathOf("docs"));

        // Act
        var envelope = await InProcessFeature.DropAsync(Confirmed(repository));

        // Assert
        envelope.Ok.Should().BeTrue(envelope.Error?.Message);
        Directory.Exists(repository.PathOf(FeatureFolder)).Should().BeFalse();
        (await repository.ReadTextAsync("docs/keep.md")).Should().Be("keep\n");
    }

    private static FeatureDropRequest Confirmed(TempGitRepository repository)
    {
        return new FeatureDropRequest(repository.Root, FeatureId, Confirmed: true, AllowPrompt: false);
    }

    // An initialised repository with the valid features a-1 and b-2; the pointer names a-1 as the current feature.
    private static async Task<TempGitRepository> CreateRepositoryWithFeaturesAsync()
    {
        var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        try
        {
            await FeatureFixtures.WriteFeatureAsync(repository, FeatureId);
            await FeatureFixtures.WriteFeatureAsync(repository, OtherFeatureId);
            await FeatureFixtures.WritePointerAsync(repository, $$"""{ "schemaVersion": 1, "id": "{{FeatureId}}" }""");

            return repository;
        }
        catch
        {
            repository.Dispose();
            throw;
        }
    }
}
