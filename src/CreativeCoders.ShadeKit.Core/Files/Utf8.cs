using System.Text;

namespace CreativeCoders.ShadeKit.Core.Files;

/// <summary>
/// Provides the UTF-8 encoding of the text files that SHADE Kit writes.
/// </summary>
internal static class Utf8
{
    /// <summary>
    /// Strict UTF-8 without BOM: decoding invalid bytes throws a <see cref="DecoderFallbackException" />, and encoding
    /// an unpaired surrogate throws an <see cref="EncoderFallbackException" />, instead of replacing them.
    /// </summary>
    /// <remarks>
    /// Strict decoding keeps bytes outside a managed section from being changed silently. The UTF-8 BOM itself is
    /// <see cref="Encoding.Preamble" /> of <see cref="Encoding.UTF8" />.
    /// </remarks>
    public static readonly UTF8Encoding StrictWithoutBom =
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
}
