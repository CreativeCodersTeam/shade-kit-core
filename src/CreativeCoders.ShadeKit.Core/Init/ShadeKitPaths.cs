using CreativeCoders.ShadeKit.Core.Files;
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
    /// Resolves the specified path of the <c>.shadekit/</c> structure to a full path below the specified repository
    /// root.
    /// </summary>
    /// <remarks>
    /// The path is resolved with <see cref="RepositoryPath.Resolve" />, so it cannot move out of the root; in addition,
    /// a template path cannot move out of <c>.shadekit/templates/</c>.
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
        var fullPath = RepositoryPath.Resolve(root, relativePath);

        if (relativePath.StartsWith(TemplatesDirectory, StringComparison.Ordinal)
            && !RepositoryPath.IsBelow(RepositoryPath.Resolve(root, TemplatesDirectory), fullPath))
        {
            throw new InvalidOperationException(
                $"The template path '{relativePath}' leaves the directory '{TemplatesDirectory}'.");
        }

        return fullPath;
    }
}
