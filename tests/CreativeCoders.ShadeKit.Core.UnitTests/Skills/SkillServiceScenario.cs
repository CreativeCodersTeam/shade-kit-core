using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Text;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;
using CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

/// <summary>
/// Builds a user folder with installed skills and a manifest file, and runs the skill services on it.
/// </summary>
internal sealed class SkillServiceScenario
{
    /// <summary>
    /// A skill that sorts before <see cref="Skill" />.
    /// </summary>
    public const string FirstSkill = "shade-kit-checklist";

    public const string Skill = PlanScenario.Skill;

    public const string CliVersion = PlanScenario.CliVersion;

    public static readonly string ClaudeFolder = PlanScenario.ClaudeFolder;

    public static readonly string AgentsFolder = PlanScenario.AgentsFolder;

    public static readonly string GeminiFolder = Path.Combine(PlanScenario.UserFolder, ".gemini", "config", "skills");

    public static readonly string LegacyFolder = PlanScenario.LegacyFolder;

    public static readonly string ManifestPath =
        Path.Combine(PlanScenario.UserFolder, ".shade-kit", "skills-manifest.json");

    private readonly List<ShippedSkill> _skills = [];

    /// <summary>
    /// The installed skills; <see cref="SaveManifest" /> writes what is recorded there to the manifest file.
    /// </summary>
    public PlanScenario Disk { get; } = new PlanScenario();

    public MockFileSystem FileSystem => Disk.FileSystem;

    /// <summary>
    /// The user folder the services see, or <see langword="null" /> if it cannot be determined.
    /// </summary>
    public string? UserFolder { get; set; } = PlanScenario.UserFolder;

    /// <summary>
    /// Adds a skill with one file to those the running CLI ships with.
    /// </summary>
    public SkillServiceScenario Ship(string skill = Skill, string content = "new")
    {
        return Ship(skill, ("SKILL.md", content));
    }

    /// <summary>
    /// Adds a skill with several files to those the running CLI ships with.
    /// </summary>
    public SkillServiceScenario Ship(string skill, params (string Path, string Content)[] files)
    {
        _skills.Add(new ShippedSkill(skill,
            files.Select(file => new SkillFile(file.Path, Encoding.UTF8.GetBytes(file.Content))).ToList()));

        return this;
    }

    public SkillServiceScenario SaveManifest()
    {
        new SkillManifestStore(FileSystem, PlanScenario.UserFolder).Save(Disk.CreateManifest());

        return this;
    }

    public SkillServiceScenario BreakManifest()
    {
        FileSystem.AddFile(ManifestPath, new MockFileData("{ \"schemaVersion\": 1 }"));

        return this;
    }

    public SkillManifest LoadManifest()
    {
        return new SkillManifestStore(FileSystem, PlanScenario.UserFolder).Load().Manifest!;
    }

    public Envelope<SkillInstallationData> Install(string? agents, bool force = false, IFileSystem? fileSystem = null)
    {
        return new SkillInstallService(CreateUserFolder(), fileSystem ?? FileSystem, CreateSkillSource())
            .Install(new SkillInstallRequest(agents, force, CliVersion));
    }

    public Envelope<SkillInstallationData> Update(bool force = false, IFileSystem? fileSystem = null)
    {
        return new SkillUpdateService(CreateUserFolder(), fileSystem ?? FileSystem, CreateSkillSource())
            .Update(new SkillUpdateRequest(force, CliVersion));
    }

    public Envelope<SkillInstallationData> Uninstall(string? agents, bool force = false,
        IFileSystem? fileSystem = null)
    {
        return new SkillUninstallService(CreateUserFolder(), fileSystem ?? FileSystem, CreateSkillSource())
            .Uninstall(new SkillUninstallRequest(agents, force, CliVersion));
    }

    /// <summary>
    /// Runs a command that must fail and checks that it leaves the file system as it is.
    /// </summary>
    public Envelope<SkillInstallationData> RunWithoutChange(Func<Envelope<SkillInstallationData>> run)
    {
        var before = FileSystemSnapshot.Capture(FileSystem);

        var envelope = run();

        FileSystemSnapshot.Capture(FileSystem).Should().BeEquivalentTo(before);

        return envelope;
    }

    /// <summary>
    /// Gets all files below a folder.
    /// </summary>
    public IEnumerable<string> FilesBelow(string folder)
    {
        return FileSystem.AllFiles.Where(file =>
            file.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal));
    }

    public static SkillDirectoryReport Report(string skillsFolder, string[] agents,
        params (string Name, SkillResult Result)[] skills)
    {
        return new SkillDirectoryReport(skillsFolder, agents,
            skills.Select(skill => new SkillReport(skill.Name, skill.Result)).ToList());
    }

    private IUserFolder CreateUserFolder()
    {
        var userFolder = A.Fake<IUserFolder>();
        A.CallTo(() => userFolder.GetPath()).Returns(UserFolder);

        return userFolder;
    }

    private ISkillSource CreateSkillSource()
    {
        var skillSource = A.Fake<ISkillSource>();
        A.CallTo(() => skillSource.GetSkills()).Returns(_skills);

        return skillSource;
    }
}

/// <summary>
/// Provides checks of the envelope of a skill service.
/// </summary>
internal static class SkillEnvelopeAssertions
{
    /// <summary>
    /// Checks that the envelope is a success with exactly the specified folders in their order.
    /// </summary>
    public static void ShouldReport(this Envelope<SkillInstallationData> envelope,
        params SkillDirectoryReport[] directories)
    {
        envelope.Error.Should().BeNull();
        envelope.Ok.Should().BeTrue();
        envelope.Data!.Version.Should().Be(SkillServiceScenario.CliVersion);
        envelope.Data.Directories.Should().BeEquivalentTo(directories, options => options.WithStrictOrdering());
    }

    /// <summary>
    /// Checks that the envelope is a failure with the specified code and without data and warnings.
    /// </summary>
    public static void ShouldFailWith(this Envelope<SkillInstallationData> envelope, string code,
        params string[] messageParts)
    {
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Warnings.Should().BeEmpty();
        envelope.Error!.Code.Should().Be(code);
        envelope.Error.Message.Should().ContainAll(messageParts);
    }

    /// <summary>
    /// Checks that the envelope is a <c>skill-conflict</c> failure with exactly the specified conflicts in their order.
    /// </summary>
    public static void ShouldHaveConflicts(this Envelope<SkillInstallationData> envelope,
        params (string Code, string SkillFolder)[] conflicts)
    {
        envelope.Ok.Should().BeFalse();
        envelope.Data.Should().BeNull();
        envelope.Error!.Code.Should().Be(ShadeKitCodes.SkillConflict);
        envelope.Error.Message.Should().Contain($"{conflicts.Length} skill folder").And.Contain("--force");
        envelope.Warnings.Select(warning => warning.Code).Should().Equal(conflicts.Select(conflict => conflict.Code));
        envelope.Warnings.Zip(conflicts).Should()
            .OnlyContain(pair => pair.First.Message.Contains($"'{pair.Second.SkillFolder}'"));
    }
}
