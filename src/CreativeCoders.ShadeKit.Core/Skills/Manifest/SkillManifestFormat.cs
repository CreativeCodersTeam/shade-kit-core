using System.Text.Json;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Skills.Manifest;

/// <summary>
/// Represents the result of parsing the content of the manifest file.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Manifest" /> and <see cref="Problem" /> is set.
/// </remarks>
/// <param name="Manifest">The manifest, or <see langword="null" /> if the content is not valid.</param>
/// <param name="Problem">
/// The first problem that makes the content invalid, as part of a sentence, or <see langword="null" /> if the content
/// is valid.
/// </param>
internal sealed record SkillManifestParse(SkillManifest? Manifest, string? Problem);

/// <summary>
/// Converts the manifest to and from the content of the manifest file.
/// </summary>
/// <remarks>
/// Skills, entries (by skill folder), agents, and files are in ordinal order in the written content, and so are the
/// entries, agents, and files of a parsed manifest. An agent or a file that a list names more than once is in it once.
/// </remarks>
internal static class SkillManifestFormat
{
    private const int SupportedSchemaVersion = 1;

    private static readonly JsonDocumentOptions StrictJson = new JsonDocumentOptions
    {
        AllowDuplicateProperties = false
    };

    private static readonly JsonSerializerOptions ReadOptions = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Converts the specified manifest to the content of the manifest file.
    /// </summary>
    /// <param name="manifest">The manifest to convert.</param>
    /// <returns>The manifest as indented JSON, in UTF-8 without BOM and with LF.</returns>
    public static byte[] Serialize(SkillManifest manifest)
    {
        var skills = new SortedDictionary<string, IReadOnlyList<SkillManifestDocumentEntry?>?>(StringComparer.Ordinal);

        foreach (var (skillName, entries) in manifest.Skills)
        {
            skills.Add(skillName, Order(entries)
                .Select(entry => new SkillManifestDocumentEntry(entry.Directory, entry.Agents, entry.Version,
                    entry.Hash, entry.Files))
                .ToList());
        }

        var document = new SkillManifestDocument(SupportedSchemaVersion, Order(manifest.Agents), skills);

        return Utf8.StrictWithoutBom.GetBytes(ShadeKitJson.Serialize(document));
    }

    /// <summary>
    /// Parses and validates the content of the manifest file.
    /// </summary>
    /// <remarks>
    /// The content must be valid UTF-8 and valid JSON without duplicate property names, and keep the rules of
    /// <see cref="SkillManifestDocument.FindProblem" />. Unknown fields are ignored.
    /// </remarks>
    /// <param name="content">The content of the manifest file.</param>
    /// <returns>The manifest, or the first problem that makes the content invalid.</returns>
    public static SkillManifestParse Parse(byte[] content)
    {
        // JsonDocument accepts invalid UTF-8 inside strings and fails only when a string is read.
        if (!System.Text.Unicode.Utf8.IsValid(content))
        {
            return Invalid("it is not valid UTF-8");
        }

        JsonDocument json;

        try
        {
            json = JsonDocument.Parse(content, StrictJson);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            // JsonDocument throws an InvalidOperationException for a property name with an unpaired surrogate.
            return Invalid($"it is not valid JSON ({exception.Message})");
        }

        using (json)
        {
            return Parse(json.RootElement);
        }
    }

    private static SkillManifestParse Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return Invalid("its value is not a JSON object");
        }

        // Checked before the other fields, because a later format can give them another type.
        if (!root.TryGetProperty("schemaVersion", out var schemaVersion)
            || schemaVersion.ValueKind != JsonValueKind.Number
            || !schemaVersion.TryGetInt32(out var version)
            || version != SupportedSchemaVersion)
        {
            return Invalid($"the field 'schemaVersion' must be {SupportedSchemaVersion}");
        }

        SkillManifestDocument document;

        try
        {
            document = root.Deserialize<SkillManifestDocument>(ReadOptions)!;
        }
        catch (JsonException exception)
        {
            return Invalid($"the value at '{exception.Path}' has the wrong type");
        }

        return document.FindProblem() is { } problem
            ? Invalid(problem)
            : new SkillManifestParse(ToManifest(document), Problem: null);
    }

    // Only for a document without a problem, in which no value is null.
    private static SkillManifest ToManifest(SkillManifestDocument document)
    {
        var skills = document.Skills!.ToDictionary(
            skill => skill.Key,
            IReadOnlyList<SkillManifestEntry> (skill) => Order(skill.Value!.Select(entry => ToEntry(entry!))),
            StringComparer.Ordinal);

        return new SkillManifest(Order(document.Agents!), skills);
    }

    private static SkillManifestEntry ToEntry(SkillManifestDocumentEntry entry)
    {
        return new SkillManifestEntry(Path.GetFullPath(entry.Directory!), Order(entry.Agents!), entry.Version!,
            entry.Hash!, Order(entry.Files!));
    }

    private static List<SkillManifestEntry> Order(IEnumerable<SkillManifestEntry> entries)
    {
        return entries
            .Select(entry => entry with { Agents = Order(entry.Agents), Files = Order(entry.Files) })
            .OrderBy(entry => entry.Directory, StringComparer.Ordinal)
            .ToList();
    }

    private static List<string> Order(IEnumerable<string?> values)
    {
        return values.OfType<string>().Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }

    private static SkillManifestParse Invalid(string problem)
    {
        return new SkillManifestParse(Manifest: null, problem);
    }
}
