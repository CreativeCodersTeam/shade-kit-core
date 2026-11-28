using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Templates;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Init;

public class InitStructureTests
{
    private const string ConfigPath = ".shadekit/config.json";

    private const string SpecTemplatePath = ".shadekit/templates/spec.md";

    private const string PlanTemplatePath = ".shadekit/templates/plan.md";

    private const string TemplatesDirectory = ".shadekit/templates/";

    private const string Created = "created";

    private const string Skipped = "skipped";

    // FR-7: every path below the repository root that init creates in .shadekit/.
    private static readonly string[] StructurePaths =
    [
        ".shadekit/config.json",
        ".shadekit/.gitignore",
        ".shadekit/templates/spec.md",
        ".shadekit/templates/research.md",
        ".shadekit/templates/diagnosis.md",
        ".shadekit/templates/plan.md",
        ".shadekit/templates/review.md",
        ".shadekit/templates/verification.md",
        ".shadekit/templates/report.md",
        ".shadekit/templates/discussion.md",
        ".shadekit/templates/checks/definition-of-ready.md",
        ".shadekit/templates/checks/definition-of-done.md",
        ".shadekit/features/.gitkeep",
        ".shadekit/discussions/.gitkeep"
    ];

    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    [Fact]
    [Trait("Requirement", "AC-1")]
    public async Task Init_FreshRepository_CreatesCompleteStructure()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        foreach (var path in StructurePaths)
        {
            File.Exists(FullPath(repository, path)).Should().BeTrue(path);
        }

        foreach (var template in new EmbeddedTemplateSource().GetTemplates())
        {
            var path = TemplatesDirectory + template.RelativePath;
            (await ReadBytesAsync(repository, path)).Should().Equal(template.Content.ToArray(), path);
        }

        (await ReadTextAsync(repository, ConfigPath)).Should().Be(ExpectedConfigJson());
        (await ReadTextAsync(repository, ".shadekit/.gitignore")).Should().Be("features/current-feature.json\n");
        (await ReadBytesAsync(repository, ".shadekit/features/.gitkeep")).Should().BeEmpty();
        (await ReadBytesAsync(repository, ".shadekit/discussions/.gitkeep")).Should().BeEmpty();

        foreach (var path in StructurePaths)
        {
            var bytes = await ReadBytesAsync(repository, path);
            bytes.Take(Utf8Bom.Length).Should().NotEqual(Utf8Bom, path);
            bytes.Should().NotContain((byte)'\r', path);
        }

        ReadEntryResults(result).Should().Contain(StructurePaths.Select(path => KeyValuePair.Create(path, Created)));
    }

    [Fact]
    [Trait("Requirement", "AC-7")]
    public async Task Init_ChangedConfigAndDeletedPlan_SkipsChangedAndRecreatesDeleted()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var firstRun = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");
        firstRun.ExitCode.Should().Be(ShadeKitExitCodes.Success, firstRun.StandardOutput + firstRun.StandardError);

        var changedConfig = "{\n  \"schemaVersion\": 1,\n  \"defaultProfile\": \"bugfix\"\n}\n"u8.ToArray();
        var changedSpec = "# Team spec template\r\n\r\nOur own wording.\r\n"u8.ToArray();
        await File.WriteAllBytesAsync(FullPath(repository, ConfigPath), changedConfig,
            TestContext.Current.CancellationToken);
        await File.WriteAllBytesAsync(FullPath(repository, SpecTemplatePath), changedSpec,
            TestContext.Current.CancellationToken);
        File.Delete(FullPath(repository, PlanTemplatePath));

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        (await ReadBytesAsync(repository, ConfigPath)).Should().Equal(changedConfig);
        (await ReadBytesAsync(repository, SpecTemplatePath)).Should().Equal(changedSpec);
        var shippedPlan = new EmbeddedTemplateSource().GetTemplates()
            .Single(template => template.RelativePath == "plan.md");
        (await ReadBytesAsync(repository, PlanTemplatePath)).Should().Equal(shippedPlan.Content.ToArray());

        var entryResults = ReadEntryResults(result);
        entryResults.Should().Contain(ConfigPath, Skipped);
        entryResults.Should().Contain(SpecTemplatePath, Skipped);
        entryResults.Should().Contain(PlanTemplatePath, Created);
        entryResults.Should().Contain(StructurePaths
            .Where(path => path != PlanTemplatePath)
            .Select(path => KeyValuePair.Create(path, Skipped)));
    }

    [Fact]
    [Trait("Requirement", "AC-8")]
    public async Task Init_InvalidConfigJson_LeavesFileUnchangedWithoutDiagnostics()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var invalidConfig = "{ \"schemaVersion\": 1, this is not json\n"u8.ToArray();
        Directory.CreateDirectory(Path.Combine(repository.Root, ".shadekit"));
        await File.WriteAllBytesAsync(FullPath(repository, ConfigPath), invalidConfig,
            TestContext.Current.CancellationToken);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        (await ReadBytesAsync(repository, ConfigPath)).Should().Equal(invalidConfig);
        result.StandardError.Should().BeEmpty();
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.GetProperty("ok").GetBoolean().Should().BeTrue();
        envelope.GetProperty("warnings").GetArrayLength().Should().Be(0);
        envelope.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
        ReadEntryResults(result).Should().Contain(ConfigPath, Skipped);
    }

    private static string ExpectedConfigJson()
    {
        var version = ShadeKitApp.CliInformationalVersion.Split('+')[0];

        // Spec §6.3 in the System.Text.Json standard form of two-space indentation (run decision D-3).
        return $$"""
                 {
                   "schemaVersion": 1,
                   "defaultProfile": "feature",
                   "trackers": {
                     "github.com": "gh"
                   },
                   "report": "ask",
                   "coverageThreshold": null,
                   "initializedWith": "{{version}}"
                 }

                 """;
    }

    private static Dictionary<string, string> ReadEntryResults(ProcessResult result)
    {
        using var document = JsonDocument.Parse(result.StandardOutput);

        return document.RootElement.GetProperty("data").GetProperty("entries").EnumerateArray()
            .ToDictionary(
                entry => entry.GetProperty("path").GetString() ?? string.Empty,
                entry => entry.GetProperty("result").GetString() ?? string.Empty,
                StringComparer.Ordinal);
    }

    private static string FullPath(TempGitRepository repository, string relativePath)
    {
        return Path.Combine(repository.Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    private static Task<byte[]> ReadBytesAsync(TempGitRepository repository, string relativePath)
    {
        return File.ReadAllBytesAsync(FullPath(repository, relativePath), TestContext.Current.CancellationToken);
    }

    private static Task<string> ReadTextAsync(TempGitRepository repository, string relativePath)
    {
        return File.ReadAllTextAsync(FullPath(repository, relativePath), TestContext.Current.CancellationToken);
    }
}
