using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CreativeCoders.ShadeKit.Core.Files;

namespace CreativeCoders.ShadeKit.Core.Skills;

/// <summary>
/// Computes the hash with which the manifest records the files of a skill.
/// </summary>
/// <remarks>
/// The hash is SHA-256 over the files in ordinal order of their relative paths. Each file contributes its path in
/// UTF-8, one zero byte, the length of its content as a 64-bit big-endian integer, and its content. Manifests of
/// earlier CLI versions hold hashes of this form, so a change here would make every installed skill look changed by
/// hand.
/// </remarks>
internal static partial class SkillHash
{
    private const string Prefix = "sha256:";

    /// <summary>
    /// Computes the hash of the specified files.
    /// </summary>
    /// <param name="files">The files of one skill, in any order.</param>
    /// <returns><c>sha256:</c> followed by 64 lowercase hexadecimal digits.</returns>
    public static string Compute(IEnumerable<SkillFile> files)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> length = stackalloc byte[sizeof(long)];

        foreach (var file in files.OrderBy(file => file.RelativePath, StringComparer.Ordinal))
        {
            BinaryPrimitives.WriteInt64BigEndian(length, file.Content.Length);

            hash.AppendData(Utf8.StrictWithoutBom.GetBytes(file.RelativePath));
            hash.AppendData([0]);
            hash.AppendData(length);
            hash.AppendData(file.Content.Span);
        }

        return Prefix + Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    /// <summary>
    /// Determines whether the specified value has the form of a hash.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="value" /> has the form that <see cref="Compute" /> returns;
    /// otherwise, <see langword="false" />.
    /// </returns>
    public static bool IsValid(string? value)
    {
        return value is not null && HashPattern().IsMatch(value);
    }

    [GeneratedRegex(@"^sha256:[0-9a-f]{64}\z", RegexOptions.CultureInvariant)]
    private static partial Regex HashPattern();
}
