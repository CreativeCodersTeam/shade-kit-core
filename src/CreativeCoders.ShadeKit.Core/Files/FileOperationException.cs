namespace CreativeCoders.ShadeKit.Core.Files;

/// <summary>
/// Represents an IO failure of a file operation at one path below the repository root.
/// </summary>
/// <remarks>
/// The original <see cref="IOException" /> or <see cref="UnauthorizedAccessException" /> is available as
/// <see cref="Exception.InnerException" />. <see cref="Exception.Message" /> is the message of the original exception
/// followed by the relative path in parentheses.
/// </remarks>
internal sealed class FileOperationException : IOException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileOperationException" /> class for the specified path and cause.
    /// </summary>
    /// <param name="relativePath">The path of the failed file operation, relative to the repository root.</param>
    /// <param name="innerException">The exception that made the file operation fail.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="relativePath" /> or <paramref name="innerException" /> is <see langword="null" />.
    /// </exception>
    public FileOperationException(string relativePath, Exception innerException)
        : base($"{innerException?.Message} ({relativePath})", innerException)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        ArgumentNullException.ThrowIfNull(innerException);

        RelativePath = relativePath;
    }

    /// <summary>
    /// Gets the path of the failed file operation.
    /// </summary>
    /// <value>The path relative to the repository root, with <c>/</c> as separator.</value>
    public string RelativePath { get; }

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
