namespace CreativeCoders.ShadeKit.Core.Files;

/// <summary>
/// Represents an IO failure of a file operation at one path.
/// </summary>
/// <remarks>
/// The original <see cref="IOException" /> or <see cref="UnauthorizedAccessException" /> is available as
/// <see cref="Exception.InnerException" />. <see cref="Exception.Message" /> is the message of the original exception
/// followed by the path in parentheses. The path is relative to the repository root for files of a repository, and the
/// full path for files below the user folder, which belong to no repository.
/// </remarks>
internal sealed class FileOperationException : IOException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileOperationException" /> class for the specified path and cause.
    /// </summary>
    /// <param name="path">
    /// The path of the failed file operation, relative to the repository root, or the full path for a file below the
    /// user folder.
    /// </param>
    /// <param name="innerException">The exception that made the file operation fail.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="path" /> or <paramref name="innerException" /> is <see langword="null" />.
    /// </exception>
    public FileOperationException(string path, Exception innerException)
        : base($"{innerException?.Message} ({path})", innerException)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(innerException);

        Path = path;
    }

    /// <summary>
    /// Gets the path of the failed file operation.
    /// </summary>
    /// <value>
    /// The path relative to the repository root, with <c>/</c> as separator, or the full path in the form of the
    /// operating system for a file below the user folder.
    /// </value>
    public string Path { get; }

    /// <summary>
    /// Determines whether the specified exception is an IO failure that a <see cref="FileOperationException" /> wraps.
    /// </summary>
    /// <param name="exception">The exception to check.</param>
    /// <returns>
    /// <see langword="true" /> if <paramref name="exception" /> is an <see cref="IOException" /> or an
    /// <see cref="UnauthorizedAccessException" />; otherwise, <see langword="false" />.
    /// </returns>
    public static bool IsIoFailure(Exception exception)
    {
        return exception is IOException or UnauthorizedAccessException;
    }
}
