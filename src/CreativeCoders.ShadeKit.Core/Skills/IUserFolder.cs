namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Provides the user folder, below which the skills folders of the agents and the manifest lie.
/// </summary>
public interface IUserFolder
{
    /// <summary>
    /// Gets the path of the user folder.
    /// </summary>
    /// <returns>
    /// The absolute path of the user folder, or <see langword="null" /> if it cannot be determined. A caller must then
    /// write nothing.
    /// </returns>
    string? GetPath();
}
