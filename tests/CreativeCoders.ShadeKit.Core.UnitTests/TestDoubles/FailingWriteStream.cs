using System.IO.Abstractions;

namespace CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

/// <summary>
/// Represents a file stream that writes part of the content to the stream it wraps and then fails, like a disk that
/// becomes full during a write.
/// </summary>
/// <remarks>
/// Every write passes the first half of its bytes to the wrapped stream, flushes it, and then throws an
/// <see cref="IOException" /> with <see cref="FaultyFileSystem.FailureMessage" />. Disposing the stream disposes the
/// wrapped stream.
/// </remarks>
/// <param name="inner">The stream that receives the partial content.</param>
internal sealed class FailingWriteStream(FileSystemStream inner) : FileSystemStream(inner, inner.Name, inner.IsAsync)
{
    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count)
    {
        Write(buffer.AsSpan(offset, count));
    }

    /// <inheritdoc />
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        base.Write(buffer[..(buffer.Length / 2)]);
        Flush();

        throw new IOException(FaultyFileSystem.FailureMessage);
    }
}
