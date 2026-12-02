using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Feature;

public class FeatureListTests
{
    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-20")]
    public async Task List_ValidAndBrokenFeatures_ReturnsSortedValidOnesAndWarning()
    {
        // Arrange
        // Instants: c-3 14:00Z, a-1 14:10Z, b-2 14:30Z; the createdAt strings sort c-3, b-2, a-1.
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, "a-1", phase: "spec",
            createdAt: "2026-11-29T15:10:00+01:00");
        await FeatureFixtures.WriteFeatureAsync(repository, "b-2", createdAt: "2026-11-29T14:30:00Z");
        await FeatureFixtures.WriteFeatureAsync(repository, "c-3", phase: "implement",
            createdAt: "2026-11-29T09:00:00-05:00");
        Directory.CreateDirectory(repository.PathOf(".shadekit/features/broken-1"));
        await repository.WriteAsync(".shadekit/features/broken-1/feature.json", "{ \"schemaVersion\": 1, ");
        await FeatureFixtures.WritePointerAsync(repository, """{ "schemaVersion": 1, "id": "b-2" }""");

        // Act
        var envelope = await InProcessFeature.ListAsync(new FeatureListRequest(repository.Root, Phases: null,
            Active: false));

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Features.Should().Equal(
            new FeatureListItem("c-3", "Title of c-3", "feature", "implement", "2026-11-29T09:00:00-05:00", false),
            new FeatureListItem("a-1", "Title of a-1", "feature", "spec", "2026-11-29T15:10:00+01:00", false),
            new FeatureListItem("b-2", "Title of b-2", "feature", "new", "2026-11-29T14:30:00Z", true));
        envelope.Warnings.Should().ContainSingle().Which.Should().Match<ShadeKitWarning>(warning =>
            warning.Code == ShadeKitCodes.FeatureInvalid &&
            warning.Message.Contains(".shadekit/features/broken-1", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-21")]
    public async Task List_ActiveOrPhaseFilter_ReturnsMatchingFeaturesOrUsageError()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, "a-1", phase: "new", createdAt: "2026-11-29T07:00:00Z");
        await FeatureFixtures.WriteFeatureAsync(repository, "b-2", phase: "spec", createdAt: "2026-11-29T08:00:00Z");
        await FeatureFixtures.WriteFeatureAsync(repository, "c-3", phase: "implement",
            createdAt: "2026-11-29T09:00:00Z");
        await FeatureFixtures.WriteFeatureAsync(repository, "d-4", phase: "done", createdAt: "2026-11-29T10:00:00Z");

        // Act
        var active = await InProcessFeature.ListAsync(new FeatureListRequest(repository.Root, Phases: null,
            Active: true));
        var newAndSpec = await InProcessFeature.ListAsync(new FeatureListRequest(repository.Root, "new,spec",
            Active: false));
        var unknownPhase = await InProcessFeature.ListAsync(new FeatureListRequest(repository.Root, "foo",
            Active: false));
        var phaseAndActive = await InProcessFeature.ListAsync(new FeatureListRequest(repository.Root, "new",
            Active: true));

        // Assert
        active.Ok.Should().BeTrue();
        active.Data!.Features.Select(item => item.Id).Should().Equal("a-1", "b-2", "c-3");
        newAndSpec.Ok.Should().BeTrue();
        newAndSpec.Data!.Features.Select(item => item.Id).Should().Equal("a-1", "b-2");
        unknownPhase.Ok.Should().BeFalse();
        unknownPhase.Data.Should().BeNull();
        unknownPhase.Error.Should().NotBeNull();
        unknownPhase.Error.Code.Should().Be(ShadeKitCodes.UsageError);
        phaseAndActive.Ok.Should().BeFalse();
        phaseAndActive.Data.Should().BeNull();
        phaseAndActive.Error.Should().NotBeNull();
        phaseAndActive.Error.Code.Should().Be(ShadeKitCodes.UsageError);
    }
}
