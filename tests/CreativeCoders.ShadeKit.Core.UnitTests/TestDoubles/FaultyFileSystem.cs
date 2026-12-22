using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using FakeItEasy;
using FakeItEasy.Core;

namespace CreativeCoders.ShadeKit.Core.UnitTests.TestDoubles;

/// <summary>
/// Creates file systems that fail on a chosen file write, file read, or content write and pass every other call
/// through to a <see cref="MockFileSystem" />.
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
    /// Creates a file system that throws an <see cref="IOException" /> on every file write to the specified path.
    /// </summary>
    /// <remarks>
    /// A write is a call of <see cref="IFile" /> as counted by <see cref="FailOnWrite" /> whose first argument is
    /// <paramref name="failingFullPath" />, compared ordinally. The failing write throws before it reaches
    /// <paramref name="inner" />, so it leaves no trace there; all other calls, including writes to other paths, are
    /// passed through to <paramref name="inner" />. The limitation of <see cref="FailOnWrite" /> for methods with a
    /// <see cref="ReadOnlySpan{T}" /> parameter applies here as well.
    /// </remarks>
    /// <param name="inner">The file system that receives every call that does not fail.</param>
    /// <param name="failingFullPath">The full path of the file whose writes fail.</param>
    /// <returns>A file system that wraps <paramref name="inner" /> and fails on every write to the path.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="inner" /> or <paramref name="failingFullPath" /> is <see langword="null" />.
    /// </exception>
    public static IFileSystem FailOnWriteTo(MockFileSystem inner, string failingFullPath)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(failingFullPath);

        var file = A.Fake<IFile>(options => options.Wrapping(inner.File));
        A.CallTo(file)
            .Where(call => IsWrite(call) && TargetsPath(call, failingFullPath),
                writer => writer.Write($"a call that writes file content to {failingFullPath}"))
            .Throws(_ => new IOException(FailureMessage));

        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(inner));
        A.CallTo(() => fileSystem.File).Returns(file);

        return fileSystem;
    }

    /// <summary>
    /// Creates a file system that throws an <see cref="IOException" /> on every file write to and every file read
    /// from the specified path.
    /// </summary>
    /// <remarks>
    /// A write is a call as counted by <see cref="FailOnWrite" />; a read is a call of <see cref="IFile" /> whose name
    /// starts with <c>Read</c> or <c>Open</c>. Both count only when their first argument is
    /// <paramref name="failingFullPath" />, compared ordinally. Calls that do not touch the content, such as
    /// <c>IFile.Exists</c>, and all calls for other paths are passed through to <paramref name="inner" />, so the file
    /// still exists but can be neither read nor written. The limitation of <see cref="FailOnWrite" /> for methods with
    /// a <see cref="ReadOnlySpan{T}" /> parameter applies here as well.
    /// </remarks>
    /// <param name="inner">The file system that receives every call that does not fail.</param>
    /// <param name="failingFullPath">The full path of the file whose reads and writes fail.</param>
    /// <returns>A file system that wraps <paramref name="inner" /> and fails on every read and write of the path.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="inner" /> or <paramref name="failingFullPath" /> is <see langword="null" />.
    /// </exception>
    public static IFileSystem FailOnReadAndWriteTo(MockFileSystem inner, string failingFullPath)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(failingFullPath);

        var file = A.Fake<IFile>(options => options.Wrapping(inner.File));
        A.CallTo(file)
            .Where(call => (IsWrite(call) || IsRead(call)) && TargetsPath(call, failingFullPath),
                writer => writer.Write($"a call that reads or writes file content of {failingFullPath}"))
            .Throws(_ => new IOException(FailureMessage));

        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(inner));
        A.CallTo(() => fileSystem.File).Returns(file);

        return fileSystem;
    }

    /// <summary>
    /// Creates a file system that throws an <see cref="IOException" /> on every file read from the specified path and
    /// passes every write to it through.
    /// </summary>
    /// <remarks>
    /// A read is a call of <see cref="IFile" /> whose name starts with <c>Read</c> or <c>Open</c> and that is not a
    /// write as counted by <see cref="FailOnWrite" />, so <c>OpenWrite</c> and <c>Open</c> for writing still succeed.
    /// It counts only when its first argument is <paramref name="failingFullPath" />, compared ordinally. Calls that do
    /// not touch the content, such as <c>IFile.Exists</c>, and all calls for other paths are passed through to
    /// <paramref name="inner" />, so the file can be written but not read back. The limitation of
    /// <see cref="FailOnWrite" /> for methods with a <see cref="ReadOnlySpan{T}" /> parameter applies here as well.
    /// </remarks>
    /// <param name="inner">The file system that receives every call that does not fail.</param>
    /// <param name="failingFullPath">The full path of the file whose reads fail.</param>
    /// <returns>A file system that wraps <paramref name="inner" /> and fails on every read of the path.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="inner" /> or <paramref name="failingFullPath" /> is <see langword="null" />.
    /// </exception>
    public static IFileSystem FailOnReadOf(MockFileSystem inner, string failingFullPath)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(failingFullPath);

        var file = A.Fake<IFile>(options => options.Wrapping(inner.File));
        A.CallTo(file)
            .Where(call => IsRead(call) && !IsWrite(call) && TargetsPath(call, failingFullPath),
                writer => writer.Write($"a call that reads file content of {failingFullPath}"))
            .Throws(_ => new IOException(FailureMessage));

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

    /// <summary>
    /// Creates a file system that throws an <see cref="IOException" /> on every call of <c>IFile.Move</c>.
    /// </summary>
    /// <remarks>
    /// The failing move does not reach <paramref name="inner" />; all other calls are passed through to it. The
    /// limitation of <see cref="FailOnWrite" /> for methods with a <see cref="ReadOnlySpan{T}" /> parameter applies
    /// here as well.
    /// </remarks>
    /// <param name="inner">The file system that receives every call that does not fail.</param>
    /// <returns>A file system that wraps <paramref name="inner" /> and fails on every move of a file.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inner" /> is <see langword="null" />.</exception>
    public static IFileSystem FailOnMove(MockFileSystem inner)
    {
        ArgumentNullException.ThrowIfNull(inner);

        var file = A.Fake<IFile>(options => options.Wrapping(inner.File));
        A.CallTo(file).Where(call => call.Method.Name == nameof(IFile.Move), writer => writer.Write("a move of a file"))
            .Throws(_ => new IOException(FailureMessage));

        var fileSystem = A.Fake<IFileSystem>(options => options.Wrapping(inner));
        A.CallTo(() => fileSystem.File).Returns(file);

        return fileSystem;
    }

    /// <summary>
    /// Creates a file system that opens every file normally but fails while content is written to it.
    /// </summary>
    /// <remarks>
    /// Does for every path what <see cref="FailOnContentWrite" /> does for one, for files whose names a test cannot
    /// know, such as temporary files.
    /// </remarks>
    /// <param name="inner">The file system that receives every call.</param>
    /// <returns>A file system that wraps <paramref name="inner" /> and fails on every content write.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inner" /> is <see langword="null" />.</exception>
    public static IFileSystem FailOnEveryContentWrite(MockFileSystem inner)
    {
        ArgumentNullException.ThrowIfNull(inner);

        var file = A.Fake<IFile>(options => options.Wrapping(inner.File));
        A.CallTo(() => file.Open(A<string>._, A<FileMode>._, A<FileAccess>._, A<FileShare>._))
            .ReturnsLazily((string path, FileMode mode, FileAccess access, FileShare share) =>
                new FailingWriteStream(inner.File.Open(path, mode, access, share)));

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

    private static bool IsRead(IFakeObjectCall call)
    {
        var name = call.Method.Name;

        return name.StartsWith("Read", StringComparison.Ordinal) || name.StartsWith("Open", StringComparison.Ordinal);
    }

    private static bool TargetsPath(IFakeObjectCall call, string fullPath)
    {
        return call.Arguments.Count > 0 && call.Arguments[0] is string path &&
               string.Equals(path, fullPath, StringComparison.Ordinal);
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
