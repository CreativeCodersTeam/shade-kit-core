using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Feature;

public class FeatureSetTests
{
    private const string PointerFeatureId = "a-1";

    private const string BranchFeatureId = "gh-142-login-sso";

    private const string PointerFile = ".shadekit/features/current-feature.json";

    private const string PointerToA1 = """
                                       {
                                         "schemaVersion": 1,
                                         "id": "a-1"
                                       }

                                       """;

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-19")]
    public async Task Set_UnknownIdOrOtherBranch_FailsOrWarnsBranchOverridesPointer()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, PointerFeatureId);
        await FeatureFixtures.WriteFeatureAsync(repository, BranchFeatureId);
        await FeatureFixtures.WritePointerAsync(repository, $$"""{ "schemaVersion": 1, "id": "{{BranchFeatureId}}" }""");
        var pointerBefore = await repository.ReadBytesAsync(PointerFile);
        await repository.WriteAsync("README.md", "# Test\n");
        await repository.RunGitAsync("add", "README.md");
        await repository.CommitAsync("Initial commit");
        await repository.RunGitAsync("switch", "--quiet", "--create", $"feature/{BranchFeatureId}");

        // Act
        var unknown = await InProcessFeature.SetAsync(new FeatureSetRequest(repository.Root, "unknown-id"));
        var pointerAfterUnknown = await repository.ReadBytesAsync(PointerFile);
        var set = await InProcessFeature.SetAsync(new FeatureSetRequest(repository.Root, PointerFeatureId));

        // Assert
        unknown.Ok.Should().BeFalse();
        unknown.Data.Should().BeNull();
        unknown.Error.Should().NotBeNull();
        unknown.Error.Code.Should().Be(ShadeKitCodes.FeatureNotFound);
        pointerAfterUnknown.Should().Equal(pointerBefore);
        set.Ok.Should().BeTrue();
        set.Error.Should().BeNull();
        set.Data.Should().Be(new FeatureSetData(PointerFeatureId, PointerFile));
        set.Warnings.Select(warning => warning.Code).Should().Equal(ShadeKitCodes.BranchOverridesPointer);
        (await repository.ReadTextAsync(PointerFile)).Should().Be(PointerToA1);
    }
}
