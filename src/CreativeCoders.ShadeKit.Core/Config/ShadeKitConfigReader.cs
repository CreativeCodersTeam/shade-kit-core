using System.Text.Json;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Config;

/// <summary>
/// Represents the result of reading <c>.shadekit/config.json</c>.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Config" /> and <see cref="Error" /> is set.
/// </remarks>
/// <param name="Config">The configuration that was read, or <see langword="null" /> if the file is invalid.</param>
/// <param name="Error">
/// The <see cref="ShadeKitCodes.ConfigInvalid" /> error, or <see langword="null" /> if the file is valid.
/// </param>
internal sealed record ConfigReadResult(ShadeKitConfig? Config, ShadeKitError? Error);

/// <summary>
/// Reads and validates <c>.shadekit/config.json</c>.
/// </summary>
/// <remarks>
/// The file is invalid if it is not valid UTF-8 or not valid JSON, if its value is not an object, if
/// <c>schemaVersion</c> is missing or is not the integer <c>1</c>, or if a known field has a wrong type: <c>defaultProfile</c>, <c>report</c>, and
/// <c>initializedWith</c> must be strings, <c>trackers</c> must be an object with string values,
/// <c>coverageThreshold</c> must be a number or <see langword="null" />, and <c>reviewSkill</c> and
/// <c>simplifySkill</c> must each be a string or <see langword="null" />. A missing field takes the value that
/// <c>init</c> writes (<see cref="ShadeKitConfig.CreateDefault" />); a <c>trackers</c> object without
/// <c>github.com</c> gets the default entry for <c>github.com</c>, a missing <c>initializedWith</c> becomes an empty
/// string, and a missing <c>reviewSkill</c> or <c>simplifySkill</c> becomes <see langword="null" />, so a file
/// written before either field existed stays valid. Any string is a valid <c>reviewSkill</c> or
/// <c>simplifySkill</c>, including an empty one. With several wrongly typed fields, the error names the first one in
/// the order in which <c>init</c> writes the fields (<c>defaultProfile</c>, <c>trackers</c>, <c>report</c>,
/// <c>coverageThreshold</c>, <c>initializedWith</c>, <c>reviewSkill</c>, <c>simplifySkill</c>), not the order in the
/// file. Unknown fields are ignored. Whether <c>defaultProfile</c> names a known profile is not checked
/// here.
/// </remarks>
internal static class ShadeKitConfigReader
{
    private const int SupportedSchemaVersion = 1;

    /// <summary>
    /// Reads <c>.shadekit/config.json</c> from the specified repository.
    /// </summary>
    /// <param name="files">The files of the repository whose configuration is read.</param>
    /// <returns>
    /// The configuration with the defaults for missing fields, or a <see cref="ShadeKitCodes.ConfigInvalid" /> error
    /// whose message names the file and the reason.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="files" /> is <see langword="null" />.</exception>
    /// <exception cref="FileOperationException">The file does not exist or cannot be read.</exception>
    public static ConfigReadResult Read(RepositoryFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);

        var content = files.ReadAllBytes(ShadeKitPaths.ConfigFile);

        // JsonDocument accepts invalid UTF-8 inside strings and fails only when a string is read.
        if (!System.Text.Unicode.Utf8.IsValid(content))
        {
            return Invalid("it is not valid UTF-8");
        }

        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(content);
        }
        catch (JsonException exception)
        {
            return Invalid($"it is not valid JSON ({exception.Message})");
        }

        using (document)
        {
            return Read(document.RootElement);
        }
    }

    private static ConfigReadResult Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return Invalid("its value is not a JSON object");
        }

        if (!root.TryGetProperty("schemaVersion", out var schemaVersion))
        {
            return Invalid("the field 'schemaVersion' is missing");
        }

        if (schemaVersion.ValueKind != JsonValueKind.Number
            || !schemaVersion.TryGetInt32(out var version)
            || version != SupportedSchemaVersion)
        {
            return Invalid($"the field 'schemaVersion' must be {SupportedSchemaVersion}");
        }

        var defaults = ShadeKitConfig.CreateDefault(string.Empty);
        var fields = new FieldReader(root);

        var config = new ShadeKitConfig(
            SchemaVersion: version,
            DefaultProfile: fields.ReadString("defaultProfile", defaults.DefaultProfile),
            Trackers: fields.ReadStringMap("trackers", defaults.Trackers),
            Report: fields.ReadString("report", defaults.Report),
            CoverageThreshold: fields.ReadNullableDecimal("coverageThreshold", defaults.CoverageThreshold),
            InitializedWith: fields.ReadString("initializedWith", defaults.InitializedWith),
            ReviewSkill: fields.ReadNullableString("reviewSkill", defaults.ReviewSkill),
            SimplifySkill: fields.ReadNullableString("simplifySkill", defaults.SimplifySkill));

        return fields.Problem is { } problem ? Invalid(problem) : new ConfigReadResult(config, Error: null);
    }

    private static ConfigReadResult Invalid(string reason)
    {
        return new ConfigReadResult(Config: null,
            new ShadeKitError(ShadeKitCodes.ConfigInvalid, $"{ShadeKitPaths.ConfigFile} is invalid: {reason}."));
    }

    /// <summary>
    /// Reads optional fields of one JSON object and records the first field that has a wrong type.
    /// </summary>
    /// <param name="root">The JSON object to read the fields from.</param>
    private sealed class FieldReader(JsonElement root)
    {
        /// <summary>
        /// Gets the reason why the first wrongly typed field is invalid.
        /// </summary>
        /// <value>The reason, or <see langword="null" /> if every field read so far is valid.</value>
        public string? Problem { get; private set; }

        /// <summary>
        /// Reads a string field.
        /// </summary>
        /// <param name="name">The name of the field.</param>
        /// <param name="defaultValue">The value to return if the field is missing.</param>
        /// <returns>
        /// The value of the field, <paramref name="defaultValue" /> if it is missing, or
        /// <paramref name="defaultValue" /> after recording a problem if it is not a string.
        /// </returns>
        public string ReadString(string name, string defaultValue)
        {
            if (!root.TryGetProperty(name, out var field))
            {
                return defaultValue;
            }

            if (field.ValueKind == JsonValueKind.String)
            {
                return field.GetString()!;
            }

            Record($"the field '{name}' must be a string");

            return defaultValue;
        }

        /// <summary>
        /// Reads a field that holds a string or <see langword="null" />.
        /// </summary>
        /// <remarks>
        /// Every string is accepted unchanged, including an empty string and one that holds only white space.
        /// </remarks>
        /// <param name="name">The name of the field.</param>
        /// <param name="defaultValue">The value to return if the field is missing.</param>
        /// <returns>
        /// The value of the field, <see langword="null" /> if the field holds <see langword="null" />,
        /// <paramref name="defaultValue" /> if it is missing, or <paramref name="defaultValue" /> after recording a
        /// problem if it is neither a string nor <see langword="null" />.
        /// </returns>
        public string? ReadNullableString(string name, string? defaultValue)
        {
            if (!root.TryGetProperty(name, out var field))
            {
                return defaultValue;
            }

            switch (field.ValueKind)
            {
                case JsonValueKind.Null:
                    return null;
                case JsonValueKind.String:
                    return field.GetString();
                default:
                    Record($"the field '{name}' must be a string or null");

                    return defaultValue;
            }
        }

        /// <summary>
        /// Reads a field that holds a number or <see langword="null" />.
        /// </summary>
        /// <param name="name">The name of the field.</param>
        /// <param name="defaultValue">The value to return if the field is missing.</param>
        /// <returns>
        /// The value of the field, <paramref name="defaultValue" /> if it is missing, or
        /// <paramref name="defaultValue" /> after recording a problem if it is neither a number that fits a
        /// <see cref="decimal" /> nor <see langword="null" />.
        /// </returns>
        public decimal? ReadNullableDecimal(string name, decimal? defaultValue)
        {
            if (!root.TryGetProperty(name, out var field))
            {
                return defaultValue;
            }

            switch (field.ValueKind)
            {
                case JsonValueKind.Null:
                    return null;
                case JsonValueKind.Number when field.TryGetDecimal(out var value):
                    return value;
                default:
                    Record($"the field '{name}' must be a number or null");

                    return defaultValue;
            }
        }

        /// <summary>
        /// Reads a field that holds an object with string values.
        /// </summary>
        /// <param name="name">The name of the field.</param>
        /// <param name="defaults">The entries that apply where the object has no entry of the same name.</param>
        /// <returns>
        /// <paramref name="defaults" /> merged with the entries of the field, where the entries of the field win, or
        /// <paramref name="defaults" /> after recording a problem if the field is not an object with string values.
        /// </returns>
        public IReadOnlyDictionary<string, string> ReadStringMap(string name,
            IReadOnlyDictionary<string, string> defaults)
        {
            var trackers = new Dictionary<string, string>(defaults, StringComparer.Ordinal);

            if (!root.TryGetProperty(name, out var field))
            {
                return trackers;
            }

            if (field.ValueKind != JsonValueKind.Object)
            {
                Record($"the field '{name}' must be an object");

                return defaults;
            }

            foreach (var entry in field.EnumerateObject())
            {
                if (entry.Value.ValueKind != JsonValueKind.String)
                {
                    Record($"the value of '{name}.{entry.Name}' must be a string");

                    return defaults;
                }

                trackers[entry.Name] = entry.Value.GetString()!;
            }

            return trackers;
        }

        private void Record(string problem)
        {
            Problem ??= problem;
        }
    }
}
