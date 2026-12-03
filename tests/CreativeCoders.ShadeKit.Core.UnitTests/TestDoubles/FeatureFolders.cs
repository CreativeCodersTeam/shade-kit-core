using System.IO.Abstractions.TestingHelpers;
using System.Text.Json.Nodes;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

/// <summary>
/// Writes feature folders and pointer files below <c>.shadekit/features/</c> of a repository in a
/// <see cref="MockFileSystem" />.
/// </summary>
internal static class FeatureFolders
{
    /// <summary>
    /// Writes a feature with <c>feature.json</c> and <c>request.md</c>; it is valid unless the arguments give a value
    /// that is not.
    /// </summary>
    /// <remarks>
    /// The title is <c>Title of &lt;id&gt;</c>, the creator is <c>Jane Doe &lt;jane@example.com&gt;</c>, and
    /// <c>history</c> is empty. The source is the issue <paramref name="issueUrl" />, or the text source when
    /// <paramref name="issueUrl" /> is <see langword="null" />.
    /// </remarks>
    /// <param name="fileSystem">The file system to write to.</param>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <param name="id">The ID of the feature, which is also its folder name.</param>
    /// <param name="phase">The phase of the feature.</param>
    /// <param name="createdAt">The value of <c>createdAt</c>, written as it is.</param>
    /// <param name="issueUrl">The issue URL of the source, or <see langword="null" /> for a text source.</param>
    /// <param name="profile">The value of <c>profile</c>, written as it is.</param>
    /// <param name="completedSteps">
    /// The entries of <c>completedSteps</c>, written as they are, or <see langword="null" /> for an empty array.
    /// </param>
    /// <param name="planApproved">The value of <c>planApproved</c>.</param>
    public static void WriteFeature(MockFileSystem fileSystem, string root, string id, string phase = "new",
        string createdAt = "2026-11-29T14:15:00+01:00", string? issueUrl = null, string profile = "feature",
        IReadOnlyList<string>? completedSteps = null, bool planApproved = false)
    {
        var steps = new JsonArray();

        foreach (var step in completedSteps ?? [])
        {
            steps.Add(step);
        }

        var document = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["id"] = id,
            ["title"] = $"Title of {id}",
            ["profile"] = profile,
            ["source"] = new JsonObject
            {
                ["kind"] = issueUrl is null ? "text" : "issue",
                ["value"] = issueUrl
            },
            ["createdAt"] = createdAt,
            ["createdBy"] = new JsonObject { ["name"] = "Jane Doe", ["email"] = "jane@example.com" },
            ["phase"] = phase,
            ["completedSteps"] = steps,
            ["planApproved"] = planApproved,
            ["history"] = new JsonArray()
        };

        WriteRaw(fileSystem, root, id, ShadeKitJson.Serialize(document));
        fileSystem.AddFile(FeaturesPath(root, id, "request.md"), new MockFileData($"Request of {id}\n"));
    }

    /// <summary>
    /// Writes the specified text as <c>feature.json</c> of a feature folder.
    /// </summary>
    /// <param name="fileSystem">The file system to write to.</param>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <param name="id">The name of the feature folder; it does not need to match the ID pattern.</param>
    /// <param name="featureJson">The complete content of <c>feature.json</c>, written as UTF-8 without BOM.</param>
    public static void WriteRaw(MockFileSystem fileSystem, string root, string id, string featureJson)
    {
        fileSystem.AddFile(FeaturesPath(root, id, "feature.json"),
            new MockFileData(Utf8.StrictWithoutBom.GetBytes(featureJson)));
    }

    /// <summary>
    /// Writes the specified text as the pointer file <c>.shadekit/features/current-feature.json</c>.
    /// </summary>
    /// <param name="fileSystem">The file system to write to.</param>
    /// <param name="root">The absolute path of the repository root.</param>
    /// <param name="content">The complete content of the pointer file, written as UTF-8 without BOM.</param>
    public static void WritePointer(MockFileSystem fileSystem, string root, string content)
    {
        fileSystem.AddFile(FeaturesPath(root, "current-feature.json"),
            new MockFileData(Utf8.StrictWithoutBom.GetBytes(content)));
    }

    private static string FeaturesPath(string root, params string[] parts)
    {
        return Path.Combine([root, ".shadekit", "features", .. parts]);
    }
}
