using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using FakeItEasy;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Runs <c>install</c>, <c>update</c>, and <c>uninstall</c> in the test process against the real file system, with a
/// temporary directory as the user folder.
/// </summary>
/// <remarks>
/// It uses the same services as the CLI, so tests that check what the commands do to files run on every system, also on
/// Windows, where a <c>shade-kit</c> process always uses the real user folder. The user folder is a
/// <see cref="TempDirectory" /> and not a path, so no test can name the real one. Tests of the command-line contract
/// (exit codes, standard output, usage errors) start the process with <see cref="ShadeKitProcess" /> instead.
/// </remarks>
internal static class InProcessSkills
{
    /// <summary>
    /// Gets the skills that the CLI ships with.
    /// </summary>
    /// <value>The skills embedded in the Core assembly, in ordinal order of their names.</value>
    public static IReadOnlyList<ShippedSkill> Shipped { get; } = new EmbeddedSkillSource().GetSkills();

    /// <summary>
    /// Runs <c>install</c> for the specified agents.
    /// </summary>
    /// <param name="userFolder">The temporary directory that takes the place of the user folder.</param>
    /// <param name="agents">The value of <c>--agent</c>.</param>
    /// <param name="skills">
    /// The skills to install, or <see langword="null" /> to install the skills that the CLI ships with.
    /// </param>
    /// <returns>The envelope of <c>install</c>.</returns>
    public static Envelope<SkillInstallationData> Install(TempDirectory userFolder, string agents,
        IReadOnlyList<ShippedSkill>? skills = null)
    {
        return new SkillInstallService(UserFolderAt(userFolder), new FileSystem(), SourceOf(skills ?? Shipped))
            .Install(new SkillInstallRequest(agents, Force: false, ShadeKitApp.CliVersion));
    }

    /// <summary>
    /// Runs <c>update</c> with the skills that the CLI ships with.
    /// </summary>
    /// <param name="userFolder">The temporary directory that takes the place of the user folder.</param>
    /// <returns>The envelope of <c>update</c>.</returns>
    public static Envelope<SkillInstallationData> Update(TempDirectory userFolder)
    {
        return new SkillUpdateService(UserFolderAt(userFolder), new FileSystem(), new EmbeddedSkillSource())
            .Update(new SkillUpdateRequest(Force: false, ShadeKitApp.CliVersion));
    }

    /// <summary>
    /// Runs <c>uninstall</c> for the specified agents.
    /// </summary>
    /// <param name="userFolder">The temporary directory that takes the place of the user folder.</param>
    /// <param name="agents">The value of <c>--agent</c>.</param>
    /// <returns>The envelope of <c>uninstall</c>.</returns>
    public static Envelope<SkillInstallationData> Uninstall(TempDirectory userFolder, string agents)
    {
        return new SkillUninstallService(UserFolderAt(userFolder), new FileSystem(), new EmbeddedSkillSource())
            .Uninstall(new SkillUninstallRequest(agents, Force: false, ShadeKitApp.CliVersion));
    }

    /// <summary>
    /// Gets the files that the specified skills have below a skills folder.
    /// </summary>
    /// <param name="skillsFolder">
    /// The skills folder relative to the user folder, with <c>/</c>, for example <c>.claude/skills</c>.
    /// </param>
    /// <returns>The files of all shipped skills in the form of <see cref="DirectoryContent.Read" />.</returns>
    public static Dictionary<string, string> ShippedFilesIn(string skillsFolder)
    {
        return Shipped
            .SelectMany(skill => skill.Files.Select(file => KeyValuePair.Create(
                $"{skillsFolder}/{skill.Name}/{file.RelativePath}", Convert.ToHexString(file.Content.Span))))
            .ToDictionary(StringComparer.Ordinal);
    }

    private static IUserFolder UserFolderAt(TempDirectory directory)
    {
        var userFolder = A.Fake<IUserFolder>();
        A.CallTo(() => userFolder.GetPath()).Returns(directory.Path);

        return userFolder;
    }

    private static ISkillSource SourceOf(IReadOnlyList<ShippedSkill> skills)
    {
        var source = A.Fake<ISkillSource>();
        A.CallTo(() => source.GetSkills()).Returns(skills);

        return source;
    }
}
