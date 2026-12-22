using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Runs <c>uninstall</c>, which removes the installed skills for the named agents.
/// </summary>
public interface ISkillUninstallService
{
    /// <summary>
    /// Runs <c>uninstall</c>: takes the named agents out of the manifest and deletes the skills that no other agent
    /// uses.
    /// </summary>
    /// <remarks>
    /// The skills are looked up in the folders the manifest records. Every check runs before the first deletion. There
    /// is no rollback: if a deletion fails, the skills deleted before it stay deleted, and another run completes the
    /// rest.
    /// </remarks>
    /// <param name="request">The input of <c>uninstall</c>.</param>
    /// <returns>
    /// The envelope of <c>uninstall</c>: on success the skills folders and what happened to each skill in them, with
    /// the warning <see cref="ShadeKitCodes.NothingInstalled" /> that names the agents without installed skills, if
    /// there are any; otherwise, no data and a <see cref="ShadeKitCodes.UsageError" />,
    /// <see cref="ShadeKitCodes.IoError" />, <see cref="ShadeKitCodes.ManifestInvalid" />, or
    /// <see cref="ShadeKitCodes.SkillConflict" /> error. A <see cref="ShadeKitCodes.SkillConflict" /> error comes with
    /// one <see cref="ShadeKitCodes.SkillModified" /> or <see cref="ShadeKitCodes.SkillNotManaged" /> warning per
    /// conflict.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="SkillUninstallRequest.CliVersion" /> is <see langword="null" />.
    /// </exception>
    Envelope<SkillInstallationData> Uninstall(SkillUninstallRequest request);
}
