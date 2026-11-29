namespace CreativeCoders.ShadeKit.Core.Git;

/// <summary>
/// Represents the failure to find or start the git executable.
/// </summary>
/// <remarks>
/// The exception that the operating system reported when starting git, if any, is available as
/// <see cref="Exception.InnerException" />.
/// </remarks>
public sealed class GitNotFoundException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GitNotFoundException" /> class.
    /// </summary>
    public GitNotFoundException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GitNotFoundException" /> class with the specified message.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    public GitNotFoundException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GitNotFoundException" /> class with the specified message and
    /// cause.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that made starting git fail.</param>
    public GitNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
