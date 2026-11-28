using CreativeCoders.ShadeKit.Core.Templates;

namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Provides the paths of the <c>.shadekit/</c> structure and resolves them safely below a repository root.
/// </summary>
/// <remarks>
/// Every relative path uses <c>/</c> as separator and is relative to the repository root, which is the form used in
/// the output and in the envelope.
/// </remarks>
internal static class ShadeKitPaths
{
    /// <summary>
    /// The name of the SHADE Kit directory below the repository root.
    /// </summary>
    public const string ShadeKitDirectory = ".shadekit";

    /// <summary>
    /// The path of the configuration file, relative to the repository root.
    /// </summary>
    public const string ConfigFile = ShadeKitDirectory + "/config.json";

    /// <summary>
    /// The path of the git ignore file of the SHADE Kit directory, relative to the repository root.
    /// </summary>
    public const string GitIgnoreFile = ShadeKitDirectory + "/.gitignore";

    /// <summary>
    /// The path of the placeholder file that keeps the features directory in git, relative to the repository root.
    /// </summary>
    public const string FeaturesKeepFile = ShadeKitDirectory + "/features/.gitkeep";

    /// <summary>
    /// The path of the placeholder file that keeps the discussions directory in git, relative to the repository root.
    /// </summary>
    public const string DiscussionsKeepFile = ShadeKitDirectory + "/discussions/.gitkeep";

    private const string TemplatesDirectory = ShadeKitDirectory + "/templates/";

    private const char RelativeSeparator = '/';

    /// <summary>
    /// Gets the path of the specified template inside <c>.shadekit/templates/</c>.
    /// </summary>
    /// <param name="template">The shipped template.</param>
    /// <returns>The path of the template file, relative to the repository root.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="template" /> is <see langword="null" />.</exception>
    public static string TemplateFile(ShippedTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);

        return TemplatesDirectory + template.RelativePath;
    }

    /// <summary>
    /// Gets the paths of all files of the <c>.shadekit/</c> structure, in the order in which <c>init</c> reports them.
    /// </summary>
    /// <param name="templates">The shipped templates, in the order of the shipped template set.</param>
    /// <returns>
    /// The paths of <c>config.json</c>, <c>.gitignore</c>, every template in the order of
    /// <paramref name="templates" />, <c>features/.gitkeep</c>, and <c>discussions/.gitkeep</c>, each relative to the
    /// repository root. Directories are not part of the list.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="templates" /> is <see langword="null" />.</exception>
    public static IReadOnlyList<string> StructureFiles(IReadOnlyList<ShippedTemplate> templates)
    {
        ArgumentNullException.ThrowIfNull(templates);

        return
        [
            ConfigFile,
            GitIgnoreFile,
            .. templates.Select(TemplateFile),
            FeaturesKeepFile,
            DiscussionsKeepFile
        ];
    }

    /// <summary>
    /// Resolves the specified relative path to a full path below the specified repository root.
    /// </summary>
    /// <remarks>
    /// The path is normalised before the checks, so <c>..</c> segments cannot move it out of the root, and a
    /// template path cannot move out of <c>.shadekit/templates/</c>. Symbolic links are not resolved here;
    /// <see cref="RepositoryLinkGuard" /> checks where they lead before a path is read or written.
    /// </remarks>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <param name="relativePath">The path relative to <paramref name="root" />, with <c>/</c> as separator.</param>
    /// <returns>The normalised full path of <paramref name="relativePath" />.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="root" /> or <paramref name="relativePath" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The full path is not below <paramref name="root" />, or <paramref name="relativePath" /> starts with
    /// <c>.shadekit/templates/</c> and its full path is not below that directory.
    /// </exception>
    public static string Resolve(string root, string relativePath)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(relativePath);

        var fullRoot = Path.GetFullPath(root);
        var fullPath = ToFullPath(fullRoot, relativePath);

        if (!IsBelow(fullRoot, fullPath))
        {
            throw new InvalidOperationException(
                $"The path '{relativePath}' leaves the repository root '{fullRoot}'.");
        }

        if (relativePath.StartsWith(TemplatesDirectory, StringComparison.Ordinal)
            && !IsBelow(ToFullPath(fullRoot, TemplatesDirectory), fullPath))
        {
            throw new InvalidOperationException(
                $"The template path '{relativePath}' leaves the directory '{TemplatesDirectory}'.");
        }

        return fullPath;
    }

    private static string ToFullPath(string fullRoot, string relativePath)
    {
        var platformPath = relativePath.Replace(RelativeSeparator, Path.DirectorySeparatorChar);

        return Path.GetFullPath(Path.Combine(fullRoot, platformPath));
    }

    /// <summary>
    /// Determines whether the specified full path lies below the specified full directory path.
    /// </summary>
    /// <remarks>The comparison is lexical; symbolic links are not resolved.</remarks>
    /// <param name="fullDirectory">The normalised full path of the directory.</param>
    /// <param name="fullPath">The normalised full path to check.</param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="fullPath" /> is inside <paramref name="fullDirectory" /> and not the
    /// directory itself; otherwise, <see langword="false" />.
    /// </returns>
    internal static bool IsBelow(string fullDirectory, string fullPath)
    {
        var relative = Path.GetRelativePath(fullDirectory, fullPath);

        return relative != "."
               && relative != ".."
               && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
               && !Path.IsPathRooted(relative);
    }
}
