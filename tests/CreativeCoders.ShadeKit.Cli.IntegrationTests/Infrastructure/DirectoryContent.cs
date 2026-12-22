namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Reads the files below a directory, so tests can compare its content before and after a run.
/// </summary>
internal static class DirectoryContent
{
    /// <summary>
    /// Reads every file below the specified directory.
    /// </summary>
    /// <param name="directory">The directory to read.</param>
    /// <returns>
    /// The path of every file relative to <paramref name="directory" />, with <c>/</c> on every platform, mapped to the
    /// bytes of the file as hexadecimal digits.
    /// </returns>
    public static Dictionary<string, string> Read(string directory)
    {
        return Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).ToDictionary(
            file => Path.GetRelativePath(directory, file).Replace(Path.DirectorySeparatorChar, '/'),
            file => Convert.ToHexString(File.ReadAllBytes(file)),
            StringComparer.Ordinal);
    }
}
