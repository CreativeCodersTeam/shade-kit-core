using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Config;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Config;

public class ShadeKitConfigTests
{
    [Fact]
    [Trait("Requirement", "IF-2")]
    public void Serialize_DefaultConfig_MatchesConfigContract()
    {
        // Arrange
        var config = ShadeKitConfig.CreateDefault("1.2.0");

        // Act
        var json = ShadeKitJson.Serialize(config);

        // Assert
        json.Should().Be(
            "{\n" +
            "  \"schemaVersion\": 1,\n" +
            "  \"defaultProfile\": \"feature\",\n" +
            "  \"trackers\": {\n" +
            "    \"github.com\": \"gh\"\n" +
            "  },\n" +
            "  \"report\": \"ask\",\n" +
            "  \"coverageThreshold\": null,\n" +
            "  \"initializedWith\": \"1.2.0\"\n" +
            "}\n");
    }

    [Theory]
    [Trait("Requirement", "FR-9")]
    [InlineData("1.2.0+abc123", "1.2.0")]
    [InlineData("1.2.0", "1.2.0")]
    [InlineData("0.9.0-cli-init-repo.1+5.Branch.x.Sha.y", "0.9.0-cli-init-repo.1")]
    public void CreateDefault_InformationalVersion_SetsDefaultsAndStripsBuildMetadata(string informationalVersion,
        string expectedVersion)
    {
        // Arrange — the informational version is given by the theory data

        // Act
        var config = ShadeKitConfig.CreateDefault(informationalVersion);

        // Assert
        config.SchemaVersion.Should().Be(1);
        config.DefaultProfile.Should().Be("feature");
        config.Trackers.Should().BeEquivalentTo(new Dictionary<string, string> { ["github.com"] = "gh" });
        config.Report.Should().Be("ask");
        config.CoverageThreshold.Should().BeNull();
        config.InitializedWith.Should().Be(expectedVersion);
    }

    [Theory]
    [InlineData("1.2.0+a+b", "1.2.0")]
    [InlineData("1.2.0+", "1.2.0")]
    [InlineData("+abc", "")]
    [InlineData("", "")]
    public void CreateDefault_EdgeCaseVersion_StripsFromFirstPlus(string informationalVersion, string expectedVersion)
    {
        // Arrange — the informational version is given by the theory data

        // Act
        var config = ShadeKitConfig.CreateDefault(informationalVersion);

        // Assert
        config.InitializedWith.Should().Be(expectedVersion);
    }

    [Fact]
    public void Serialize_CoverageThresholdSet_WritesNumber()
    {
        // Arrange
        var config = ShadeKitConfig.CreateDefault("1.2.0") with { CoverageThreshold = 80.5m };

        // Act
        var json = ShadeKitJson.Serialize(config);

        // Assert
        json.Should().Contain("\n  \"coverageThreshold\": 80.5,\n");
    }

    [Fact]
    public void CreateDefault_NullVersion_ThrowsArgumentNullException()
    {
        // Arrange
        string? informationalVersion = null;

        // Act
        var act = () => ShadeKitConfig.CreateDefault(informationalVersion!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("cliInformationalVersion");
    }
}
