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
            "  \"initializedWith\": \"1.2.0\",\n" +
            "  \"reviewSkill\": null,\n" +
            "  \"simplifySkill\": null\n" +
            "}\n");
    }

    [Theory]
    [Trait("Requirement", "FR-9")]
    [InlineData("1.2.0")]
    [InlineData("0.9.0-cli-init-repo.1")]
    [InlineData("")]
    public void CreateDefault_Version_SetsDefaultsAndVersionUnchanged(string cliVersion)
    {
        // Arrange — the version is given by the theory data

        // Act
        var config = ShadeKitConfig.CreateDefault(cliVersion);

        // Assert
        config.SchemaVersion.Should().Be(1);
        config.DefaultProfile.Should().Be("feature");
        config.Trackers.Should().BeEquivalentTo(new Dictionary<string, string> { ["github.com"] = "gh" });
        config.Report.Should().Be("ask");
        config.CoverageThreshold.Should().BeNull();
        config.InitializedWith.Should().Be(cliVersion);
        config.ReviewSkill.Should().BeNull();
        config.SimplifySkill.Should().BeNull();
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
    public void Serialize_ReviewSkillSet_WritesString()
    {
        // Arrange
        var config = ShadeKitConfig.CreateDefault("1.2.0") with { ReviewSkill = "code-review" };

        // Act
        var json = ShadeKitJson.Serialize(config);

        // Assert — reviewSkill comes right before simplifySkill, the last field
        json.Should().EndWith(
            "\"initializedWith\": \"1.2.0\",\n  \"reviewSkill\": \"code-review\",\n  \"simplifySkill\": null\n}\n");
    }

    [Fact]
    public void Serialize_SimplifySkillSet_WritesString()
    {
        // Arrange
        var config = ShadeKitConfig.CreateDefault("1.2.0") with { SimplifySkill = "code-simplifier" };

        // Act
        var json = ShadeKitJson.Serialize(config);

        // Assert — simplifySkill is the last field, after reviewSkill
        json.Should().EndWith("\"reviewSkill\": null,\n  \"simplifySkill\": \"code-simplifier\"\n}\n");
    }

    [Fact]
    public void CreateDefault_NullVersion_ThrowsArgumentNullException()
    {
        // Arrange
        string? cliVersion = null;

        // Act
        var act = () => ShadeKitConfig.CreateDefault(cliVersion!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("cliVersion");
    }
}
