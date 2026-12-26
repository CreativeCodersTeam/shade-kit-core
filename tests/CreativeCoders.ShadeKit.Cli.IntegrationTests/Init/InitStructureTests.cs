using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;
using CreativeCoders.ShadeKit.Core.Init;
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
            File.Exists(repository.PathOf(path)).Should().BeTrue(path);
        }

        foreach (var template in new EmbeddedTemplateSource().GetTemplates())
        {
            var path = TemplatesDirectory + template.RelativePath;
            (await repository.ReadBytesAsync(path)).Should().Equal(template.Content.ToArray(), path);
        }

        (await repository.ReadTextAsync(ConfigPath)).Should().Be(ExpectedConfigJson());
        (await repository.ReadTextAsync(".shadekit/.gitignore")).Should().Be("features/current-feature.json\n");
        (await repository.ReadBytesAsync(".shadekit/features/.gitkeep")).Should().BeEmpty();
        (await repository.ReadBytesAsync(".shadekit/discussions/.gitkeep")).Should().BeEmpty();

        foreach (var path in StructurePaths)
        {
            var bytes = await repository.ReadBytesAsync(path);
            bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble).Should().BeFalse(path);
            bytes.Should().NotContain((byte)'\r', path);
        }

        result.Entries().Should().Contain(StructurePaths.Select(path => KeyValuePair.Create(path, Created)));
    }

    [Fact]
    [Trait("Requirement", "AC-7")]
    public async Task Init_ChangedConfigAndDeletedPlan_SkipsChangedAndRecreatesDeleted()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        (await InProcessInit.RunAsync(repository.Root)).Ok.Should().BeTrue();

        var changedConfig = "{\n  \"schemaVersion\": 1,\n  \"defaultProfile\": \"bugfix\"\n}\n"u8.ToArray();
        var changedSpec = "# Team spec template\r\n\r\nOur own wording.\r\n"u8.ToArray();
        await repository.WriteAsync(ConfigPath, changedConfig);
        await repository.WriteAsync(SpecTemplatePath, changedSpec);
        File.Delete(repository.PathOf(PlanTemplatePath));

        // Act
        var envelope = await InProcessInit.RunAsync(repository.Root);

        // Assert
        envelope.Ok.Should().BeTrue();
        (await repository.ReadBytesAsync(ConfigPath)).Should().Equal(changedConfig);
        (await repository.ReadBytesAsync(SpecTemplatePath)).Should().Equal(changedSpec);
        var shippedPlan = new EmbeddedTemplateSource().GetTemplates()
            .Single(template => template.RelativePath == "plan.md");
        (await repository.ReadBytesAsync(PlanTemplatePath)).Should().Equal(shippedPlan.Content.ToArray());

        var entries = envelope.Data!.Entries;
        entries.Should().Contain(new InitEntry(ConfigPath, EntryResult.Skipped));
        entries.Should().Contain(new InitEntry(SpecTemplatePath, EntryResult.Skipped));
        entries.Should().Contain(new InitEntry(PlanTemplatePath, EntryResult.Created));
        entries.Should().Contain(StructurePaths
            .Where(path => path != PlanTemplatePath)
            .Select(path => new InitEntry(path, EntryResult.Skipped)));
    }

    [Fact]
    [Trait("Requirement", "AC-8")]
    public async Task Init_InvalidConfigJson_LeavesFileUnchangedWithoutDiagnostics()
    {
        // Arrange
        using var repository = await TempGitRepository.CreateAsync();
        var invalidConfig = "{ \"schemaVersion\": 1, this is not json\n"u8.ToArray();
        Directory.CreateDirectory(Path.Combine(repository.Root, ".shadekit"));
        await repository.WriteAsync(ConfigPath, invalidConfig);

        // Act
        var result = await ShadeKitProcess.RunAsync(repository.Root, "init", "--json");

        // Assert
        result.ExitCode.Should().Be(ShadeKitExitCodes.Success, result.StandardOutput + result.StandardError);
        (await repository.ReadBytesAsync(ConfigPath)).Should().Equal(invalidConfig);
        result.StandardError.Should().BeEmpty();
        using var document = JsonDocument.Parse(result.StandardOutput);
        var envelope = document.RootElement;
        envelope.GetProperty("ok").GetBoolean().Should().BeTrue();
        envelope.GetProperty("warnings").GetArrayLength().Should().Be(0);
        envelope.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
        result.Entries().Should().Contain(KeyValuePair.Create(ConfigPath, Skipped));
    }

    private static string ExpectedConfigJson()
    {
        var version = ShadeKitApp.CliVersion;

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
                   "initializedWith": "{{version}}",
                   "reviewSkill": null,
                   "simplifySkill": null
                 }

                 """;
    }
}
