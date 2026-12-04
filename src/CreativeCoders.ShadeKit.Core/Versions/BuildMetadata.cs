namespace CreativeCoders.ShadeKit.Core.Versions;

/// <summary>
/// Removes the SemVer build metadata from a version string.
/// </summary>
/// <remarks>
/// The informational version of the CLI assembly can carry build metadata after a <c>+</c>, for example
/// <c>1.2.0+abc123</c>. SHADE Kit reports and records the version without it, both in the output of
/// <c>shade-kit version</c> and in <c>initializedWith</c> of <c>.shadekit/config.json</c>. The CLI removes it once,
/// when it reads its own version at its composition root, so Core services receive the version without build
/// metadata.
/// </remarks>
public static class BuildMetadata
{
    private const char Separator = '+';

    /// <summary>
    /// Returns the specified version without its build metadata.
    /// </summary>
    /// <param name="version">A version string, for example <c>1.2.0-beta.1+abc123</c>.</param>
    /// <returns>
    /// The part of <paramref name="version" /> before the first <c>+</c>, for example <c>1.2.0-beta.1</c>; or
    /// <paramref name="version" /> unchanged if it contains no <c>+</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="version" /> is <see langword="null" />.</exception>
    public static string Strip(string version)
    {
        ArgumentNullException.ThrowIfNull(version);

        var separatorIndex = version.IndexOf(Separator, StringComparison.Ordinal);

        return separatorIndex < 0 ? version : version[..separatorIndex];
    }
}
