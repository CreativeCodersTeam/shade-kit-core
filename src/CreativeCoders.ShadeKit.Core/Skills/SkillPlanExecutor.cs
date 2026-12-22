using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Skills.Manifest;
using CreativeCoders.ShadeKit.Core.Skills.Planning;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Carries out a plan: changes the skill folders and saves the manifest after each of them.
/// </summary>
/// <remarks>
/// The executor decides nothing. A plan with conflicts has no actions and no manifest, so nothing is written for it.
/// </remarks>
/// <param name="fileSystem">The file system that holds the skills folders.</param>
/// <param name="saveManifest">Saves the manifest, as <see cref="SkillManifestStore.Save" /> does.</param>
internal sealed class SkillPlanExecutor(IFileSystem fileSystem, Action<SkillManifest> saveManifest)
{
    /// <summary>
    /// Carries out the specified plan.
    /// </summary>
    /// <param name="plan">The plan to carry out.</param>
    /// <exception cref="FileOperationException">
    /// A file cannot be written or deleted. The changes made before stay, and the manifest holds every skill folder
    /// that was completed.
    /// </exception>
    public void Execute(SkillPlan plan)
    {
        foreach (var action in plan.Actions)
        {
            ChangeFiles(action);
            saveManifest(action.Manifest);
        }

        if (plan.FinalManifest is { } finalManifest)
        {
            saveManifest(finalManifest);
        }
    }

    private void ChangeFiles(SkillAction action)
    {
        var files = new SkillFiles(fileSystem, action.SkillsFolder);

        foreach (var path in action.Changes.ToRemove)
        {
            files.RemoveLinkOrFile(path);
        }

        foreach (var file in action.Changes.ToWrite)
        {
            files.WriteFile($"{action.SkillName}/{file.RelativePath}", file.Content);
        }

        // Even without files, DeleteFiles would delete an empty skill folder.
        if (action.Changes.ToDelete.Count > 0)
        {
            files.DeleteFiles(action.SkillName, action.Changes.ToDelete);
        }
    }
}
