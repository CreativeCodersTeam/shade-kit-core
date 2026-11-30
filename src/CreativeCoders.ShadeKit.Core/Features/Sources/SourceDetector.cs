using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.GitHub;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features.Sources;

/// <summary>
/// Represents the detected kind of a feature source.
/// </summary>
/// <remarks>
/// Either <see cref="Kind" /> is set, or only <see cref="Error" /> is set. <see cref="FilePath" /> is set only for
/// <see cref="FeatureSourceKind.File" />, and <see cref="IssueUrl" /> only for <see cref="FeatureSourceKind.Issue" />.
/// </remarks>
/// <param name="Kind">The kind of the source, or <see langword="null" /> if the source is not usable.</param>
/// <param name="FilePath">The full path of a file source; otherwise, <see langword="null" />.</param>
/// <param name="IssueUrl">The parsed URL of an issue source; otherwise, <see langword="null" />.</param>
/// <param name="Error">
/// The <see cref="ShadeKitCodes.UsageError" />, <see cref="ShadeKitCodes.UnsupportedSource" />,
/// <see cref="ShadeKitCodes.SourceInvalid" />, or <see cref="ShadeKitCodes.SourceFileNotFound" /> error, or
/// <see langword="null" /> if the source is usable.
/// </param>
internal sealed record SourceDetection(
    FeatureSourceKind? Kind,
    string? FilePath,
    GitHubIssueUrl? IssueUrl,
    ShadeKitError? Error);

/// <summary>
/// Detects whether a <c>--source</c> value is text, a file, or a GitHub issue URL.
/// </summary>
internal static class SourceDetector
{
    private static readonly string[] UrlSchemes = ["http://", "https://"];

    private static readonly string[] FileExtensions = [".md", ".txt"];

    /// <summary>
    /// Detects the kind of the specified source value.
    /// </summary>
    /// <param name="value">The <c>--source</c> value, exactly as given.</param>
    /// <param name="fileSystem">The file system in which file sources are looked up.</param>
    /// <param name="currentDirectory">The directory against which a relative file path is resolved.</param>
    /// <returns>
    /// The detected kind, or an error. A <see langword="null" />, empty, or white-space value is a
    /// <see cref="ShadeKitCodes.UsageError" />. Otherwise the first matching rule decides:
    /// <list type="number">
    /// <item>
    /// <description>
    /// A single-line value that starts with <c>http://</c> or <c>https://</c> (case-insensitive) is an
    /// <see cref="FeatureSourceKind.Issue" /> if <see cref="GitHubIssueUrl.TryParse" /> accepts it, and a
    /// <see cref="ShadeKitCodes.UnsupportedSource" /> error otherwise.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// A single-line value that names an existing file is a <see cref="FeatureSourceKind.File" />; one that names an
    /// existing directory is a <see cref="ShadeKitCodes.SourceInvalid" /> error.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// A single-line value without white space that ends in <c>.md</c> or <c>.txt</c> (case-insensitive) is a
    /// <see cref="ShadeKitCodes.SourceFileNotFound" /> error.
    /// </description>
    /// </item>
    /// <item>
    /// <description>Every other value is <see cref="FeatureSourceKind.Text" />.</description>
    /// </item>
    /// </list>
    /// </returns>
    /// <remarks>
    /// A value is single-line if it contains neither CR nor LF. The value is not trimmed. A value that is not a valid
    /// path names no file or directory.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="fileSystem" /> or <paramref name="currentDirectory" /> is <see langword="null" />.
    /// </exception>
    public static SourceDetection Detect(string value, IFileSystem fileSystem, string currentDirectory)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(currentDirectory);

        if (string.IsNullOrWhiteSpace(value))
        {
            return Failure(ShadeKitCodes.UsageError, "--source must not be empty or white space.");
        }

        if (!IsSingleLine(value))
        {
            return Detected(FeatureSourceKind.Text);
        }

        if (IsUrl(value))
        {
            return DetectIssueUrl(value);
        }

        var fullPath = TryGetFullPath(fileSystem, currentDirectory, value);

        if (fullPath is not null && fileSystem.File.Exists(fullPath))
        {
            return new SourceDetection(FeatureSourceKind.File, fullPath, IssueUrl: null, Error: null);
        }

        if (fullPath is not null && fileSystem.Directory.Exists(fullPath))
        {
            return Failure(ShadeKitCodes.SourceInvalid,
                $"The source '{value}' is a directory; give a file, a GitHub issue URL, or text.");
        }

        if (LooksLikeFileName(value))
        {
            return Failure(ShadeKitCodes.SourceFileNotFound, $"The source file '{value}' does not exist.");
        }

        return Detected(FeatureSourceKind.Text);
    }

    private static bool IsSingleLine(string value)
    {
        return !value.Contains('\n') && !value.Contains('\r');
    }

    private static bool IsUrl(string value)
    {
        return UrlSchemes.Any(scheme => value.StartsWith(scheme, StringComparison.OrdinalIgnoreCase));
    }

    private static SourceDetection DetectIssueUrl(string value)
    {
        return GitHubIssueUrl.TryParse(value, out var issueUrl)
            ? new SourceDetection(FeatureSourceKind.Issue, FilePath: null, issueUrl, Error: null)
            : Failure(ShadeKitCodes.UnsupportedSource,
                $"The source '{value}' is not supported: only issue URLs of the form " +
                "https://github.com/<owner>/<repo>/issues/<number> are.");
    }

    private static string? TryGetFullPath(IFileSystem fileSystem, string currentDirectory, string value)
    {
        try
        {
            return fileSystem.Path.GetFullPath(fileSystem.Path.Combine(currentDirectory, value));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException
                                              or PathTooLongException)
        {
            // The value contains characters a path cannot have, so it names no file or directory.
            return null;
        }
    }

    private static bool LooksLikeFileName(string value)
    {
        return !value.Any(char.IsWhiteSpace)
               && FileExtensions.Any(extension => value.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
    }

    private static SourceDetection Detected(FeatureSourceKind kind)
    {
        return new SourceDetection(kind, FilePath: null, IssueUrl: null, Error: null);
    }

    private static SourceDetection Failure(string code, string message)
    {
        return new SourceDetection(Kind: null, FilePath: null, IssueUrl: null, new ShadeKitError(code, message));
    }
}
