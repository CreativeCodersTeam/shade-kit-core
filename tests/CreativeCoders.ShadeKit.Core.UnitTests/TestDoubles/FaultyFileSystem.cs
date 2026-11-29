using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using FakeItEasy;
using FakeItEasy.Core;

namespace CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

/// <summary>
/// Creates file systems that fail on a chosen file write or content write and pass every other call through to a
/// <see cref="MockFileSystem" />.
/// </summary>
internal static class FaultyFileSystem
{
    /// <summary>
    /// The message of the <see cref="IOException" /> that a faulty file system throws.
    /// </summary>
    public const string FailureMessage = "Simulated write failure.";

    /// <summary>
    /// The message of the <see cref="IOException" /> that a faulty file system throws on a delete.
    /// </summary>
    public const string DeleteFailureMessage = "Simulated delete failure.";

    /// <summary>
    /// Creates a file system that throws an <see cref="IOException" /> on the specified file write.
    /// </summary>
    /// <remarks>
    /// Every call of <see cref="IFile" /> that writes file content counts as one write, in call order: the
    /// <c>Write…</c> and <c>Append…</c> methods, <c>Create</c>, <c>OpenWrite</c>, and <c>Open</c> with a mode other
    /// than <see cref="FileMode.Open" /> or with write access. The failing write throws before it reaches
    /// <paramref name="inner" />, so it leaves no trace there; all other calls, including later writes, are passed
    /// through to <paramref name="inner" />.
    /// <para>
    /// The returned file system cannot serve methods with a <see cref="ReadOnlySpan{T}" /> parameter, such as
    /// <c>IFile.WriteAllBytes(string, ReadOnlySpan&lt;byte&gt;)</c>: the FakeItEasy proxy throws an
    /// <see cref="InvalidProgramException" /> for them. Use it only for code paths that do not call such methods.
    /// </para>
    /// </remarks>
    /// <param name="inner">The file system that receives every call that does not fail.</param>
    /// <param name="failingWriteNumber">The 1-based number of the write that fails.</param>
    /// <returns>A file system that wraps <paramref name="inner" /> and fails on write <paramref name="failingWriteNumber" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inner" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="failingWriteNumber" /> is less than 1.</exception>
    public static IFileSystem FailOnWrite(MockFileSystem inner, int failingWriteNumber)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentOutOfRangeException.ThrowIfLessThan(failingWriteNumber, 1);

        var writeNumber = 0;
        var file = A.Fake<IFile>(options => options.Wrapping(inner.File));
        A.CallTo(file)
            .Where(IsWrite, writer => writer.Write("a call that writes file content"))
            .Invokes(() =>
            {
                writeNumber++;
                if (writeNumber == failingWriteNumber)
                {
                    throw new IOException(FailureMessage);
                }
            })
            .CallsWrappedMethod();

        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(inner));
        A.CallTo(() => fileSystem.File).Returns(file);

        return fileSystem;
    }

    /// <summary>
    /// Creates a file system that opens the specified file normally but fails while its content is written.
    /// </summary>
    /// <remarks>
    /// <c>IFile.Open(string, FileMode, FileAccess, FileShare)</c> on <paramref name="failingFullPath" /> is passed
    /// through to <paramref name="inner" />, so the file is created there, and returns a <see cref="FailingWriteStream" />
    /// that writes the first half of the content and then throws an <see cref="IOException" /> with
    /// <see cref="FailureMessage" />. All other calls are passed through to <paramref name="inner" />.
    /// </remarks>
    /// <param name="inner">The file system that receives every call.</param>
    /// <param name="failingFullPath">The full path of the file whose content write fails.</param>
    /// <param name="deleteFails">
    /// <see langword="true" /> to make every <c>IFile.Delete</c> call throw an <see cref="IOException" /> with
    /// <see cref="DeleteFailureMessage" /> instead of reaching <paramref name="inner" />.
    /// </param>
    /// <returns>A file system that wraps <paramref name="inner" /> and fails on the content write.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="inner" /> or <paramref name="failingFullPath" /> is <see langword="null" />.
    /// </exception>
    public static IFileSystem FailOnContentWrite(MockFileSystem inner, string failingFullPath, bool deleteFails = false)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(failingFullPath);

        var file = A.Fake<IFile>(options => options.Wrapping(inner.File));
        A.CallTo(() => file.Open(failingFullPath, A<FileMode>._, A<FileAccess>._, A<FileShare>._))
            .ReturnsLazily((string path, FileMode mode, FileAccess access, FileShare share) =>
                new FailingWriteStream(inner.File.Open(path, mode, access, share)));
        if (deleteFails)
        {
            A.CallTo(() => file.Delete(A<string>._)).Throws(new IOException(DeleteFailureMessage));
        }

        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(inner));
        A.CallTo(() => fileSystem.File).Returns(file);

        return fileSystem;
    }

    private static bool IsWrite(IFakeObjectCall call)
    {
        var name = call.Method.Name;

        return name switch
        {
            nameof(IFile.Open) => OpensForWriting(call),
            nameof(IFile.Create) or nameof(IFile.OpenWrite) => true,
            _ => name.StartsWith("Write", StringComparison.Ordinal) ||
                 name.StartsWith("Append", StringComparison.Ordinal)
        };
    }

    private static bool OpensForWriting(IFakeObjectCall call)
    {
        if (call.Arguments.Count > 1 && call.Arguments[1] is FileStreamOptions options)
        {
            return options.Mode != FileMode.Open || options.Access.HasFlag(FileAccess.Write);
        }

        var mode = call.Arguments.Count > 1 && call.Arguments[1] is FileMode fileMode ? fileMode : FileMode.Open;
        var access = call.Arguments.Count > 2 && call.Arguments[2] is FileAccess fileAccess
            ? fileAccess
            : FileAccess.ReadWrite;

        return mode != FileMode.Open || access.HasFlag(FileAccess.Write);
    }
}
