using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Versions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Versions;

public class BuildMetadataTests
{
    [Theory]
    [InlineData("1.2.0+abc123", "1.2.0")]
    [InlineData("1.2.0-beta.1+sha.abc+extra", "1.2.0-beta.1")]
    [InlineData("+abc123", "")]
    [Trait("Requirement", "cli-version-command:FR-8")]
    public void Strip_VersionWithBuildMetadata_ReturnsPartBeforePlus(string version, string expected)
    {
        // Act
        var stripped = BuildMetadata.Strip(version);

        // Assert
        stripped.Should().Be(expected);
    }

    [Theory]
    [InlineData("1.2.0")]
    [InlineData("1.2.0-beta.1")]
    [InlineData("")]
    [Trait("Requirement", "cli-version-command:FR-8")]
    public void Strip_VersionWithoutBuildMetadata_ReturnsVersionUnchanged(string version)
    {
        // Act
        var stripped = BuildMetadata.Strip(version);

        // Assert
        stripped.Should().Be(version);
    }

    [Fact]
    [Trait("Requirement", "cli-version-command:FR-8")]
    public void Strip_NullVersion_ThrowsArgumentNullException()
    {
        // Act
        var act = () => BuildMetadata.Strip(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("version");
    }
}
