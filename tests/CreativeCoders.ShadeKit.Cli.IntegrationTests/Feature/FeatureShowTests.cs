using System.Text.Json.Nodes;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Feature;

public class FeatureShowTests
{
    private const string FeatureId = "a-1";

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-22")]
    public async Task Show_NoCurrentCurrentOrUnknownId_ReturnsSpecifiedResult()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, FeatureId);
        await FeatureFixtures.WriteFeatureAsync(repository, "b-2");
        await repository.WriteAsync($".shadekit/features/{FeatureId}/spec.md", "# Spec\n");
        Directory.CreateDirectory(repository.PathOf($".shadekit/features/{FeatureId}/checks"));
        await repository.WriteAsync($".shadekit/features/{FeatureId}/checks/definition-of-ready.md", "# DoR\n");

        // Act
        var noCurrent = await InProcessFeature.ShowAsync(new FeatureShowRequest(repository.Root, Id: null));
        await FeatureFixtures.WritePointerAsync(repository, $$"""{ "schemaVersion": 1, "id": "{{FeatureId}}" }""");
        var current = await InProcessFeature.ShowAsync(new FeatureShowRequest(repository.Root, Id: null));
        var unknown = await InProcessFeature.ShowAsync(new FeatureShowRequest(repository.Root, "unknown-id"));

        // Assert
        noCurrent.Ok.Should().BeFalse();
        noCurrent.Data.Should().BeNull();
        noCurrent.Error.Should().NotBeNull();
        noCurrent.Error.Code.Should().Be(ShadeKitCodes.NoCurrentFeature);

        current.Ok.Should().BeTrue();
        current.Warnings.Should().BeEmpty();
        current.Data.Should().NotBeNull();
        var storedFeature = JsonNode.Parse(
            await repository.ReadTextAsync($".shadekit/features/{FeatureId}/feature.json"));
        JsonNode.DeepEquals(current.Data.Feature, storedFeature).Should().BeTrue();
        current.Data.Files.Should().Equal(
            $".shadekit/features/{FeatureId}/checks/definition-of-ready.md",
            $".shadekit/features/{FeatureId}/feature.json",
            $".shadekit/features/{FeatureId}/request.md",
            $".shadekit/features/{FeatureId}/spec.md");

        unknown.Ok.Should().BeFalse();
        unknown.Data.Should().BeNull();
        unknown.Error.Should().NotBeNull();
        unknown.Error.Code.Should().Be(ShadeKitCodes.FeatureNotFound);
    }
}
