using System.Reflection;
using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.Cli.Hosting;
using CreativeCoders.ShadeKit.Cli.Init;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.SysConsole.Cli.Parsing;
using CreativeCoders.SysConsole.Cli.Parsing.Exceptions;
using CreativeCoders.SysConsole.Cli.Parsing.OptionProperties;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Boundary;

public class UsageErrorBoundaryTests
{
    private const string JsonOption = "--json";

    private static readonly PropertyInfo JsonProperty =
        typeof(InitOptions).GetProperty(nameof(InitOptions.Json))
        ?? throw new InvalidOperationException("InitOptions.Json not found.");

    private static readonly OptionParameterAttribute JsonAttribute = new OptionParameterAttribute("json");

    [Theory]
    [InlineData(1, ShadeKitExitCodes.Failure)]
    [InlineData(2, ShadeKitExitCodes.Usage)]
    [InlineData(CliExitCodes.Success, ShadeKitExitCodes.Success)]
    [InlineData(CliExitCodes.CommandNotFound, ShadeKitExitCodes.Usage)]
    [InlineData(CliExitCodes.CommandCreationFailed, ShadeKitExitCodes.Usage)]
    [InlineData(CliExitCodes.CommandResultUnknown, ShadeKitExitCodes.Usage)]
    [InlineData(CliExitCodes.CommandOptionsInvalid, ShadeKitExitCodes.Usage)]
    [InlineData(CliExitCodes.PreProcessorFailed, ShadeKitExitCodes.Usage)]
    [InlineData(CliExitCodes.PostProcessorFailed, ShadeKitExitCodes.Usage)]
    [InlineData(3, ShadeKitExitCodes.Usage)]
    [InlineData(-1, ShadeKitExitCodes.Usage)]
    [InlineData(int.MaxValue, ShadeKitExitCodes.Usage)]
    [Trait("Requirement", "FR-23")]
    public void MapExitCode_HostExitCode_ReturnsZeroOneOrTwo(int hostExitCode, int expectedExitCode)
    {
        // Act
        var exitCode = UsageErrorBoundary.MapExitCode(hostExitCode);

        // Assert
        exitCode.Should().Be(expectedExitCode);
    }

    // Arguments and the arguments after MoveFlagsToEnd.
    public static TheoryData<string[], string[]> FlagOrders => new TheoryData<string[], string[]>
    {
        { ["feature", "show", JsonOption, "a-1"], ["feature", "show", "a-1", JsonOption] },
        { ["feature", "show", JsonOption, "true", "a-1"], ["feature", "show", "true", "a-1", JsonOption] },
        { ["feature", "current", JsonOption, "extra"], ["feature", "current", "extra", JsonOption] },
        { ["init", JsonOption, "extra"], ["init", "extra", JsonOption] },
        { ["feature", "drop", "--yes", "a-1"], ["feature", "drop", "a-1", "--yes"] },
        { ["update", "--force", "extra"], ["update", "extra", "--force"] },
        {
            ["install", "--force", "--agent", JsonOption, "claude"],
            ["install", "--agent", "claude", "--force", JsonOption]
        },
        {
            ["feature", "list", "--active", JsonOption, "--phase", "new"],
            ["feature", "list", "--phase", "new", "--active", JsonOption]
        },
        {
            ["feature", "list", JsonOption, "--phase", "new", "--active"],
            ["feature", "list", "--phase", "new", JsonOption, "--active"]
        },
        { ["feature", "new", "--source", JsonOption], ["feature", "new", "--source", JsonOption] },
        {
            ["feature", "new", "--source", JsonOption, "text"], ["feature", "new", "--source", "text", JsonOption]
        },
        { ["init", "--JSON", "extra"], ["init", "--JSON", "extra"] },
        { ["feature", "new", "--source=--json"], ["feature", "new", "--source=--json"] },
        { [JsonOption, JsonOption, "init"], ["init", JsonOption, JsonOption] },
        { [], [] }
    };

    [Theory]
    [MemberData(nameof(FlagOrders))]
    [Trait("Requirement", "cli-feature-commands:IF-1")]
    [Trait("Requirement", "cli-feature-commands:FR-4")]
    [Trait("Requirement", "cli-skill-install:FR-6")]
    public void MoveFlagsToEnd_Arguments_MovesBareFlagsToEndInTheirOrder(string[] args, string[] expected)
    {
        // Arrange
        var original = args.ToArray();

        // Act
        var moved = UsageErrorBoundary.MoveFlagsToEnd(args);

        // Assert
        moved.Should().Equal(expected);
        args.Should().Equal(original);
    }

    [Fact]
    public void MoveFlagsToEnd_NullArguments_ThrowsArgumentNullException()
    {
        // Act
        var act = () => UsageErrorBoundary.MoveFlagsToEnd(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("args");
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-1")]
    public async Task RunAsync_JsonBeforeValue_PassesFlagsLastToHost()
    {
        // Arrange
        string[]? hostArgs = null;
        using var standardOutput = new StringWriter();
        using var standardError = new StringWriter();

        // Act
        var exitCode = await UsageErrorBoundary.RunAsync(["feature", "show", JsonOption, "a-1"], args =>
        {
            hostArgs = args;

            return Task.FromResult(ShadeKitExitCodes.Success);
        }, standardOutput, standardError);

        // Assert
        exitCode.Should().Be(ShadeKitExitCodes.Success);
        hostArgs.Should().Equal("feature", "show", "a-1", JsonOption);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-4")]
    public async Task RunAsync_ParserThrowsWithJsonBeforeValue_WritesUsageEnvelope()
    {
        // Arrange
        var exception = new NotAllArgumentsMatchException(
            [new OptionArgument { Kind = OptionArgumentKind.Value, Value = "extra" }]);
        using var standardOutput = new StringWriter();
        using var standardError = new StringWriter();

        // Act
        var exitCode = await UsageErrorBoundary.RunAsync(["feature", "current", JsonOption, "extra"],
            _ => Task.FromException<int>(exception), standardOutput, standardError);

        // Assert
        exitCode.Should().Be(ShadeKitExitCodes.Usage);
        standardError.ToString().Should().BeEmpty();
        ReadUsageErrorMessage(standardOutput.ToString()).Should().Be("Unknown arguments: extra");
    }

    [Theory]
    [InlineData(nameof(NotAllArgumentsMatchException), true)]
    [InlineData(nameof(NotAllArgumentsMatchException), false)]
    [InlineData(nameof(RequiredArgumentMissingException), true)]
    [InlineData(nameof(RequiredArgumentMissingException), false)]
    [InlineData(nameof(OptionParserException), true)]
    [InlineData(nameof(OptionParserException), false)]
    [Trait("Requirement", "FR-28")]
    public async Task RunAsync_ParserThrows_ReturnsTwoAndUsageEnvelopeOnlyWithJson(string exceptionType, bool withJson)
    {
        // Arrange
        var exception = CreateParserException(exceptionType);
        string[] args = withJson ? ["init", "--bogus", JsonOption] : ["init", "--bogus"];
        using var standardOutput = new StringWriter();
        using var standardError = new StringWriter();

        // Act
        var exitCode = await UsageErrorBoundary.RunAsync(args, _ => Task.FromException<int>(exception),
            standardOutput, standardError);

        // Assert
        exitCode.Should().Be(ShadeKitExitCodes.Usage);
        if (withJson)
        {
            standardError.ToString().Should().BeEmpty();
            var message = ReadUsageErrorMessage(standardOutput.ToString());
            message.Should().NotBeNullOrWhiteSpace();
            standardOutput.ToString().Should().Be(ShadeKitJson.Serialize(
                Envelope<object>.Failure(new ShadeKitError(ShadeKitCodes.UsageError, message), [])));
        }
        else
        {
            standardOutput.ToString().Should().BeEmpty();
            var text = standardError.ToString();
            text.Should().EndWith(Environment.NewLine);
            text.TrimEnd().Should().NotBeEmpty().And.NotContain("\n");
        }
    }

    [Theory]
    [InlineData(ShadeKitExitCodes.Success, ShadeKitExitCodes.Success)]
    [InlineData(ShadeKitExitCodes.Failure, ShadeKitExitCodes.Failure)]
    [InlineData(CliExitCodes.CommandNotFound, ShadeKitExitCodes.Usage)]
    [Trait("Requirement", "FR-28")]
    public async Task RunAsync_HostReturnsExitCode_ReturnsMappedExitCodeAndWritesNothing(int hostExitCode,
        int expectedExitCode)
    {
        // Arrange
        using var standardOutput = new StringWriter();
        using var standardError = new StringWriter();

        // Act
        var exitCode = await UsageErrorBoundary.RunAsync(["init", JsonOption], _ => Task.FromResult(hostExitCode),
            standardOutput, standardError);

        // Assert
        exitCode.Should().Be(expectedExitCode);
        standardOutput.ToString().Should().BeEmpty();
        standardError.ToString().Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "FR-28")]
    public async Task RunAsync_JsonOptionInOtherCase_WritesTextMessageInsteadOfEnvelope()
    {
        // Arrange
        var exception = CreateParserException(nameof(NotAllArgumentsMatchException));
        using var standardOutput = new StringWriter();
        using var standardError = new StringWriter();

        // Act
        var exitCode = await UsageErrorBoundary.RunAsync(["init", "--JSON"], _ => Task.FromException<int>(exception),
            standardOutput, standardError);

        // Assert
        exitCode.Should().Be(ShadeKitExitCodes.Usage);
        standardOutput.ToString().Should().BeEmpty();
        standardError.ToString().Should().NotBeEmpty();
    }

    [Fact]
    [Trait("Requirement", "FR-28")]
    public async Task RunAsync_HostThrowsSynchronously_ReturnsUsageExitCode()
    {
        // Arrange
        var exception = CreateParserException(nameof(NotAllArgumentsMatchException));
        using var standardOutput = new StringWriter();
        using var standardError = new StringWriter();

        // Act
        var exitCode = await UsageErrorBoundary.RunAsync(["init", "--bogus"], _ => throw exception,
            standardOutput, standardError);

        // Assert
        exitCode.Should().Be(ShadeKitExitCodes.Usage);
        standardError.ToString().Should().NotBeEmpty();
    }

    [Theory]
    [InlineData("long", "Usage error: Unknown arguments: --bogus")]
    [InlineData("short-with-value", "Usage error: Unknown arguments: -x 1")]
    [InlineData("value", "Usage error: Unknown arguments: stray")]
    [InlineData("required", "Usage error: Required argument missing: --json")]
    [Trait("Requirement", "FR-28")]
    public async Task RunAsync_ParserThrows_MessageNamesOffendingArgument(string argumentCase, string expectedLine)
    {
        // Arrange
        Exception exception = argumentCase switch
        {
            "long" => CreateParserException(nameof(NotAllArgumentsMatchException)),
            "short-with-value" => new NotAllArgumentsMatchException(
                [new OptionArgument { Kind = OptionArgumentKind.ShortName, OptionName = "x", Value = "1" }]),
            "value" => new NotAllArgumentsMatchException(
                [new OptionArgument { Kind = OptionArgumentKind.Value, Value = "stray" }]),
            _ => CreateParserException(nameof(RequiredArgumentMissingException))
        };
        using var standardOutput = new StringWriter();
        using var standardError = new StringWriter();

        // Act
        await UsageErrorBoundary.RunAsync(["init"], _ => Task.FromException<int>(exception), standardOutput,
            standardError);

        // Assert
        standardError.ToString().Should().Be(expectedLine + Environment.NewLine);
    }

    [Fact]
    public async Task RunAsync_HostThrowsOtherException_PropagatesException()
    {
        // Arrange
        var exception = new InvalidOperationException("unexpected");
        using var standardOutput = new StringWriter();
        using var standardError = new StringWriter();

        // Act
        var act = () => UsageErrorBoundary.RunAsync(["init", JsonOption], _ => Task.FromException<int>(exception),
            standardOutput, standardError);

        // Assert
        (await act.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(exception);
        standardOutput.ToString().Should().BeEmpty();
        standardError.ToString().Should().BeEmpty();
    }

    private static Exception CreateParserException(string exceptionType)
    {
        return exceptionType switch
        {
            nameof(NotAllArgumentsMatchException) => new NotAllArgumentsMatchException(
                [new OptionArgument { Kind = OptionArgumentKind.LongName, OptionName = "bogus" }]),
            nameof(RequiredArgumentMissingException) => new RequiredArgumentMissingException(JsonProperty,
                JsonAttribute),
            nameof(OptionParserException) => new OptionParserException(
                new OptionParameterProperty(JsonProperty, JsonAttribute), new InitOptions(), []),
            _ => throw new ArgumentOutOfRangeException(nameof(exceptionType), exceptionType, "Unknown exception type.")
        };
    }

    private static string? ReadUsageErrorMessage(string standardOutput)
    {
        using var document = JsonDocument.Parse(standardOutput);
        var root = document.RootElement;

        root.GetProperty("ok").GetBoolean().Should().BeFalse();
        root.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
        root.GetProperty("warnings").GetArrayLength().Should().Be(0);
        var error = root.GetProperty("error");
        error.GetProperty("code").GetString().Should().Be(ShadeKitCodes.UsageError);

        return error.GetProperty("message").GetString();
    }
}
