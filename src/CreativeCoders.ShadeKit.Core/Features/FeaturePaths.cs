using CreativeCoders.ShadeKit.Core.Init;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Provides the paths below <c>.shadekit/features/</c>.
/// </summary>
/// <remarks>
/// Every path is relative to the repository root and uses <c>/</c> as separator, which is the form used in the output
/// and in the envelope. A feature ID becomes part of a path only after it was checked against the ID pattern, so a
/// feature path cannot leave <c>.shadekit/features/</c>.
/// </remarks>
internal static class FeaturePaths
{
    /// <summary>
    /// The path of the directory that holds the feature folders, relative to the repository root.
    /// </summary>
    public const string FeaturesDirectory = ShadeKitPaths.ShadeKitDirectory + "/features";

    /// <summary>
    /// The path of the pointer file that names the current feature, relative to the repository root.
    /// </summary>
    public const string PointerFile = FeaturesDirectory + "/current-feature.json";

    private const string FeatureFileName = "feature.json";

    private const string RequestFileName = "request.md";

    /// <summary>
    /// Gets the path of the folder of the specified feature.
    /// </summary>
    /// <param name="id">The ID of the feature.</param>
    /// <returns>The path <c>.shadekit/features/&lt;id&gt;</c>, relative to the repository root.</returns>
    /// <exception cref="ArgumentException"><paramref name="id" /> does not match the ID pattern.</exception>
    public static string FeatureDirectory(string id)
    {
        if (!FeatureIds.IsValid(id))
        {
            throw new ArgumentException($"The feature ID '{id}' does not match the ID pattern.", nameof(id));
        }

        return FeaturesDirectory + "/" + id;
    }

    /// <summary>
    /// Gets the path of the <c>feature.json</c> file of the specified feature.
    /// </summary>
    /// <param name="id">The ID of the feature.</param>
    /// <returns>The path <c>.shadekit/features/&lt;id&gt;/feature.json</c>, relative to the repository root.</returns>
    /// <exception cref="ArgumentException"><paramref name="id" /> does not match the ID pattern.</exception>
    public static string FeatureFile(string id)
    {
        return FeatureDirectory(id) + "/" + FeatureFileName;
    }

    /// <summary>
    /// Gets the path of the <c>request.md</c> file of the specified feature.
    /// </summary>
    /// <param name="id">The ID of the feature.</param>
    /// <returns>The path <c>.shadekit/features/&lt;id&gt;/request.md</c>, relative to the repository root.</returns>
    /// <exception cref="ArgumentException"><paramref name="id" /> does not match the ID pattern.</exception>
    public static string RequestFile(string id)
    {
        return FeatureDirectory(id) + "/" + RequestFileName;
    }
}
