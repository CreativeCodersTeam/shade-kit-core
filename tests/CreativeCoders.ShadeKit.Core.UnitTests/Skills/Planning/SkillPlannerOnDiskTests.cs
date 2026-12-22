using System.IO.Abstractions;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.Skills.Planning;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;

/// <summary>
/// Tests a plan for skills folders that are linked on the real file system, in a temporary directory.
/// </summary>
public sealed class SkillPlannerOnDiskTests : IDisposable
{
    private const string Skill = "shade-kit-new";

    private readonly string _userFolder = Directory.CreateTempSubdirectory("shade-kit-skill-planner-").FullName;

    private readonly FileSystem _fileSystem = new FileSystem();

    public void Dispose()
    {
        Directory.Delete(_userFolder, recursive: true);
    }

    [Fact]
    [Trait("Requirement", "cli-skill-install:FR-29")]
    public void PlanUninstall_LinkedSkillsFolder_KeepsFilesOfOtherAgent()
    {
        // Arrange — both agents were recorded in their own folder, and ~/.claude is now a link to ~/.agents
        var agentsFolder = Path.Combine(_userFolder, ".agents", "skills");
        var claudeFolder = Path.Combine(_userFolder, ".claude", "skills");
        Directory.CreateDirectory(Path.Combine(agentsFolder, Skill));
        File.WriteAllText(Path.Combine(agentsFolder, Skill, "SKILL.md"), "old");
        Directory.CreateSymbolicLink(Path.Combine(_userFolder, ".claude"), Path.Combine(_userFolder, ".agents"));
        var request = new SkillPlanRequest
        {
            Operation = SkillOperation.Uninstall,
            Agents = ["claude"],
            Force = false,
            CliVersion = "1.1.0",
            UserFolder = _userFolder,
            Manifest = new SkillManifest(["claude", "codex"], new Dictionary<string, IReadOnlyList<SkillManifestEntry>>
            {
                [Skill] = [CreateEntry(agentsFolder, "codex"), CreateEntry(claudeFolder, "claude")]
            }),
            Skills = []
        };
        var resolver = new SkillFolderResolver(_fileSystem);

        // Act
        var layout = SkillLayout.Create(request, resolver.ResolveAll(request.GetSkillsFolders()));
        var plan = SkillPlanner.Plan(layout, new SkillFolderFactsReader(_fileSystem).Read(layout.Folders));

        // Assert
        plan.Conflicts.Should().BeEmpty();
        plan.Actions.Should().BeEmpty();
        plan.Directories.Should().BeEquivalentTo(
        [
            new SkillDirectoryReport(resolver.Resolve(agentsFolder), ["codex"],
                [new SkillReport(Skill, SkillResult.Unchanged)])
        ]);
    }

    private static SkillManifestEntry CreateEntry(string skillsFolder, string agent)
    {
        return new SkillManifestEntry(Path.Combine(skillsFolder, Skill), [agent], "1.0.0",
            SkillHash.Compute([new SkillFile("SKILL.md", "old"u8.ToArray())]), ["SKILL.md"]);
    }
}
