using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Workflow;

public class StatusTests
{
    private const string FeatureId = "20261129-1415-csv-export";

    private const string FeatureFolder = $".shadekit/features/{FeatureId}";

    // spec §6.4, "status".
    private const string SpecifiedStatusJson = """
                                               {
                                                 "feature": { "id": "20261129-1415-csv-export", "title": "CSV export", "profile": "feature", "phase": "spec" },
                                                 "resolvedBy": "branch",
                                                 "planApproved": false,
                                                 "steps": [
                                                   { "step": "research", "phase": "spec", "skill": "shade-kit-research", "done": true },
                                                   { "step": "refine", "phase": "spec", "skill": "shade-kit-refine", "done": false },
                                                   { "step": "create-spec", "phase": "spec", "skill": "shade-kit-spec", "done": false },
                                                   { "step": "create-dev-plan", "phase": "implement", "skill": "shade-kit-plan", "done": false },
                                                   { "step": "implement-dev-plan", "phase": "implement", "skill": "shade-kit-implement", "done": false }
                                                 ],
                                                 "next": [
                                                   { "skill": "shade-kit-refine", "kind": "step", "step": "refine", "recommended": true },
                                                   { "skill": "shade-kit-research", "kind": "step", "step": "research", "recommended": false }
                                                 ],
                                                 "files": [
                                                   ".shadekit/features/20261129-1415-csv-export/feature.json",
                                                   ".shadekit/features/20261129-1415-csv-export/request.md",
                                                   ".shadekit/features/20261129-1415-csv-export/research.md"
                                                 ]
                                               }
                                               """;

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-17")]
    public async Task Status_ResearchDone_ReturnsSpecifiedData()
    {
        // Arrange
        using var repository = await CreateRepositoryWithResearchDoneAsync();

        // Act
        var envelope = await InProcessWorkflow.StatusAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Success);
        envelope.Data.Should().NotBeNull();
        // The specified example is compact; written the way SHADE Kit writes JSON, it also fixes the property order.
        ShadeKitJson.Serialize(envelope.Data).Should().Be(ShadeKitJson.Serialize(JsonNode.Parse(SpecifiedStatusJson)));
    }

    [Fact]
    [Trait("Requirement", "cli-phase-commands:AC-19")]
    public async Task Status_WithoutGitUser_SucceedsAndLeavesFilesUnchanged()
    {
        // Arrange
        using var repository = await CreateRepositoryWithResearchDoneAsync();
        // Empty local values hide any global user.name and user.email and count as missing.
        await repository.RunGitAsync("config", "--local", "user.name", "");
        await repository.RunGitAsync("config", "--local", "user.email", "");
        var before = SnapshotWorkTree(repository);

        // Act
        var envelope = await InProcessWorkflow.StatusAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        ShadeKitExitCodes.For(envelope.Error).Should().Be(ShadeKitExitCodes.Success);
        envelope.Data.Should().NotBeNull();
        envelope.Data.Feature.Id.Should().Be(FeatureId);
        var after = SnapshotWorkTree(repository);
        after.Keys.Should().BeEquivalentTo(before.Keys);
        before.Should().AllSatisfy(entry => after[entry.Key].Should().Equal(entry.Value, entry.Key));
    }

    private static async Task<TempGitRepository> CreateRepositoryWithResearchDoneAsync()
    {
        var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        try
        {
            await repository.RunGitAsync("switch", "--quiet", "--create", $"feature/{FeatureId}");
            await FeatureFixtures.WriteFeatureAsync(repository, FeatureId, phase: "spec", completedSteps: ["research"]);

            // The feature of spec §6.4 has the title "CSV export"; the fixture writes "Title of <id>".
            var featureFile = $"{FeatureFolder}/feature.json";
            var feature = JsonNode.Parse(await repository.ReadBytesAsync(featureFile))!.AsObject();
            feature["title"] = "CSV export";
            await repository.WriteAsync(featureFile, ShadeKitJson.Serialize(feature));
            await repository.WriteAsync($"{FeatureFolder}/research.md", "# Research\n");

            return repository;
        }
        catch
        {
            repository.Dispose();
            throw;
        }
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
}
