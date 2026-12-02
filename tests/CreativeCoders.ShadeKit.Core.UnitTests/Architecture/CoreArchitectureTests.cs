using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Architecture;

public class CoreArchitectureTests
{
    private const string CliFrameworkPrefix = "CreativeCoders.Cli";

    [Fact]
    [Trait("Requirement", "cli-feature-commands:NFR-6")]
    public void CoreAssembly_ReferencedAssemblies_ExcludeCliFramework()
    {
        // Arrange
        var coreAssembly = typeof(ShadeKitCodes).Assembly;

        // Act
        var referencedNames = coreAssembly.GetReferencedAssemblies().Select(name => name.Name).ToList();

        // Assert
        coreAssembly.GetName().Name.Should().Be("CreativeCoders.ShadeKit.Core");
        referencedNames.Should().NotBeEmpty();
        referencedNames.Should().NotContain(name =>
            name != null && name.StartsWith(CliFrameworkPrefix, StringComparison.Ordinal));
    }
}
