using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Runs <c>install</c>, which installs the shipped skills for the named agents.
/// </summary>
public interface ISkillInstallService
{
    /// <summary>
    /// Runs <c>install</c>: writes every shipped skill to the skills folder of each named agent, moves skills that are
    /// recorded for them in another folder, and removes skills that are no longer shipped.
    /// </summary>
    /// <remarks>
    /// Every check runs before the first write. There is no rollback: if a write fails, the skills written before it
    /// stay, and another run completes the rest.
    /// </remarks>
    /// <param name="request">The input of <c>install</c>.</param>
    /// <returns>
    /// The envelope of <c>install</c>: on success the skills folders and what happened to each skill in them;
    /// otherwise, no data and a <see cref="ShadeKitCodes.UsageError" />, <see cref="ShadeKitCodes.IoError" />,
    /// <see cref="ShadeKitCodes.ManifestInvalid" />, or <see cref="ShadeKitCodes.SkillConflict" /> error. A
    /// <see cref="ShadeKitCodes.SkillConflict" /> error comes with one <see cref="ShadeKitCodes.SkillModified" /> or
    /// <see cref="ShadeKitCodes.SkillNotManaged" /> warning per conflict.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="SkillInstallRequest.CliVersion" /> is <see langword="null" />.
    /// </exception>
    Envelope<SkillInstallationData> Install(SkillInstallRequest request);
}
