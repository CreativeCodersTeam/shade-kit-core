namespace CreativeCoders.ShadeKit.Core.Skills.Manifest;

/// <summary>
/// Represents the JSON value of the manifest file, before and after its rules are checked.
/// </summary>
/// <remarks>
/// A field that is missing or <see langword="null" /> in the file is <see langword="null" /> here. When
/// <see cref="FindProblem" /> finds nothing, no value in the document is <see langword="null" />.
/// </remarks>
/// <param name="SchemaVersion">The version of the format.</param>
/// <param name="Agents">The agents the skills were installed for.</param>
/// <param name="Skills">The entries per skill, by the name of the skill.</param>
internal sealed record SkillManifestDocument(
    int SchemaVersion,
    IReadOnlyList<string?>? Agents,
    IReadOnlyDictionary<string, IReadOnlyList<SkillManifestDocumentEntry?>?>? Skills)
{
    private const string SkillNamePrefix = "shade-kit-";

    // On Linux and macOS, .NET names only '/' and the null character as invalid.
    private static readonly char[] InvalidNameCharacters = [.. Path.GetInvalidFileNameChars(), '/', '\\'];

    /// <summary>
    /// Finds the first rule that the document breaks.
    /// </summary>
    /// <remarks>
    /// The schema version is not checked here.
    /// </remarks>
    /// <returns>
    /// The broken rule as part of a sentence, or <see langword="null" /> if the document keeps all rules.
    /// </returns>
    public string? FindProblem()
    {
        if (Agents is null)
        {
            return "the field 'agents' is missing";
        }

        if (FindUnknownAgent(Agents) is { } agentProblem)
        {
            return $"the field 'agents' {agentProblem}";
        }

        return Skills is null
            ? "the field 'skills' is missing"
            : Skills.Select(skill => FindSkillProblem(skill.Key, skill.Value)).FirstOrDefault(IsProblem);
    }

    private string? FindSkillProblem(string skillName, IReadOnlyList<SkillManifestDocumentEntry?>? entries)
    {
        if (!IsSkillName(skillName))
        {
            return $"the skill name '{skillName}' must be '{SkillNamePrefix}' followed by lower-case letters a-z, "
                   + "digits, and hyphens";
        }

        if (entries is null || entries.Contains(null))
        {
            return $"the entries of '{skillName}' must be objects in an array";
        }

        return entries.Select(entry => FindEntryProblem(skillName, entry!)).FirstOrDefault(IsProblem)
               ?? FindRepeatedDirectory(skillName, entries);
    }

    private string? FindEntryProblem(string skillName, SkillManifestDocumentEntry entry)
    {
        var problem = FindDirectoryProblem(skillName, entry.Directory)
                      ?? FindEntryAgentsProblem(entry.Agents)
                      ?? FindVersionProblem(entry.Version)
                      ?? FindHashProblem(entry.Hash)
                      ?? FindFilesProblem(entry.Files);

        return problem is null ? null : $"in an entry of '{skillName}', {problem}";
    }

    private static string? FindDirectoryProblem(string skillName, string? directory)
    {
        var isValid = directory is not null
                      && !directory.Contains('\0', StringComparison.Ordinal)
                      && Path.IsPathFullyQualified(directory)
                      && Path.GetFileName(directory) == skillName;

        return isValid ? null : $"the field 'directory' must be an absolute path that ends with '{skillName}'";
    }

    private static string? FindRepeatedDirectory(string skillName, IEnumerable<SkillManifestDocumentEntry?> entries)
    {
        var knownDirectories = new HashSet<string>(SkillPathComparer.Current);
        var repeated = entries.Select(entry => Path.GetFullPath(entry!.Directory!))
            .FirstOrDefault(directory => !knownDirectories.Add(directory));

        return repeated is null ? null : $"the entries of '{skillName}' name the directory '{repeated}' more than once";
    }

    private string? FindEntryAgentsProblem(IReadOnlyList<string?>? agents)
    {
        if (agents is null || agents.Count == 0)
        {
            return "the field 'agents' must name at least one agent";
        }

        if (FindUnknownAgent(agents) is { } problem)
        {
            return $"the field 'agents' {problem}";
        }

        return agents.FirstOrDefault(agent => !Agents!.Contains(agent, StringComparer.Ordinal)) is { } missing
            ? $"the field 'agents' names '{missing}', which the 'agents' of the manifest do not name"
            : null;
    }

    private static string? FindUnknownAgent(IReadOnlyList<string?> agents)
    {
        return agents.All(SkillAgents.IsKnown)
            ? null
            : $"names the unknown agent '{agents.First(agent => !SkillAgents.IsKnown(agent)) ?? "null"}'";
    }

    private static string? FindVersionProblem(string? version)
    {
        return string.IsNullOrEmpty(version) ? "the field 'version' must be a string that is not empty" : null;
    }

    private static string? FindHashProblem(string? hash)
    {
        return SkillHash.IsValid(hash)
            ? null
            : "the field 'hash' must be 'sha256:' and 64 lowercase hexadecimal digits";
    }

    private static string? FindFilesProblem(IReadOnlyList<string?>? files)
    {
        var isValid = files is { Count: > 0 }
                      && files.All(file => file is not null && file.Split('/').All(IsPlainName));

        return isValid ? null : "the field 'files' must name at least one file, each by a relative path with '/'";
    }

    // Without uppercase letters, two names never mean the same folder, also where paths ignore case.
    private static bool IsSkillName(string name)
    {
        return name.Length > SkillNamePrefix.Length
               && name.StartsWith(SkillNamePrefix, StringComparison.Ordinal)
               && name.All(character => character is >= 'a' and <= 'z' or >= '0' and <= '9' or '-');
    }

    private static bool IsPlainName(string name)
    {
        return name is not ("" or "." or "..") && name.IndexOfAny(InvalidNameCharacters) < 0;
    }

    private static bool IsProblem(string? problem)
    {
        return problem is not null;
    }
}

/// <summary>
/// Represents one entry of a skill in a <see cref="SkillManifestDocument" />.
/// </summary>
/// <param name="Directory">The absolute path of the skill folder.</param>
/// <param name="Agents">The agents the skill lies there for.</param>
/// <param name="Version">The version of the CLI that installed the skill.</param>
/// <param name="Hash">The hash of the written files.</param>
/// <param name="Files">The relative paths of the written files.</param>
internal sealed record SkillManifestDocumentEntry(
    string? Directory,
    IReadOnlyList<string?>? Agents,
    string? Version,
    string? Hash,
    IReadOnlyList<string?>? Files);
