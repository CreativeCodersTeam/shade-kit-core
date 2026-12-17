using System.Text.Json;
using System.Text.Json.Nodes;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents a valid feature as it was read from its <c>feature.json</c> file.
/// </summary>
/// <param name="Id">The ID of the feature, which equals the name of its folder.</param>
/// <param name="Title">The title of the feature.</param>
/// <param name="Profile">The workflow profile of the feature.</param>
/// <param name="Phase">The phase of the feature.</param>
/// <param name="CreatedAt">The value of <c>createdAt</c> exactly as it is written in the file.</param>
/// <param name="CreatedAtInstant">The point in time that <paramref name="CreatedAt" /> names.</param>
/// <param name="Source">
/// The source of the feature, or <see langword="null" /> if <c>source</c> is missing or is not an object with a string
/// <c>kind</c> and a string or <see langword="null" /> <c>value</c>.
/// </param>
/// <param name="Content">The complete content of the file, including fields that SHADE Kit does not know.</param>
internal sealed record StoredFeature(
    string Id,
    string Title,
    string Profile,
    string Phase,
    string CreatedAt,
    DateTimeOffset CreatedAtInstant,
    FeatureSourceRecord? Source,
    JsonObject Content);

/// <summary>
/// Specifies the result of looking up a feature by its ID.
/// </summary>
internal enum FeatureLookupStatus
{
    /// <summary>
    /// The folder of the feature holds a valid feature.
    /// </summary>
    Found,

    /// <summary>
    /// The feature has no folder.
    /// </summary>
    NotFound,

    /// <summary>
    /// The folder of the feature exists but does not hold a valid feature.
    /// </summary>
    Invalid
}

/// <summary>
/// Represents the result of looking up a feature by its ID.
/// </summary>
/// <param name="Feature">
/// The feature, or <see langword="null" /> if <paramref name="Status" /> is not <see cref="FeatureLookupStatus.Found" />.
/// </param>
/// <param name="Status">The result of the lookup.</param>
internal sealed record FeatureLookup(StoredFeature? Feature, FeatureLookupStatus Status);

/// <summary>
/// Represents the features of a repository.
/// </summary>
/// <param name="Features">The valid features, in no particular order.</param>
/// <param name="Warnings">One <see cref="ShadeKitCodes.FeatureInvalid" /> warning per folder that is not a valid feature.</param>
internal sealed record FeatureListing(IReadOnlyList<StoredFeature> Features, IReadOnlyList<ShadeKitWarning> Warnings);

/// <summary>
/// Lists, finds, creates, replaces, and deletes the features below <c>.shadekit/features/</c>.
/// </summary>
/// <remarks>
/// A folder holds a valid feature if its name matches the ID pattern and its <c>feature.json</c> is valid UTF-8 and
/// valid JSON without duplicate property names, is an object with <c>schemaVersion</c> 1, has the string fields
/// <c>id</c>, <c>title</c>, <c>profile</c>, <c>phase</c>, and <c>createdAt</c>, has an <c>id</c> equal to the folder
/// name, and has a <c>createdAt</c> that is an ISO 8601 date and time. IO failures surface as
/// <see cref="FileOperationException" />.
/// </remarks>
/// <param name="files">The files of the repository.</param>
internal sealed class FeatureStore(RepositoryFiles files)
{
    private static readonly JsonDocumentOptions StrictJson = new JsonDocumentOptions
    {
        AllowDuplicateProperties = false
    };

    private readonly RepositoryFiles _files = files ?? throw new ArgumentNullException(nameof(files));

    /// <summary>
    /// Lists the valid features and reports every folder that is not a valid feature.
    /// </summary>
    /// <remarks>
    /// Every directory directly below <c>.shadekit/features/</c> is a feature folder; files there, such as the pointer
    /// file, are ignored. A missing <c>.shadekit/features/</c> directory has no features.
    /// </remarks>
    /// <returns>
    /// The valid features, and one <see cref="ShadeKitCodes.FeatureInvalid" /> warning per other folder whose message
    /// names the folder by its path relative to the repository root and the reason.
    /// </returns>
    /// <exception cref="FileOperationException">A directory or a <c>feature.json</c> file cannot be read.</exception>
    public FeatureListing List()
    {
        if (!_files.DirectoryExists(FeaturePaths.FeaturesDirectory))
        {
            return new FeatureListing([], []);
        }

        var features = new List<StoredFeature>();
        var warnings = new List<ShadeKitWarning>();

        foreach (var folderName in _files.ListDirectories(FeaturePaths.FeaturesDirectory))
        {
            var (feature, problem) = Read(folderName);

            if (feature is not null)
            {
                features.Add(feature);
            }
            else
            {
                warnings.Add(new ShadeKitWarning(ShadeKitCodes.FeatureInvalid,
                    $"{FeaturePaths.FeaturesDirectory}/{folderName} is not a valid feature: {problem}."));
            }
        }

        return new FeatureListing(features, warnings);
    }

    /// <summary>
    /// Looks up the feature with the specified ID.
    /// </summary>
    /// <param name="id">The ID of the feature.</param>
    /// <returns>
    /// The feature with <see cref="FeatureLookupStatus.Found" />; <see cref="FeatureLookupStatus.NotFound" /> if
    /// <paramref name="id" /> does not match the ID pattern or has no folder; or
    /// <see cref="FeatureLookupStatus.Invalid" /> if its folder does not hold a valid feature.
    /// </returns>
    /// <exception cref="FileOperationException">The <c>feature.json</c> file cannot be read.</exception>
    public FeatureLookup Find(string id)
    {
        if (!FeatureIds.IsValid(id) || !_files.DirectoryExists(FeaturePaths.FeatureDirectory(id)))
        {
            return new FeatureLookup(Feature: null, FeatureLookupStatus.NotFound);
        }

        var (feature, _) = Read(id);

        return feature is null
            ? new FeatureLookup(Feature: null, FeatureLookupStatus.Invalid)
            : new FeatureLookup(feature, FeatureLookupStatus.Found);
    }

    /// <summary>
    /// Determines whether the folder of the specified feature exists, whether or not it holds a valid feature.
    /// </summary>
    /// <param name="id">The ID of the feature.</param>
    /// <returns>
    /// <see langword="true" /> if a directory or a file exists at the path of the feature folder; otherwise,
    /// <see langword="false" />.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id" /> does not match the ID pattern.</exception>
    public bool FolderExists(string id)
    {
        return _files.FileOrDirectoryExists(FeaturePaths.FeatureDirectory(id));
    }

    /// <summary>
    /// Creates the folder of a new feature with its <c>request.md</c> and <c>feature.json</c> files.
    /// </summary>
    /// <remarks>
    /// <c>request.md</c> is written first, then <c>feature.json</c> as UTF-8 without BOM; neither file is overwritten if
    /// it exists. If a write fails and the feature folder did not exist before this call, the folder is deleted, best
    /// effort, before the failure is rethrown; a folder that existed before is never deleted.
    /// </remarks>
    /// <param name="document">The content of <c>feature.json</c>.</param>
    /// <param name="request">The complete content of <c>request.md</c>.</param>
    /// <returns>The paths of the written files relative to the repository root, in the order they were written.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="document" /> or <paramref name="request" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">The ID of <paramref name="document" /> does not match the ID pattern.</exception>
    /// <exception cref="FileOperationException">A file cannot be created or written.</exception>
    public IReadOnlyList<string> Create(FeatureDocument document, byte[] request)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(request);

        var directory = FeaturePaths.FeatureDirectory(document.Id);
        var requestFile = FeaturePaths.RequestFile(document.Id);
        var featureFile = FeaturePaths.FeatureFile(document.Id);
        var featureJson = Utf8.StrictWithoutBom.GetBytes(ShadeKitJson.Serialize(document));
        var folderExisted = _files.FileOrDirectoryExists(directory);

        try
        {
            _files.CreateNew(requestFile, request);
            _files.CreateNew(featureFile, featureJson);
        }
        catch (FileOperationException) when (!folderExisted)
        {
            TryDeleteFolder(directory);
            throw;
        }

        return [requestFile, featureFile];
    }

    /// <summary>
    /// Replaces the <c>feature.json</c> file of the specified feature with the specified content.
    /// </summary>
    /// <remarks>
    /// The file is overwritten in place, without locking, as UTF-8 without BOM in the format of
    /// <see cref="ShadeKitJson.Serialize{T}" />. The properties are written in the order of <paramref name="content" />.
    /// </remarks>
    /// <param name="id">The ID of the feature.</param>
    /// <param name="content">The complete new content of <c>feature.json</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="content" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="id" /> does not match the ID pattern.</exception>
    /// <exception cref="FileOperationException">
    /// The file cannot be written, or a link on its way leads outside the repository root.
    /// </exception>
    public void Replace(string id, JsonObject content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var featureFile = FeaturePaths.FeatureFile(id);

        _files.WriteAllBytes(featureFile, Utf8.StrictWithoutBom.GetBytes(ShadeKitJson.Serialize(content)));
    }

    /// <summary>
    /// Deletes the folder of the specified feature with everything in it, whether or not it holds a valid feature.
    /// </summary>
    /// <param name="id">The ID of the feature.</param>
    /// <exception cref="ArgumentException"><paramref name="id" /> does not match the ID pattern.</exception>
    /// <exception cref="FileOperationException">
    /// The folder does not exist or cannot be deleted completely, or a link on its way leads outside the repository
    /// root.
    /// </exception>
    public void Delete(string id)
    {
        _files.DeleteDirectory(FeaturePaths.FeatureDirectory(id));
    }

    private void TryDeleteFolder(string directory)
    {
        try
        {
            if (_files.DirectoryExists(directory))
            {
                _files.DeleteDirectory(directory);
            }
        }
        catch (FileOperationException)
        {
            // Best effort: the failed write is the failure that is reported.
        }
    }

    private (StoredFeature? Feature, string? Problem) Read(string folderName)
    {
        if (!FeatureIds.IsValid(folderName))
        {
            return (null, "the folder name does not match the ID pattern");
        }

        var featureFile = FeaturePaths.FeatureFile(folderName);

        return _files.FileExists(featureFile)
            ? Parse(folderName, _files.ReadAllBytes(featureFile))
            : (null, "feature.json is missing");
    }

    private static (StoredFeature? Feature, string? Problem) Parse(string folderName, byte[] content)
    {
        // JsonNode accepts invalid UTF-8 inside strings and fails only when such a string is read.
        if (!System.Text.Unicode.Utf8.IsValid(content))
        {
            return (null, "feature.json is not valid UTF-8");
        }

        JsonNode? root;

        try
        {
            root = JsonNode.Parse(content, nodeOptions: null, StrictJson);
        }
        catch (JsonException exception)
        {
            return (null, $"feature.json is not valid JSON ({exception.Message})");
        }

        if (root is not JsonObject document)
        {
            return (null, "feature.json is not a JSON object");
        }

        return ParseDocument(folderName, document);
    }

    private static (StoredFeature? Feature, string? Problem) ParseDocument(string folderName, JsonObject document)
    {
        if (!TryGetValue<int>(document, "schemaVersion", out var schemaVersion)
            || schemaVersion != FeatureDocument.CurrentSchemaVersion)
        {
            return (null, $"the field 'schemaVersion' must be {FeatureDocument.CurrentSchemaVersion}");
        }

        string[] requiredFields = ["id", "title", "profile", "phase", "createdAt"];
        var missingField = requiredFields.FirstOrDefault(name => !TryGetValue<string>(document, name, out _));

        if (missingField is not null)
        {
            return (null, $"the field '{missingField}' is missing or is not a string");
        }

        var id = document["id"]!.GetValue<string>();

        if (!string.Equals(id, folderName, StringComparison.Ordinal))
        {
            return (null, $"the field 'id' ('{id}') does not equal the folder name");
        }

        if (!TryGetValue<DateTimeOffset>(document, "createdAt", out var createdAtInstant))
        {
            return (null, "the field 'createdAt' is not an ISO 8601 date and time");
        }

        var feature = new StoredFeature(
            id,
            document["title"]!.GetValue<string>(),
            document["profile"]!.GetValue<string>(),
            document["phase"]!.GetValue<string>(),
            document["createdAt"]!.GetValue<string>(),
            createdAtInstant,
            ReadSource(document),
            document);

        return (feature, null);
    }

    private static FeatureSourceRecord? ReadSource(JsonObject document)
    {
        if (document["source"] is not JsonObject source || !TryGetValue<string>(source, "kind", out var kind))
        {
            return null;
        }

        return source["value"] switch
        {
            null => new FeatureSourceRecord(kind, Value: null),
            JsonValue value when value.TryGetValue<string>(out var text) => new FeatureSourceRecord(kind, text),
            _ => null
        };
    }

    private static bool TryGetValue<T>(JsonObject document, string name, out T value)
    {
        if (document[name] is JsonValue field && field.TryGetValue(out T? fieldValue))
        {
            value = fieldValue;

            return true;
        }

        value = default!;

        return false;
    }
}
