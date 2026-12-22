using System.Reflection;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Provides the shipped skills from the embedded resources of the Core assembly.
/// </summary>
/// <remarks>
/// Every embedded resource whose name starts with <c>ShadeKit.Skills/</c> is a file of a skill. The rest of the name is
/// the name of the skill followed by the path of the file relative to the skill folder.
/// </remarks>
public sealed class EmbeddedSkillSource : ISkillSource
{
    // Must match the LogicalName prefix of the EmbeddedResource items in the project file.
    private const string ResourcePrefix = "ShadeKit.Skills/";

    private static readonly Assembly ResourceAssembly = typeof(EmbeddedSkillSource).Assembly;

    /// <inheritdoc />
    public IReadOnlyList<ShippedSkill> GetSkills()
    {
        var files = ResourceAssembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .Select(name => ToSkillFile(name, ReadResource(name)));

        return GroupBySkill(files);
    }

    internal static (string SkillName, SkillFile File) ToSkillFile(string resourceName, ReadOnlyMemory<byte> content)
    {
        // %(RecursiveDir) in the LogicalName uses '\' as separator on Windows.
        var path = resourceName[ResourcePrefix.Length..].Replace('\\', '/');
        var separatorIndex = path.IndexOf('/', StringComparison.Ordinal);

        return (path[..separatorIndex], new SkillFile(path[(separatorIndex + 1)..], content));
    }

    internal static IReadOnlyList<ShippedSkill> GroupBySkill(IEnumerable<(string SkillName, SkillFile File)> files)
    {
        return files
            .GroupBy(entry => entry.SkillName, entry => entry.File, StringComparer.Ordinal)
            .OrderBy(skill => skill.Key, StringComparer.Ordinal)
            .Select(skill => new ShippedSkill(skill.Key,
                skill.OrderBy(file => file.RelativePath, StringComparer.Ordinal).ToArray()))
            .ToArray();
    }

    private static byte[] ReadResource(string resourceName)
    {
        using var stream = ResourceAssembly.GetManifestResourceStream(resourceName)
                           ?? throw new InvalidOperationException(
                               $"The embedded skill resource '{resourceName}' cannot be read.");
        using var content = new MemoryStream();
        stream.CopyTo(content);

        return content.ToArray();
    }
}
