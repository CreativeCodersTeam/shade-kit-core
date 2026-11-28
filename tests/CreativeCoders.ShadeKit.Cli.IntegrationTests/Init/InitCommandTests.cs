using System.Reflection;
using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.Cli.Core;
using CreativeCoders.ShadeKit.Cli.Init;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.SysConsole.Cli.Parsing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

public class InitCommandTests
{
    [Fact]
    [Trait("Requirement", "IF-1")]
    public void InitCommand_Attributes_DeclareInitWithJsonSwitchAndStrictOptions()
    {
        // Arrange
        var commandType = typeof(InitCommand);
        var optionsType = typeof(InitOptions);

        // Act
        var commandAttribute = commandType.GetCustomAttribute<CliCommandAttribute>();
        var optionsAttribute = optionsType.GetCustomAttribute<OptionsAttribute>();
        var optionProperties = optionsType.GetProperties()
            .Select(property => (Property: property, Attribute: property.GetCustomAttribute<OptionParameterAttribute>()))
            .Where(option => option.Attribute is not null)
            .ToArray();

        // Assert
        commandAttribute.Should().NotBeNull();
        commandAttribute.Commands.Should().Equal("init");
        commandType.Should().Implement<ICliCommand<InitOptions>>();
        optionsAttribute.Should().NotBeNull();
        optionsAttribute.AllArgsMustMatch.Should().BeTrue();
        optionProperties.Should().ContainSingle();
        optionProperties[0].Attribute!.LongName.Should().Be("json");
        optionProperties[0].Attribute!.ShortName.Should().BeNull();
        optionProperties[0].Property.PropertyType.Should().Be<bool>();
    }

    [Fact]
    [Trait("Requirement", "FR-22")]
    public async Task Init_JsonOutsideRepository_StdoutIsExactlyOneEnvelope()
    {
        // Arrange
        using var directory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunAsync(directory.Path, "init", "--json");

        // Assert
        result.StandardOutput.Should().StartWith("{").And.EndWith("}\n");
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.GetProperty("ok").GetBoolean().Should().BeFalse();
        envelope.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
        envelope.GetProperty("warnings").GetArrayLength().Should().Be(0);
        envelope.GetProperty("error").GetProperty("code").GetString().Should().Be(ShadeKitCodes.NotAGitRepo);
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
    }

    [Fact]
    [Trait("Requirement", "FR-22")]
    public async Task Init_JsonInsideRepository_StdoutIsExactlyOneSuccessEnvelope()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.StandardOutput.Should().StartWith("{").And.EndWith("}\n");
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.GetProperty("ok").GetBoolean().Should().BeTrue();
        envelope.GetProperty("data").GetProperty("root").GetString().Should().Be(repository.Root);
        envelope.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
        result.StandardError.Should().BeEmpty();
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success);
    }

    [Fact]
    [Trait("Requirement", "FR-21")]
    public async Task Init_TextOutsideRepository_PrintsErrorLineWithoutEnvelope()
    {
        // Arrange
        using var directory = TempDirectory.Create();

        // Act
        var result = await ShadeKitProcess.RunAsync(directory.Path, "init");

        // Assert
        result.StandardOutput.Should()
            .Be($"Error {ShadeKitCodes.NotAGitRepo}: '{directory.Path}' is not inside a git working tree.\n");
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure);
    }

    [Fact]
    [Trait("Requirement", "NFR-3")]
    public async Task Init_StdinClosed_CompletesWithoutWaitingForInput()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success);
        result.StandardOutput.Should().Contain(repository.Root);
        result.StandardError.Should().BeEmpty();
    }
}
