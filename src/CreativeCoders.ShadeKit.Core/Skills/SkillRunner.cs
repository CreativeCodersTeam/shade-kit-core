using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.Skills.Planning;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Represents the agents a run works for, chosen with the manifest at hand.
/// </summary>
/// <param name="Agents">Known agents, each once; empty if there is nothing to do.</param>
/// <param name="Warnings">The warnings about agents that were left out; empty if there are none.</param>
internal sealed record SkillAgentSelection(IReadOnlyList<string> Agents, IReadOnlyList<ShadeKitWarning> Warnings);

/// <summary>
/// Runs what <c>install</c>, <c>update</c>, and <c>uninstall</c> have in common, from the user folder to the envelope.
/// </summary>
/// <remarks>
/// The checks run in this order, all before the first write: user folder, manifest, nothing installed, conflicts. The
/// caller checks the arguments before that.
/// </remarks>
/// <param name="userFolder">The user folder that holds the skills folders and the manifest.</param>
/// <param name="fileSystem">The file system that holds the user folder.</param>
/// <param name="skillSource">The skills the running CLI ships with.</param>
internal sealed class SkillRunner(IUserFolder userFolder, IFileSystem fileSystem, ISkillSource skillSource)
{
    /// <summary>
    /// Plans a run and carries it out if there are no conflicts.
    /// </summary>
    /// <param name="operation">One of the enumeration values that specifies what the run does for its agents.</param>
    /// <param name="force">
    /// <see langword="true" /> to overwrite conflicts; <see langword="false" /> to stop at them.
    /// </param>
    /// <param name="cliVersion">The SemVer version of the running CLI without build metadata.</param>
    /// <param name="selectAgents">Chooses the agents of the run from the loaded manifest.</param>
    /// <returns>
    /// A success envelope with the result per skills folder, without folders if no agent was chosen; otherwise, an
    /// envelope with an <see cref="ShadeKitCodes.IoError" />, <see cref="ShadeKitCodes.ManifestInvalid" />, or
    /// <see cref="ShadeKitCodes.SkillConflict" /> error.
    /// </returns>
    public Envelope<SkillInstallationData> Run(SkillOperation operation, bool force, string cliVersion,
        Func<SkillManifest, SkillAgentSelection> selectAgents)
    {
        if (userFolder.GetPath() is not { } userFolderPath)
        {
            return Failure(ShadeKitCodes.IoError,
                "The user folder cannot be determined, so there is no place for the skills. Nothing was changed.", []);
        }

        IReadOnlyList<ShadeKitWarning> warnings = [];

        try
        {
            var manifestStore = new SkillManifestStore(fileSystem, userFolderPath);
            var load = manifestStore.Load();

            if (load.Manifest is not { } manifest)
            {
                // SkillManifestLoad carries an error whenever it has no manifest.
                return Envelope<SkillInstallationData>.Failure(load.Error!, []);
            }

            var selection = selectAgents(manifest);
            warnings = selection.Warnings;

            if (selection.Agents.Count == 0)
            {
                return Success(cliVersion, [], warnings);
            }

            var plan = CreatePlan(new SkillPlanRequest
            {
                Operation = operation,
                Agents = selection.Agents,
                Force = force,
                CliVersion = cliVersion,
                UserFolder = userFolderPath,
                Manifest = manifest,
                Skills = skillSource.GetSkills()
            });

            if (plan.Conflicts.Count > 0)
            {
                return Conflict(plan.Conflicts);
            }

            new SkillPlanExecutor(fileSystem, manifestStore.Save).Execute(plan);

            return Success(cliVersion, plan.Directories, warnings);
        }
        catch (FileOperationException exception)
        {
            // No rollback: what has been changed stays, and a later run completes the rest.
            return Failure(ShadeKitCodes.IoError, exception.Message, warnings);
        }
    }

    private SkillPlan CreatePlan(SkillPlanRequest request)
    {
        var resolvedFolders = new SkillFolderResolver(fileSystem).ResolveAll(request.GetSkillsFolders());
        var layout = SkillLayout.Create(request, resolvedFolders);
        var facts = new SkillFolderFactsReader(fileSystem).Read(layout.Folders);

        return SkillPlanner.Plan(layout, facts);
    }

    private static Envelope<SkillInstallationData> Success(string cliVersion,
        IReadOnlyList<SkillDirectoryReport> directories, IReadOnlyList<ShadeKitWarning> warnings)
    {
        return Envelope<SkillInstallationData>.Success(new SkillInstallationData(cliVersion, directories), warnings);
    }

    private static Envelope<SkillInstallationData> Failure(string code, string message,
        IReadOnlyList<ShadeKitWarning> warnings)
    {
        return Envelope<SkillInstallationData>.Failure(new ShadeKitError(code, message), warnings);
    }

    // The warnings hold only the conflicts, not those about agents that were left out.
    private static Envelope<SkillInstallationData> Conflict(IReadOnlyList<SkillConflict> conflicts)
    {
        var problem = conflicts.Count == 1
            ? "1 skill folder is not as shade-kit installed it"
            : $"{conflicts.Count} skill folders are not as shade-kit installed them";

        return Failure(ShadeKitCodes.SkillConflict,
            $"Nothing was changed: {problem}. Use --force to overwrite or delete these skills without a backup.",
            conflicts.Select(ToWarning).ToList());
    }

    private static ShadeKitWarning ToWarning(SkillConflict conflict)
    {
        var problem = conflict.Code == ShadeKitCodes.SkillModified
            ? "was changed after shade-kit installed it"
            : "was not installed by shade-kit, or a symbolic link or a file has taken its place";

        return new ShadeKitWarning(conflict.Code, $"The skill folder '{conflict.SkillFolder}' {problem}.");
    }
}
