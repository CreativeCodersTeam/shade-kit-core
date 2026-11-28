using System.Reflection;
using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Architecture;

public class ArchitectureTests
{
    private const string CliFrameworkPrefix = "CreativeCoders.Cli.";

    private static readonly Assembly CoreAssembly = typeof(InitService).Assembly;

    private static readonly Assembly CliAssembly = typeof(ShadeKitApp).Assembly;

    [Fact]
    [Trait("Requirement", "NFR-8")]
    public void CoreAssembly_TransitiveReferences_ContainNoCliFramework()
    {
        // Act
        var references = CollectTransitiveReferenceNames(CoreAssembly);

        // Assert
        references.Should().NotBeEmpty();
        references.Should().NotContain(name => name.StartsWith(CliFrameworkPrefix, StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Requirement", "AC-23")]
    public async Task CliFramework_ReferencesAndDiscovery_OnlyCliUsesFrameworkAndHostRunsInit()
    {
        // Arrange
        using var directory = TempDirectory.Create();

        // Act
        var cliReferences = CliAssembly.GetReferencedAssemblies().Select(reference => reference.Name).ToArray();
        var coreTransitiveReferences = CollectTransitiveReferenceNames(CoreAssembly);
        var result = await ShadeKitProcess.RunAsync(directory.Path, "init", "--json");

        // Assert
        cliReferences.Should().Contain(["CreativeCoders.Cli.Core", "CreativeCoders.Cli.Hosting"]);
        coreTransitiveReferences.Should()
            .NotContain(name => name.StartsWith(CliFrameworkPrefix, StringComparison.Ordinal));
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
        using var document = JsonDocument.Parse(result.StandardOutput);
        document.RootElement.GetProperty("error").GetProperty("code").GetString()
            .Should().Be(ShadeKitCodes.NotAGitRepo);
    }

    private static HashSet<string> CollectTransitiveReferenceNames(Assembly root)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<Assembly>([root]);

        while (pending.Count > 0)
        {
            foreach (var reference in pending.Pop().GetReferencedAssemblies())
            {
                if (reference.Name is not null && names.Add(reference.Name))
                {
                    pending.Push(Assembly.Load(reference));
                }
            }
        }

        return names;
    }
}
