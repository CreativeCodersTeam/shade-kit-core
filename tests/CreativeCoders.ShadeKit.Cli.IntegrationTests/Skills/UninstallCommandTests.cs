using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Cli.Uninstall;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using FakeItEasy;
using Spectre.Console.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Skills;

public sealed class UninstallCommandTests : IDisposable
{
    private const string CliVersion = "1.2.0";

    private static readonly Envelope<SkillInstallationData> Success = Envelope<SkillInstallationData>.Success(
        new SkillInstallationData(CliVersion, [new SkillDirectoryReport("/skills", ["claude"], [])]), []);

    private readonly ISkillUninstallService _service = A.Fake<ISkillUninstallService>();

    private readonly IJsonOutput _jsonOutput = A.Fake<IJsonOutput>();

    private readonly TestConsole _console = new TestConsole();

    public void Dispose()
    {
        _console.Dispose();
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ExecuteAsync_Options_PassesAgentsForceAndCliVersion(bool force, bool json)
    {
        // Arrange
        SkillUninstallRequest? request = null;
        A.CallTo(() => _service.Uninstall(A<SkillUninstallRequest>._))
            .Invokes((SkillUninstallRequest passed) => request = passed)
            .Returns(Success);

        // Act
        var result = await CreateCommand().ExecuteAsync(
            new UninstallOptions { Agent = "claude,codex", Force = force, Json = json });

        // Assert
        request.Should().Be(new SkillUninstallRequest("claude,codex", force, CliVersion));
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success);
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_Json_WritesEnvelopeInsteadOfText(bool json)
    {
        // Arrange
        A.CallTo(() => _service.Uninstall(A<SkillUninstallRequest>._)).Returns(Success);

        // Act
        await CreateCommand().ExecuteAsync(new UninstallOptions { Json = json });

        // Assert
        A.CallTo(() => _jsonOutput.Write(ShadeKitJson.Serialize(Success)))
            .MustHaveHappened(json ? 1 : 0, Times.Exactly);
        _console.Output.Contains("/skills", StringComparison.Ordinal).Should().Be(!json);
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    [InlineData(ShadeKitCodes.SkillConflict, ShadeKitExitCodes.Failure)]
    [InlineData(ShadeKitCodes.UsageError, ShadeKitExitCodes.Usage)]
    public async Task ExecuteAsync_ServiceFails_ReturnsExitCodeOfError(string code, int expectedExitCode)
    {
        // Arrange
        A.CallTo(() => _service.Uninstall(A<SkillUninstallRequest>._))
            .Returns(Envelope<SkillInstallationData>.Failure(new ShadeKitError(code, "x"), []));

        // Act
        var result = await CreateCommand().ExecuteAsync(new UninstallOptions());

        // Assert
        result.ExitCode.Should().Be(expectedExitCode);
    }

    private UninstallCommand CreateCommand()
    {
        return new UninstallCommand(new CliInfo(CliVersion), _service, _jsonOutput, _console);
    }
}
