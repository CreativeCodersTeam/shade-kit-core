using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Runs <c>update</c>, which brings every installed agent to the skills of the running CLI.
/// </summary>
public interface ISkillUpdateService
{
    /// <summary>
    /// Runs <c>update</c>: does what <see cref="ISkillInstallService.Install" /> does, for every agent in the manifest.
    /// </summary>
    /// <remarks>
    /// Every check runs before the first write. There is no rollback: if a write fails, the skills written before it
    /// stay, and another run completes the rest.
    /// </remarks>
    /// <param name="request">The input of <c>update</c>.</param>
    /// <returns>
    /// The envelope of <c>update</c>: on success the skills folders and what happened to each skill in them, or no
    /// folders and the warning <see cref="ShadeKitCodes.NothingInstalled" /> if the manifest names no agent; otherwise,
    /// no data and an <see cref="ShadeKitCodes.IoError" />, <see cref="ShadeKitCodes.ManifestInvalid" />, or
    /// <see cref="ShadeKitCodes.SkillConflict" /> error. A <see cref="ShadeKitCodes.SkillConflict" /> error comes with
    /// one <see cref="ShadeKitCodes.SkillModified" /> or <see cref="ShadeKitCodes.SkillNotManaged" /> warning per
    /// conflict.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="SkillUpdateRequest.CliVersion" /> is <see langword="null" />.
    /// </exception>
    Envelope<SkillInstallationData> Update(SkillUpdateRequest request);
}
