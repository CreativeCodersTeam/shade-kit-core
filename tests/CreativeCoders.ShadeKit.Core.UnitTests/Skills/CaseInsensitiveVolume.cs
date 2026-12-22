namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills;

/// <summary>
/// Limits a test to volumes that take two spellings of a name for the same folder, as macOS and Windows do by default.
/// </summary>
internal static class CaseInsensitiveVolume
{
    /// <summary>
    /// Skips the calling test if the volume of the specified folder is case-sensitive.
    /// </summary>
    /// <param name="existingFolder">A folder that exists and whose name has a lowercase letter.</param>
    public static void SkipIfCaseSensitive(string existingFolder)
    {
        Assert.SkipUnless(Directory.Exists(ToOtherSpelling(existingFolder)),
            "On a case-sensitive volume, another spelling is another folder.");
    }

    /// <summary>
    /// Changes the spelling of the last part of a path, so that it differs only in case.
    /// </summary>
    /// <param name="path">The path to change.</param>
    /// <returns>The path with its last part in uppercase.</returns>
    public static string ToOtherSpelling(string path)
    {
        return Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileName(path).ToUpperInvariant());
    }
}
