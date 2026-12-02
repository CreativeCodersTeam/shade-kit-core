using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Feature;

public class FeatureCurrentTests
{
    private const string PointerFeatureId = "a-1";

    private const string BranchFeatureId = "gh-142-login-sso";

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-17")]
    public async Task Current_BranchNamesFeature_BranchWinsOverPointerUnlessDetached()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, PointerFeatureId);
        await FeatureFixtures.WriteFeatureAsync(repository, BranchFeatureId);
        await FeatureFixtures.WritePointerAsync(repository, $$"""{ "schemaVersion": 1, "id": "{{PointerFeatureId}}" }""");
        await repository.WriteAsync("README.md", "# Test\n");
        await repository.RunGitAsync("add", "README.md");
        await repository.CommitAsync("Initial commit");
        await repository.RunGitAsync("switch", "--quiet", "--create", $"feature/{BranchFeatureId}");

        // Act
        var onBranch = await InProcessFeature.CurrentAsync(repository.Root);
        await repository.RunGitAsync("switch", "--quiet", "--detach");
        var detached = await InProcessFeature.CurrentAsync(repository.Root);

        // Assert
        onBranch.Ok.Should().BeTrue();
        onBranch.Data.Should().Be(new FeatureCurrentData(
            new FeatureSummary(BranchFeatureId, $"Title of {BranchFeatureId}", "feature", "new"), ResolvedBy.Branch));
        onBranch.Warnings.Should().BeEmpty();
        detached.Ok.Should().BeTrue();
        detached.Data.Should().Be(new FeatureCurrentData(
            new FeatureSummary(PointerFeatureId, $"Title of {PointerFeatureId}", "feature", "new"),
            ResolvedBy.Pointer));
        detached.Warnings.Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-18")]
    public async Task Current_StaleOrBrokenPointer_ReturnsNoneWithWarning()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, PointerFeatureId);
        await FeatureFixtures.WritePointerAsync(repository, $$"""{ "schemaVersion": 1, "id": "{{PointerFeatureId}}" }""");
        Directory.Delete(repository.PathOf($".shadekit/features/{PointerFeatureId}"), recursive: true);

        // Act
        var stale = await InProcessFeature.CurrentAsync(repository.Root);
        await FeatureFixtures.WritePointerAsync(repository, "{ \"schemaVersion\": 1, \"id\": ");
        var broken = await InProcessFeature.CurrentAsync(repository.Root);

        // Assert
        stale.Ok.Should().BeTrue();
        stale.Data.Should().Be(new FeatureCurrentData(Feature: null, ResolvedBy.None));
        stale.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.StalePointer);
        broken.Ok.Should().BeTrue();
        broken.Data.Should().Be(new FeatureCurrentData(Feature: null, ResolvedBy.None));
        broken.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.PointerInvalid);
    }
}
