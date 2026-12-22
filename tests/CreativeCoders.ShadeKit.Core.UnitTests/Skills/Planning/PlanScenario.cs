using System.IO.Abstractions.TestingHelpers;
using System.Text;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.Skills.Planning;
using CreativeCoders.ShadeKit.Core.Skills.Transformation;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;

/// <summary>
/// Builds a user folder with installed skills, plans a run for it, and can carry the plan out.
/// </summary>
/// <remarks>
/// The facts are read from a <see cref="MockFileSystem" /> by the real reader. The mock does not follow a linked
/// folder, so a test names the links of skills folders in <see cref="ResolvedFolders" />.
/// </remarks>
internal sealed class PlanScenario
{
    public const string Skill = "shade-kit-new";

    public const string InstalledVersion = "1.0.0";

    public const string CliVersion = "1.1.0";

    public static readonly string UserFolder = MockUnixSupport.Path(@"C:\Users\me");

    public static readonly string ClaudeFolder = MockUnixSupport.Path(@"C:\Users\me\.claude\skills");

    public static readonly string AgentsFolder = MockUnixSupport.Path(@"C:\Users\me\.agents\skills");

    /// <summary>
    /// A skills folder that no row of the shipped target table names.
    /// </summary>
    public static readonly string LegacyFolder = MockUnixSupport.Path(@"C:\Users\me\.legacy\skills");

    public static readonly string OutsideFolder = MockUnixSupport.Path(@"C:\outside");

    private readonly List<ShippedSkill> _skills = [];

    private readonly Dictionary<string, List<SkillManifestEntry>> _entries = [];

    public MockFileSystem FileSystem { get; } = new MockFileSystem();

    public Dictionary<string, string> ResolvedFolders { get; } = [];

    public SkillPipeline Pipeline { get; set; } = SkillPipeline.Shipped;

    /// <summary>
    /// The manifests in the order in which <see cref="Apply" /> saved them.
    /// </summary>
    public List<SkillManifest> SavedManifests { get; } = [];

    public PlanScenario()
    {
        FileSystem.AddFile(Path.Combine(OutsideFolder, "SKILL.md"), new MockFileData("outside"));
    }

    public static string FolderOf(string skillsFolder, string skill = Skill)
    {
        return Path.Combine(skillsFolder, skill);
    }

    /// <summary>
    /// Adds a skill to those the running CLI ships with.
    /// </summary>
    public PlanScenario Ship(string skill, params (string Path, string Content)[] files)
    {
        _skills.Add(new ShippedSkill(skill, ToFiles(files)));

        return this;
    }

    /// <summary>
    /// Ships <see cref="Skill" /> with one file.
    /// </summary>
    public PlanScenario Ship(string content = "new")
    {
        return Ship(Skill, ("SKILL.md", content));
    }

    /// <summary>
    /// Records an entry without writing files.
    /// </summary>
    public PlanScenario Record(string skillsFolder, string[] agents, string skill,
        params (string Path, string Content)[] files)
    {
        if (!_entries.TryGetValue(skill, out var entries))
        {
            _entries[skill] = entries = [];
        }

        entries.Add(new SkillManifestEntry(FolderOf(skillsFolder, skill), agents, InstalledVersion,
            SkillHash.Compute(ToFiles(files)), files.Select(file => file.Path).ToList()));

        return this;
    }

    /// <summary>
    /// Records an entry and writes its files.
    /// </summary>
    public PlanScenario Install(string skillsFolder, string[] agents, string skill,
        params (string Path, string Content)[] files)
    {
        return Record(skillsFolder, agents, skill, files).Write(skillsFolder, skill, files);
    }

    /// <summary>
    /// Installs <see cref="Skill" /> with one file.
    /// </summary>
    public PlanScenario Install(string skillsFolder, string[] agents, string content = "old")
    {
        return Install(skillsFolder, agents, Skill, ("SKILL.md", content));
    }

    /// <summary>
    /// Writes files to a skill folder without recording them.
    /// </summary>
    public PlanScenario Write(string skillsFolder, string skill, params (string Path, string Content)[] files)
    {
        foreach (var (path, content) in files)
        {
            FileSystem.AddFile(PathOf(skillsFolder, path, skill), new MockFileData(Encoding.UTF8.GetBytes(content)));
        }

        return this;
    }

    /// <summary>
    /// Changes the only file of <see cref="Skill" /> as a human would.
    /// </summary>
    public PlanScenario ChangeByHand(string skillsFolder)
    {
        return Write(skillsFolder, Skill, ("SKILL.md", "changed by hand"));
    }

    /// <summary>
    /// Puts a link to <see cref="OutsideFolder" /> at a path, in place of what stands there.
    /// </summary>
    public PlanScenario Link(string path)
    {
        if (FileSystem.Directory.Exists(path))
        {
            FileSystem.Directory.Delete(path, recursive: true);
        }

        FileSystem.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        FileSystem.Directory.CreateSymbolicLink(path, OutsideFolder);

        return this;
    }

    public SkillManifest CreateManifest()
    {
        return new SkillManifest(
            _entries.Values.SelectMany(entries => entries).SelectMany(entry => entry.Agents).Distinct()
                .Order(StringComparer.Ordinal).ToList(),
            _entries.ToDictionary(entry => entry.Key, IReadOnlyList<SkillManifestEntry> (entry) => entry.Value));
    }

    public SkillLayout CreateLayout(SkillOperation operation, bool force, string[] agents,
        SkillTargets? targets = null, SkillManifest? manifest = null)
    {
        var request = new SkillPlanRequest
        {
            Operation = operation,
            Agents = agents,
            Force = force,
            CliVersion = CliVersion,
            UserFolder = UserFolder,
            Manifest = manifest ?? CreateManifest(),
            Skills = _skills,
            Targets = targets ?? SkillTargets.Shipped,
            Pipeline = Pipeline
        };

        return SkillLayout.Create(request, request.GetSkillsFolders()
            .ToDictionary(folder => folder, folder => ResolvedFolders.GetValueOrDefault(folder, folder)));
    }

    public SkillPlan Plan(SkillOperation operation, bool force, string[] agents, SkillTargets? targets = null,
        SkillManifest? manifest = null)
    {
        var layout = CreateLayout(operation, force, agents, targets, manifest);

        return SkillPlanner.Plan(layout, new SkillFolderFactsReader(FileSystem).Read(layout.Folders));
    }

    public SkillPlan PlanInstall(string[] agents, bool force = false, SkillTargets? targets = null)
    {
        return Plan(SkillOperation.Install, force, agents, targets);
    }

    public SkillPlan PlanUninstall(string[] agents, bool force = false)
    {
        return Plan(SkillOperation.Uninstall, force, agents);
    }

    /// <summary>
    /// Carries out a plan with the real executor and keeps the manifests it saves.
    /// </summary>
    public PlanScenario Apply(SkillPlan plan)
    {
        new SkillPlanExecutor(FileSystem, SavedManifests.Add).Execute(plan);

        return this;
    }

    /// <summary>
    /// Reads a file of a skill, or returns <see langword="null" /> if it does not exist.
    /// </summary>
    public string? Read(string skillsFolder, string path = "SKILL.md", string skill = Skill)
    {
        var fullPath = PathOf(skillsFolder, path, skill);

        return FileSystem.File.Exists(fullPath) ? FileSystem.File.ReadAllText(fullPath) : null;
    }

    public static string PathOf(string skillsFolder, string path, string skill = Skill)
    {
        return Path.Combine(skillsFolder, skill, path.Replace('/', Path.DirectorySeparatorChar));
    }

    public static SkillManifestEntry EntryOf(SkillManifest manifest, string skillsFolder, string skill = Skill)
    {
        return manifest.Skills[skill].Single(entry => entry.Directory == FolderOf(skillsFolder, skill));
    }

    public static SkillDirectoryReport Report(string skillsFolder, string[] agents, SkillResult result,
        string skill = Skill)
    {
        return new SkillDirectoryReport(skillsFolder, agents, [new SkillReport(skill, result)]);
    }

    /// <summary>
    /// Creates the shipped target table with other skills folders for single agents.
    /// </summary>
    public static SkillTargets TargetsWith(params (string Agent, string RelativeFolder)[] moved)
    {
        return new SkillTargets(SkillAgents.Known
            .Select(agent => (Row: SkillTargets.Shipped.ForAgent(agent), Agent: agent))
            .Select(item => new SkillTargetRow(item.Row.Target,
                moved.Where(move => move.Agent == item.Agent).Select(move => move.RelativeFolder)
                    .FirstOrDefault(item.Row.RelativeFolder),
                [item.Agent]))
            .ToList());
    }

    private static List<SkillFile> ToFiles(IEnumerable<(string Path, string Content)> files)
    {
        return files.Select(file => new SkillFile(file.Path, Encoding.UTF8.GetBytes(file.Content))).ToList();
    }
}
