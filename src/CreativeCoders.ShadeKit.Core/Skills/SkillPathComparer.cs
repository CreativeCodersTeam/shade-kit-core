namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Provides the comparison of full paths of skill folders and skills folders.
/// </summary>
internal static class SkillPathComparer
{
    /// <summary>
    /// Gets the comparer for the running operating system.
    /// </summary>
    /// <value>
    /// A comparer that is case-insensitive on Windows and case-sensitive on every other system.
    /// </value>
    public static StringComparer Current { get; } =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
}
