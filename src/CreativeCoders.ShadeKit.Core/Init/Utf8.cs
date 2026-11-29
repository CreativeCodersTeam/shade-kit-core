using System.Text;

namespace CreativeCoders.ShadeKit.Core.Init;

/// <summary>
/// Provides the UTF-8 encoding of the text files that SHADE Kit writes.
/// </summary>
internal static class Utf8
{
    /// <summary>
    /// UTF-8 without BOM that throws on invalid bytes instead of replacing them.
    /// </summary>
    /// <remarks>
    /// Strict decoding keeps bytes outside a managed section from being changed silently. The UTF-8 BOM itself is
    /// <see cref="Encoding.Preamble" /> of <see cref="Encoding.UTF8" />.
    /// </remarks>
    public static readonly UTF8Encoding WithoutBom =
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
}
