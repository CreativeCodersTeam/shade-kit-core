using System.Reflection;
using System.Reflection.Emit;
using AwesomeAssertions;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests;

public class ShadeKitAppTests
{
    private const string FallbackVersion = "0.0.1";

    [Theory]
    [InlineData("1.2.3-beta.4+abc123", "1.2.3-beta.4")]
    [InlineData("1.2.0", "1.2.0")]
    [InlineData("1.2.0+a+b", "1.2.0")]
    [InlineData("1.2.0+", "1.2.0")]
    [InlineData("0.9.0-cli-init-repo.1+5.Branch.x.Sha.y", "0.9.0-cli-init-repo.1")]
    [Trait("Requirement", "cli-version-command:FR-2")]
    public void GetVersion_AssemblyWithAttribute_ReturnsVersionWithoutBuildMetadata(string informationalVersion,
        string expectedVersion)
    {
        // Arrange
        var assembly = CreateDynamicAssembly(informationalVersion);

        // Act
        var version = ShadeKitApp.GetVersion(assembly);

        // Assert
        version.Should().Be(expectedVersion);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    [InlineData("+abc")]
    [InlineData(" +abc")]
    [Trait("Requirement", "cli-version-command:FR-7")]
    public void GetVersion_NoVersionBeforeBuildMetadata_ReturnsFallbackVersion(string? informationalVersion)
    {
        // Arrange
        var assembly = CreateDynamicAssembly(informationalVersion);

        // Act
        var version = ShadeKitApp.GetVersion(assembly);

        // Assert
        version.Should().Be(FallbackVersion);
    }

    [Fact]
    [Trait("Requirement", "cli-version-command:FR-7")]
    public void GetVersion_NullAssembly_ThrowsArgumentNullException()
    {
        // Act
        var act = () => ShadeKitApp.GetVersion(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("assembly");
    }

    [Fact]
    [Trait("Requirement", "cli-version-command:FR-2")]
    public void CliVersion_CliAssembly_ReturnsVersionOfCliAssemblyWithoutBuildMetadata()
    {
        // Arrange — the strip rule is re-implemented on purpose, so BuildMetadata.Strip is not its own oracle
        var informationalVersion = typeof(ShadeKitApp).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var expected = informationalVersion.Split('+')[0];

        // Act
        var version = ShadeKitApp.CliVersion;

        // Assert
        version.Should().Be(expected);
    }

    // A dynamic assembly carries only the attributes set on it, so without a value it has no informational version.
    private static AssemblyBuilder CreateDynamicAssembly(string? informationalVersion)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName($"ShadeKitAppTests.{Guid.NewGuid():N}"), AssemblyBuilderAccess.RunAndCollect);

        if (informationalVersion is not null)
        {
            var constructor = typeof(AssemblyInformationalVersionAttribute).GetConstructor([typeof(string)])!;
            assembly.SetCustomAttribute(new CustomAttributeBuilder(constructor, [informationalVersion]));
        }

        return assembly;
    }
}
