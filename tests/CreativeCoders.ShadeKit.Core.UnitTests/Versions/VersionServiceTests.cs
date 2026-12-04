using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Versions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Versions;

public class VersionServiceTests
{
    [Fact]
    [Trait("Requirement", "cli-version-command:FR-2")]
    public void GetVersion_Version_ReturnsVersionUnchanged()
    {
        // Arrange
        var sut = new VersionService();

        // Act
        var envelope = sut.GetVersion("1.2.0-alpha.3");

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Data.Should().NotBeNull();
        envelope.Data.Version.Should().Be("1.2.0-alpha.3");
    }

    [Theory]
    [InlineData("1.2.0")]
    [InlineData("0.0.1")]
    [InlineData("2.0.0-beta.1")]
    [Trait("Requirement", "cli-version-command:FR-3")]
    public void GetVersion_AnyVersion_ReturnsCurrentCliContractWithoutWarnings(string cliVersion)
    {
        // Arrange
        var sut = new VersionService();

        // Act
        var envelope = sut.GetVersion(cliVersion);

        // Assert
        envelope.Ok.Should().BeTrue();
        envelope.Error.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Data.Should().NotBeNull();
        // A literal, not CliContract.Current: a change of the contract number must turn this test red.
        envelope.Data.Contract.Should().Be(1);
    }

    [Fact]
    [Trait("Requirement", "cli-version-command:FR-2")]
    public void GetVersion_NullVersion_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new VersionService();

        // Act
        var act = () => sut.GetVersion(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("cliVersion");
    }
}
