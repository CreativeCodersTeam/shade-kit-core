using System.Diagnostics.CodeAnalysis;

namespace CreativeCoders.ShadeKit.Core.Processes;

/// <summary>
/// Represents the failure to find or start the executable of an external command.
/// </summary>
/// <remarks>
/// The exception that the operating system reported when starting the process, if any, is available as
/// <see cref="Exception.InnerException" />. Callers map it to the error of the tool they run, for example
/// <c>git-not-found</c> or <c>gh-not-found</c>.
/// </remarks>
[SuppressMessage("Major Code Smell", "S3871:Exception types should be \"public\"",
    Justification = "The exception never leaves Core: GitCliClient and GhCliIssueReader map it to their own errors.")]
internal sealed class ExecutableNotFoundException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExecutableNotFoundException" /> class.
    /// </summary>
    public ExecutableNotFoundException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ExecutableNotFoundException" /> class with the specified message.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    public ExecutableNotFoundException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ExecutableNotFoundException" /> class with the specified message
    /// and cause.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that made starting the executable fail.</param>
    public ExecutableNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
