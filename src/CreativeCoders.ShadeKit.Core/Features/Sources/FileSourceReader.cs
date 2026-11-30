using System.IO.Abstractions;
using System.Text;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features.Sources;

/// <summary>
/// Represents the result of reading a file source.
/// </summary>
/// <remarks>
/// Either <see cref="Content" /> and <see cref="Text" /> are set, or only <see cref="Error" /> is set.
/// </remarks>
/// <param name="Content">
/// The exact bytes of the file, including a UTF-8 BOM if the file has one; or <see langword="null" /> if reading
/// failed.
/// </param>
/// <param name="Text">
/// The content decoded as UTF-8, without a leading BOM; or <see langword="null" /> if reading failed.
/// </param>
/// <param name="Error">
/// The <see cref="ShadeKitCodes.SourceInvalid" /> or <see cref="ShadeKitCodes.IoError" /> error, or
/// <see langword="null" /> if the file was read.
/// </param>
internal sealed record FileSourceResult(byte[]? Content, string? Text, ShadeKitError? Error);

/// <summary>
/// Reads a file source and checks its size and encoding.
/// </summary>
internal static class FileSourceReader
{
    /// <summary>
    /// The maximum size of a file source in bytes (1 MiB).
    /// </summary>
    public const int MaxSize = 1024 * 1024;

    /// <summary>
    /// Reads the file at the specified path as a feature source.
    /// </summary>
    /// <param name="fileSystem">The file system that holds the file.</param>
    /// <param name="fullPath">The full path of the file. It may lie outside the repository.</param>
    /// <returns>
    /// The bytes and the decoded text of the file; a <see cref="ShadeKitCodes.SourceInvalid" /> error if the file is
    /// larger than <see cref="MaxSize" /> or is not valid UTF-8; or a <see cref="ShadeKitCodes.IoError" /> error if the
    /// file cannot be read. Both error messages name <paramref name="fullPath" />.
    /// </returns>
    /// <remarks>
    /// At most <see cref="MaxSize" /> + 1 bytes are read, so a larger file is never loaded completely. A UTF-8 BOM is
    /// valid UTF-8 and is kept in <see cref="FileSourceResult.Content" />.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="fileSystem" /> or <paramref name="fullPath" /> is <see langword="null" />.
    /// </exception>
    public static FileSourceResult Read(IFileSystem fileSystem, string fullPath)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(fullPath);

        byte[] content;

        try
        {
            content = ReadAtMostOneByteOverLimit(fileSystem, fullPath);
        }
        catch (Exception exception) when (FileOperationException.IsIoFailure(exception))
        {
            return Failure(ShadeKitCodes.IoError, $"The source file '{fullPath}' cannot be read: {exception.Message}");
        }

        if (content.Length > MaxSize)
        {
            return Failure(ShadeKitCodes.SourceInvalid,
                $"The source file '{fullPath}' is larger than {MaxSize} bytes (1 MiB).");
        }

        if (!TryDecode(content, out var text))
        {
            return Failure(ShadeKitCodes.SourceInvalid, $"The source file '{fullPath}' is not valid UTF-8.");
        }

        return new FileSourceResult(content, text, Error: null);
    }

    private static byte[] ReadAtMostOneByteOverLimit(IFileSystem fileSystem, string fullPath)
    {
        using var stream = fileSystem.File.OpenRead(fullPath);

        var buffer = new byte[MaxSize + 1];
        var length = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);

        return buffer[..length];
    }

    private static bool TryDecode(byte[] content, out string text)
    {
        ReadOnlySpan<byte> bytes = content;
        var preamble = Encoding.UTF8.Preamble;

        if (bytes.StartsWith(preamble))
        {
            bytes = bytes[preamble.Length..];
        }

        try
        {
            text = Utf8.StrictWithoutBom.GetString(bytes);

            return true;
        }
        catch (DecoderFallbackException)
        {
            text = string.Empty;

            return false;
        }
    }

    private static FileSourceResult Failure(string code, string message)
    {
        return new FileSourceResult(Content: null, Text: null, new ShadeKitError(code, message));
    }
}
