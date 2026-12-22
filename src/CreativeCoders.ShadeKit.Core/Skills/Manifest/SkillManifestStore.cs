using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Skills.Manifest;

/// <summary>
/// Represents the result of loading the manifest.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Manifest" /> and <see cref="Error" /> is set.
/// </remarks>
/// <param name="Manifest">The manifest, or <see langword="null" /> if the file is not valid.</param>
/// <param name="Error">
/// The <see cref="ShadeKitCodes.ManifestInvalid" /> error, or <see langword="null" /> if the file is valid or missing.
/// </param>
internal sealed record SkillManifestLoad(SkillManifest? Manifest, ShadeKitError? Error);

/// <summary>
/// Loads and saves the manifest file <c>.shade-kit/skills-manifest.json</c> below the user folder.
/// </summary>
/// <remarks>
/// The folder <c>.shade-kit</c> may be a symbolic link, but the manifest file itself may not, because saving would
/// replace the link.
/// </remarks>
/// <param name="fileSystem">The file system that holds the user folder.</param>
/// <param name="userFolder">The absolute path of the user folder.</param>
internal sealed class SkillManifestStore(IFileSystem fileSystem, string userFolder)
{
    private const string ManifestFolder = ".shade-kit";

    private const string ManifestFile = "skills-manifest.json";

    private readonly SkillFiles _files = new SkillFiles(fileSystem, Path.Combine(userFolder, ManifestFolder));

    /// <summary>
    /// Loads the manifest.
    /// </summary>
    /// <returns>
    /// The manifest, which is <see cref="SkillManifest.Empty" /> if there is no manifest file; or a
    /// <see cref="ShadeKitCodes.ManifestInvalid" /> error whose message names the file and the reason.
    /// </returns>
    /// <exception cref="FileOperationException">
    /// The manifest file cannot be read, or a link or a folder stands at its path.
    /// </exception>
    public SkillManifestLoad Load()
    {
        if (_files.FindOccupant(ManifestFile) is null)
        {
            return new SkillManifestLoad(SkillManifest.Empty, Error: null);
        }

        var manifestPath = Path.Combine(_files.Root, ManifestFile);
        var content = _files.ReadFile(ManifestFile)
                      ?? throw new FileOperationException(manifestPath,
                          new IOException("The manifest is not a regular file."));
        var (manifest, problem) = SkillManifestFormat.Parse(content);

        return problem is null
            ? new SkillManifestLoad(manifest, Error: null)
            : new SkillManifestLoad(Manifest: null,
                new ShadeKitError(ShadeKitCodes.ManifestInvalid, $"{manifestPath} is invalid: {problem}."));
    }

    /// <summary>
    /// Saves the specified manifest, replacing the manifest file atomically.
    /// </summary>
    /// <remarks>
    /// The folder of the manifest is created as needed. The existing file is not checked, so call
    /// <see cref="Load" /> first: an invalid manifest must never be replaced.
    /// </remarks>
    /// <param name="manifest">The manifest to save.</param>
    /// <exception cref="FileOperationException">
    /// The manifest file cannot be written; an existing file keeps its content.
    /// </exception>
    public void Save(SkillManifest manifest)
    {
        _files.WriteFile(ManifestFile, SkillManifestFormat.Serialize(manifest));
    }
}
