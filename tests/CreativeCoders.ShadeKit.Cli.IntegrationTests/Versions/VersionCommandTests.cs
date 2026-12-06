using System.Reflection;
using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Versions;

// Runs the built CLI as a child process and checks only the CLI contract of `version`: arguments, exit codes, and
// stdout. Every run uses an empty temporary directory, because `version` needs no repository.
public class VersionCommandTests
{
    private const string VersionCommand = "version";

    private const string JsonOption = "--json";

    private const int ExpectedContract = 1;

    private static readonly string[] EnvelopeProperties = ["ok", "data", "warnings", "error"];

    private static readonly string[] DataProperties = ["version", "contract"];

    // The SemVer version the CLI must report: the informational version of the built CLI assembly up to the first '+'.
    // The SDK always emits an informational version; a missing one would be a build defect, so '!' is safe here.
    // The strip rule is re-implemented on purpose: the test must not use BuildMetadata.Strip as its own oracle.
    private static string ExpectedVersion
    {
        get
        {
            var informationalVersion = typeof(ShadeKitApp).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
            var separatorIndex = informationalVersion.IndexOf('+', StringComparison.Ordinal);

            return separatorIndex < 0 ? informationalVersion : informationalVersion[..separatorIndex];
        }
    }

    [Fact]
    [Trait("Requirement", "cli-version-command:FR-4")]
    public async Task Version_Json_WritesOneEnvelopeWithVersionAndContract()
    {
        // Arrange
        using var directory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunAsync(directory.Path, VersionCommand, JsonOption);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        result.StandardOutput.Should().StartWith("{").And.EndWith("}\n");
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.EnumerateObject().Select(property => property.Name).Should().Equal(EnvelopeProperties);
        envelope.GetProperty("ok").GetBoolean().Should().BeTrue();
        envelope.GetProperty("warnings").GetArrayLength().Should().Be(0);
        envelope.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
        var data = envelope.GetProperty("data");
        data.EnumerateObject().Select(property => property.Name).Should().Equal(DataProperties);
        data.GetProperty("version").GetString().Should().Be(ExpectedVersion).And.NotContain("+");
        data.GetProperty("contract").GetInt32().Should().Be(ExpectedContract);
    }

    [Fact]
    [Trait("Requirement", "cli-version-command:FR-5")]
    public async Task Version_Text_WritesVersionAndContractLines()
    {
        // Arrange
        using var directory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunAsync(directory.Path, VersionCommand);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        result.StandardOutput.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0)
            .Should().Equal($"shade-kit {ExpectedVersion}", $"CLI contract {ExpectedContract}");
    }

    [Theory]
    [InlineData("--foo", JsonOption)]
    [InlineData("--feature", "x", JsonOption)]
    [InlineData("stray", JsonOption)]
    [Trait("Requirement", "cli-version-command:FR-1")]
    public async Task Version_UnknownArgumentWithJson_WritesUsageErrorEnvelope(params string[] extraArgs)
    {
        // Arrange
        using var directory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunAsync(directory.Path, [VersionCommand, .. extraArgs]);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Usage, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        using var document = JsonDocument.Parse(result.StandardOutput);
        document.RootElement.GetProperty("ok").GetBoolean().Should().BeFalse();
        result.ErrorCode().Should().Be(ShadeKitCodes.UsageError);
    }

    [Theory]
    [InlineData("--foo")]
    [InlineData("stray")]
    [Trait("Requirement", "cli-version-command:FR-1")]
    public async Task Version_UnknownArgumentWithoutJson_WritesUsageErrorToStandardError(params string[] extraArgs)
    {
        // Arrange
        using var directory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunAsync(directory.Path, [VersionCommand, .. extraArgs]);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Usage, result.StandardOutput + result.StandardError);
        result.StandardOutput.Should().BeEmpty();
        result.StandardError.Should().NotBeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-version-command:FR-6")]
    public async Task Version_OutsideGitRepository_Succeeds()
    {
        // Arrange
        // TempDirectory sets GIT_CEILING_DIRECTORIES to its base, so the new directory is not inside any repository.
        using var directory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunAsync(directory.Path, VersionCommand, JsonOption);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        using var document = JsonDocument.Parse(result.StandardOutput);
        document.RootElement.GetProperty("ok").GetBoolean().Should().BeTrue();
        Directory.EnumerateFileSystemEntries(directory.Path).Should().BeEmpty();
    }
}
