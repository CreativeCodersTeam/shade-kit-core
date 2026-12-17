using System.Text.Json;
using System.Text.Json.Nodes;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents the result of reading the pointer file.
/// </summary>
/// <remarks>
/// At most one of <see cref="Id" /> and <see cref="Warning" /> is set; both are <see langword="null" /> if there is no
/// pointer file.
/// </remarks>
/// <param name="Id">The feature ID that the pointer names, or <see langword="null" /> if there is no valid pointer.</param>
/// <param name="Warning">
/// The <see cref="ShadeKitCodes.PointerInvalid" /> warning, or <see langword="null" /> if the pointer file is missing or
/// valid.
/// </param>
internal sealed record PointerRead(string? Id, ShadeKitWarning? Warning);

/// <summary>
/// Reads, writes, and deletes the pointer file <c>.shadekit/features/current-feature.json</c>, which names the
/// current feature.
/// </summary>
/// <remarks>
/// The pointer file is <c>{ "schemaVersion": 1, "id": "&lt;id&gt;" }</c>. Whether the named feature exists is not
/// checked here.
/// </remarks>
internal static class CurrentFeaturePointer
{
    private const int SupportedSchemaVersion = 1;

    private static readonly JsonDocumentOptions StrictJson = new JsonDocumentOptions
    {
        AllowDuplicateProperties = false
    };

    /// <summary>
    /// Reads the pointer file of the specified repository.
    /// </summary>
    /// <remarks>
    /// The pointer is invalid if it is not valid UTF-8 or not valid JSON without duplicate property names, if its value
    /// is not an object, if <c>schemaVersion</c> is not the integer 1, or if <c>id</c> is not a string that matches the
    /// ID pattern.
    /// </remarks>
    /// <param name="files">The files of the repository.</param>
    /// <returns>
    /// The ID that a valid pointer names; no ID and no warning if there is no pointer file; or no ID and a
    /// <see cref="ShadeKitCodes.PointerInvalid" /> warning whose message names the file and the reason.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="files" /> is <see langword="null" />.</exception>
    /// <exception cref="FileOperationException">The pointer file exists but cannot be read.</exception>
    public static PointerRead Read(RepositoryFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);

        if (!files.FileExists(FeaturePaths.PointerFile))
        {
            return new PointerRead(Id: null, Warning: null);
        }

        var content = files.ReadAllBytes(FeaturePaths.PointerFile);

        // JsonNode accepts invalid UTF-8 inside strings and fails only when such a string is read.
        if (!System.Text.Unicode.Utf8.IsValid(content))
        {
            return Invalid("it is not valid UTF-8");
        }

        JsonNode? root;

        try
        {
            root = JsonNode.Parse(content, nodeOptions: null, StrictJson);
        }
        catch (JsonException exception)
        {
            return Invalid($"it is not valid JSON ({exception.Message})");
        }

        if (root is not JsonObject pointer)
        {
            return Invalid("its value is not a JSON object");
        }

        if (pointer["schemaVersion"] is not JsonValue schemaVersion
            || !schemaVersion.TryGetValue<int>(out var version)
            || version != SupportedSchemaVersion)
        {
            return Invalid($"the field 'schemaVersion' must be {SupportedSchemaVersion}");
        }

        if (pointer["id"] is not JsonValue idValue
            || !idValue.TryGetValue<string>(out var id)
            || !FeatureIds.IsValid(id))
        {
            return Invalid("the field 'id' must be a string that matches the ID pattern");
        }

        return new PointerRead(id, Warning: null);
    }

    /// <summary>
    /// Writes the pointer file so that it names the specified feature, replacing an existing pointer file.
    /// </summary>
    /// <remarks>
    /// The file is written with <see cref="ShadeKitJson" /> as UTF-8 without BOM.
    /// </remarks>
    /// <param name="files">The files of the repository.</param>
    /// <param name="id">The ID of the feature that becomes the current feature.</param>
    /// <exception cref="ArgumentNullException"><paramref name="files" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="id" /> does not match the ID pattern.</exception>
    /// <exception cref="FileOperationException">The pointer file cannot be written.</exception>
    public static void Write(RepositoryFiles files, string id)
    {
        ArgumentNullException.ThrowIfNull(files);

        if (!FeatureIds.IsValid(id))
        {
            throw new ArgumentException($"The feature ID '{id}' does not match the ID pattern.", nameof(id));
        }

        var json = ShadeKitJson.Serialize(new PointerDocument(SupportedSchemaVersion, id));
        files.WriteAllBytes(FeaturePaths.PointerFile, Utf8.StrictWithoutBom.GetBytes(json));
    }

    /// <summary>
    /// Deletes the pointer file, whatever feature it names.
    /// </summary>
    /// <param name="files">The files of the repository.</param>
    /// <exception cref="ArgumentNullException"><paramref name="files" /> is <see langword="null" />.</exception>
    /// <exception cref="FileOperationException">The pointer file cannot be deleted.</exception>
    public static void Delete(RepositoryFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);

        files.DeleteFile(FeaturePaths.PointerFile);
    }

    private static PointerRead Invalid(string reason)
    {
        return new PointerRead(Id: null,
            new ShadeKitWarning(ShadeKitCodes.PointerInvalid, $"{FeaturePaths.PointerFile} is invalid: {reason}."));
    }

    /// <summary>
    /// Represents the content of the pointer file.
    /// </summary>
    /// <param name="SchemaVersion">The version of the pointer file format.</param>
    /// <param name="Id">The ID of the current feature.</param>
    private sealed record PointerDocument(int SchemaVersion, string Id);
}
