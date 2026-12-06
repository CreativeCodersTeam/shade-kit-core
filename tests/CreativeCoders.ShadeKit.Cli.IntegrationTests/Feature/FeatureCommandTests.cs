using System.Text.Json;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Feature;

// Runs the built CLI as a child process and checks only the CLI contract: arguments, exit codes, and stdout. Every
// `feature new` call uses a text source, so no test starts `gh` (NFR-9).
public class FeatureCommandTests
{
    private const string JsonOption = "--json";

    private const string ExistingFeatureId = "a-1";

    private const string DoneFeatureId = "b-2";

    private const string PointerToExistingFeature = """
                                                    {
                                                      "schemaVersion": 1,
                                                      "id": "a-1"
                                                    }

                                                    """;

    private static readonly string[] EnvelopeProperties = ["ok", "data", "warnings", "error"];

    // Every form of spec §6.1, with and without --json.
    public static TheoryData<string[]> SpecifiedForms => new TheoryData<string[]>
    {
        { ["feature", "new", "--source", "Add a CSV export"] },
        { ["feature", "new", "--source", "Add a CSV export", JsonOption] },
        {
            [
                "feature", "new", "--source", "Add a CSV export", "--title", "CSV export", "--slug", "csv-export",
                "--profile", "bugfix", JsonOption
            ]
        },
        { ["feature", "new", "--source", "Fix the login", "--profile", "feature", JsonOption] },
        { ["feature", "list"] },
        { ["feature", "list", JsonOption] },
        { ["feature", "list", "--phase", "new", JsonOption] },
        { ["feature", "list", "--phase", "new,spec", JsonOption] },
        { ["feature", "list", "--active", JsonOption] },
        { ["feature", "current"] },
        { ["feature", "current", JsonOption] },
        { ["feature", "show"] },
        { ["feature", "show", JsonOption] },
        { ["feature", "show", ExistingFeatureId, JsonOption] },
        { ["feature", "set", ExistingFeatureId] },
        { ["feature", "set", ExistingFeatureId, JsonOption] }
    };

    // Arguments, expected exit code, expected error code.
    public static TheoryData<string[], int, string> ErrorCases => new TheoryData<string[], int, string>
    {
        { ["feature", "show", "unknown-id", JsonOption], ShadeKitExitCodes.Failure, ShadeKitCodes.FeatureNotFound },
        { ["feature", "set", "unknown-id", JsonOption], ShadeKitExitCodes.Failure, ShadeKitCodes.FeatureNotFound },
        {
            ["feature", "new", "--source", "Add a CSV export", "--profile", "quick", JsonOption],
            ShadeKitExitCodes.Usage, ShadeKitCodes.UsageError
        },
        { ["feature", "list", "--phase", "foo", JsonOption], ShadeKitExitCodes.Usage, ShadeKitCodes.UsageError },
        { ["feature", "set", "../x", JsonOption], ShadeKitExitCodes.Usage, ShadeKitCodes.UsageError },
        {
            ["feature", "list", "--phase", "new", "--active", JsonOption], ShadeKitExitCodes.Usage,
            ShadeKitCodes.UsageError
        },
        { ["feature", "new", JsonOption], ShadeKitExitCodes.Usage, ShadeKitCodes.UsageError },
        { ["feature", "new", "--source", "", JsonOption], ShadeKitExitCodes.Usage, ShadeKitCodes.UsageError },
        { ["feature", "new", "--source", JsonOption], ShadeKitExitCodes.Usage, ShadeKitCodes.UsageError },
        { ["feature", "set", JsonOption], ShadeKitExitCodes.Usage, ShadeKitCodes.UsageError }
    };

    // One unknown option or extra argument per command.
    public static TheoryData<string[]> UnknownArguments => new TheoryData<string[]>
    {
        { ["feature", "new", "--source", "Add a CSV export", "--bogus", JsonOption] },
        { ["feature", "list", "--bogus", JsonOption] },
        { ["feature", "current", "--bogus", JsonOption] },
        { ["feature", "current", "stray", JsonOption] },
        { ["feature", "show", "--bogus", JsonOption] },
        { ["feature", "show", ExistingFeatureId, "stray", JsonOption] },
        { ["feature", "set", ExistingFeatureId, "--bogus", JsonOption] },
        { ["feature", "set", ExistingFeatureId, "stray", JsonOption] }
    };

    // Every command once with --json; a repository without .shadekit/config.json.
    public static TheoryData<string[]> JsonCommands => new TheoryData<string[]>
    {
        { ["feature", "new", "--source", "Add a CSV export", JsonOption] },
        { ["feature", "list", JsonOption] },
        { ["feature", "current", JsonOption] },
        { ["feature", "show", JsonOption] },
        { ["feature", "show", ExistingFeatureId, JsonOption] },
        { ["feature", "set", ExistingFeatureId, JsonOption] }
    };

    // Success, domain-error, and usage-error envelopes of every command.
    public static TheoryData<string[]> EnvelopeCases => new TheoryData<string[]>
    {
        { ["feature", "new", "--source", "Add a CSV export", JsonOption] },
        { ["feature", "new", "--source", "Add a CSV export", "--profile", "quick", JsonOption] },
        { ["feature", "list", JsonOption] },
        { ["feature", "list", "--bogus", JsonOption] },
        { ["feature", "current", JsonOption] },
        { ["feature", "show", JsonOption] },
        { ["feature", "show", "unknown-id", JsonOption] },
        { ["feature", "set", ExistingFeatureId, JsonOption] },
        { ["feature", "set", JsonOption] }
    };

    [Theory]
    [MemberData(nameof(SpecifiedForms))]
    [Trait("Requirement", "cli-feature-commands:IF-1")]
    public async Task FeatureCommands_SpecifiedArguments_AreAccepted(string[] args)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        if (args.Contains(JsonOption))
        {
            using var document = JsonDocument.Parse(result.StandardOutput);
            document.RootElement.GetProperty("ok").GetBoolean().Should().BeTrue();
            document.RootElement.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
        }
    }

    [Theory]
    [MemberData(nameof(ErrorCases))]
    [Trait("Requirement", "cli-feature-commands:FR-3")]
    public async Task FeatureCommands_DomainOrUsageErrors_ExitWithOneOrTwo(string[] args, int expectedExitCode,
        string expectedErrorCode)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.ExitCode.Should().Be(expectedExitCode, result.StandardOutput + result.StandardError);
        result.ErrorCode().Should().Be(expectedErrorCode);
        result.StandardError.Should().BeEmpty();
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-1")]
    public async Task FeatureCommands_OptionsAndValues_ReachServices()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, DoneFeatureId, phase: "done",
            createdAt: "2026-11-29T15:00:00+01:00");

        // Act
        var created = await ShadeKitProcess.RunAsync(repository.Root, "feature", "new", "--source",
            "Add a CSV export", "--title", "Export as CSV", "--slug", "csv-export", "--profile", "bugfix", JsonOption);
        var donePhase = await ShadeKitProcess.RunAsync(repository.Root, "feature", "list", "--phase", "done",
            JsonOption);
        var active = await ShadeKitProcess.RunAsync(repository.Root, "feature", "list", "--active", JsonOption);
        var shown = await ShadeKitProcess.RunAsync(repository.Root, "feature", "show", DoneFeatureId, JsonOption);
        var set = await ShadeKitProcess.RunAsync(repository.Root, "feature", "set", DoneFeatureId, JsonOption);

        // Assert
        using (var document = JsonDocument.Parse(created.StandardOutput))
        {
            var data = document.RootElement.GetProperty("data");
            data.GetProperty("id").GetString().Should().EndWith("-csv-export");
            data.GetProperty("title").GetString().Should().Be("Export as CSV");
            data.GetProperty("profile").GetString().Should().Be("bugfix");
        }

        ListedIds(donePhase).Should().Equal(DoneFeatureId);
        ListedIds(active).Should().NotContain(DoneFeatureId).And.Contain(ExistingFeatureId);
        using (var document = JsonDocument.Parse(shown.StandardOutput))
        {
            document.RootElement.GetProperty("data").GetProperty("feature").GetProperty("id").GetString()
                .Should().Be(DoneFeatureId);
        }

        using (var document = JsonDocument.Parse(set.StandardOutput))
        {
            document.RootElement.GetProperty("data").GetProperty("id").GetString().Should().Be(DoneFeatureId);
        }
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:FR-3")]
    public async Task FeatureCommands_TextDomainOrUsageError_PrintErrorWithoutEnvelope()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync();

        // Act
        var domainError = await ShadeKitProcess.RunAsync(repository.Root, "feature", "show", "unknown-id");
        var usageError = await ShadeKitProcess.RunAsync(repository.Root, "feature", "set");

        // Assert
        domainError.ExitCode.Should().Be(ShadeKitExitCodes.Failure, domainError.StandardOutput);
        domainError.StandardOutput.Should().StartWith($"Error {ShadeKitCodes.FeatureNotFound}: ")
            .And.EndWith(Environment.NewLine).And.NotContain("{");
        domainError.StandardOutput.TrimEnd('\n').Should().NotContain("\n");
        domainError.StandardError.Should().BeEmpty();
        usageError.ExitCode.Should().Be(ShadeKitExitCodes.Usage, usageError.StandardOutput);
        usageError.StandardOutput.Should().BeEmpty();
        usageError.StandardError.Should().Be($"Usage error: Required argument missing: Id{Environment.NewLine}");
    }

    [Theory]
    [MemberData(nameof(UnknownArguments))]
    [Trait("Requirement", "cli-feature-commands:FR-4")]
    public async Task FeatureCommands_UnknownOption_ExitWithUsageErrorEnvelope(string[] args)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync();
        var gitStatusBefore = await repository.RunGitAsync("status", "--porcelain", "--untracked-files=all");

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Usage, result.StandardOutput + result.StandardError);
        using (var document = JsonDocument.Parse(result.StandardOutput))
        {
            var envelope = document.RootElement;
            envelope.GetProperty("ok").GetBoolean().Should().BeFalse();
            envelope.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
            envelope.GetProperty("error").GetProperty("code").GetString().Should().Be(ShadeKitCodes.UsageError);
        }

        result.StandardError.Should().BeEmpty();
        (await repository.RunGitAsync("status", "--porcelain", "--untracked-files=all"))
            .Should().Be(gitStatusBefore);
    }

    [Theory]
    [MemberData(nameof(JsonCommands))]
    [Trait("Requirement", "cli-feature-commands:AC-14")]
    public async Task FeatureCommands_NotInitialized_FailWithNotInitialized(string[] args)
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Failure, result.StandardOutput + result.StandardError);
        result.ErrorCode().Should().Be(ShadeKitCodes.NotInitialized);
        Directory.Exists(repository.PathOf(".shadekit")).Should().BeFalse();
    }

    [Theory]
    [MemberData(nameof(EnvelopeCases))]
    [Trait("Requirement", "cli-feature-commands:AC-23")]
    public async Task FeatureCommands_Json_WriteExactlyOneEnvelope(string[] args)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.StandardError.Should().BeEmpty();
        result.StandardOutput.Should().StartWith("{").And.EndWith("}\n");
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.EnumerateObject().Select(property => property.Name).Should().Equal(EnvelopeProperties);
        var expectedExitCode = envelope.GetProperty("error").ValueKind == JsonValueKind.Null
            ? ShadeKitExitCodes.Success
            : ShadeKitExitCodes.For(new ShadeKitError(result.ErrorCode(), string.Empty));
        result.ExitCode.Should().Be(expectedExitCode, result.StandardOutput);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:AC-24")]
    public async Task FeatureNewAndList_WithoutJson_PrintIdBranchAndTable()
    {
        // Arrange
        using var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        // Act
        var created = await ShadeKitProcess.RunAsync(repository.Root, "feature", "new", "--source",
            "Add a CSV export");
        var listed = await ShadeKitProcess.RunAsync(repository.Root, "feature", "list");

        // Assert
        created.ExitCode.Should().Be(ShadeKitExitCodes.Success, created.StandardOutput);
        created.StandardError.Should().BeEmpty();
        var id = Path.GetFileName(Directory.GetDirectories(repository.PathOf(".shadekit/features")).Single());
        var createdLines = created.StandardOutput.Split('\n').Select(line => line.TrimEnd()).ToList();
        createdLines.Should().Contain($"ID: {id}").And.Contain($"Suggested branch: feature/{id}");
        createdLines.Should().NotContain(line => line.StartsWith('{'));

        listed.ExitCode.Should().Be(ShadeKitExitCodes.Success, listed.StandardOutput);
        listed.StandardError.Should().BeEmpty();
        var listedLines = listed.StandardOutput.Split('\n');
        listedLines.Should().ContainSingle(line => Regex.IsMatch(line, @"\WID\W+Title\W+Profile\W+Phase\W+Created\W"));
        listedLines.Should().ContainSingle(line =>
            Regex.IsMatch(line, $@"\W\*\W+{Regex.Escape(id)}\W+Add a CSV export\W+feature\W+new\W"));
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-1")]
    public async Task FeatureShow_JsonBeforeId_ShowsThatFeatureAsJson()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, DoneFeatureId, phase: "done");

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "feature", "show", JsonOption, DoneFeatureId);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        using var document = JsonDocument.Parse(result.StandardOutput);
        document.RootElement.GetProperty("ok").GetBoolean().Should().BeTrue();
        document.RootElement.GetProperty("data").GetProperty("feature").GetProperty("id").GetString()
            .Should().Be(DoneFeatureId);
    }

    [Fact]
    [Trait("Requirement", "cli-feature-commands:IF-1")]
    public async Task FeatureSet_JsonBeforeId_SetsThatFeatureAsJson()
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, DoneFeatureId, phase: "done");

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "feature", "set", JsonOption, DoneFeatureId);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        using var document = JsonDocument.Parse(result.StandardOutput);
        document.RootElement.GetProperty("ok").GetBoolean().Should().BeTrue();
        document.RootElement.GetProperty("data").GetProperty("id").GetString().Should().Be(DoneFeatureId);
    }

    [Theory]
    [InlineData("current", "extra")]
    [InlineData("show", "true")]
    [Trait("Requirement", "cli-feature-commands:FR-4")]
    public async Task FeatureCommands_JsonBeforeStrayArgument_ExitWithUsageErrorEnvelope(string command,
        string strayArgument)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync();
        string[] args = command == "show"
            ? ["feature", command, JsonOption, strayArgument, ExistingFeatureId]
            : ["feature", command, JsonOption, strayArgument];

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, args);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Usage, result.StandardOutput + result.StandardError);
        result.ErrorCode().Should().Be(ShadeKitCodes.UsageError);
        result.StandardError.Should().BeEmpty();
    }

    [Theory]
    [InlineData("--active", JsonOption)]
    [InlineData(JsonOption, "--active")]
    [Trait("Requirement", "cli-feature-commands:IF-1")]
    public async Task FeatureList_ActiveAndJsonInEitherOrder_ListsOnlyActiveFeaturesAsJson(string firstFlag,
        string secondFlag)
    {
        // Arrange
        using var repository = await CreateRepositoryWithCurrentFeatureAsync();
        await FeatureFixtures.WriteFeatureAsync(repository, DoneFeatureId, phase: "done");

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "feature", "list", firstFlag, secondFlag);

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        result.StandardError.Should().BeEmpty();
        ListedIds(result).Should().Equal(ExistingFeatureId);
    }

    private static List<string?> ListedIds(ProcessResult result)
    {
        using var document = JsonDocument.Parse(result.StandardOutput);

        return document.RootElement.GetProperty("data").GetProperty("features").EnumerateArray()
            .Select(feature => feature.GetProperty("id").GetString())
            .ToList();
    }

    // An initialised repository with the valid feature a-1, which the pointer names as the current feature.
    private static async Task<TempGitRepository> CreateRepositoryWithCurrentFeatureAsync()
    {
        var repository = await FeatureFixtures.CreateInitializedRepositoryAsync();

        try
        {
            await FeatureFixtures.WriteFeatureAsync(repository, ExistingFeatureId);
            await FeatureFixtures.WritePointerAsync(repository, PointerToExistingFeature);

            return repository;
        }
        catch
        {
            repository.Dispose();
            throw;
        }
    }
}
