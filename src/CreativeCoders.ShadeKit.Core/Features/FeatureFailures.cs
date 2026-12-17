using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Creates the errors that several <c>feature</c> commands report in the same way.
/// </summary>
internal static class FeatureFailures
{
    /// <summary>
    /// Creates the error for a feature ID that does not match the ID pattern.
    /// </summary>
    /// <param name="id">The ID as given on the command line.</param>
    /// <returns>A <see cref="ShadeKitCodes.UsageError" /> error whose message names the ID and the pattern.</returns>
    public static ShadeKitError InvalidId(string id)
    {
        return new ShadeKitError(ShadeKitCodes.UsageError,
            $"The feature ID '{id}' is not valid: use lower-case letters a-z and digits 0-9 in words separated " +
            "by single hyphens.");
    }

    /// <summary>
    /// Creates the error for a feature that has no folder.
    /// </summary>
    /// <param name="id">The ID of the feature.</param>
    /// <returns>A <see cref="ShadeKitCodes.FeatureNotFound" /> error whose message names the missing folder.</returns>
    /// <exception cref="ArgumentException"><paramref name="id" /> does not match the ID pattern.</exception>
    public static ShadeKitError NotFound(string id)
    {
        return new ShadeKitError(ShadeKitCodes.FeatureNotFound,
            $"The feature '{id}' does not exist in {FeaturePaths.FeatureDirectory(id)}.");
    }

    /// <summary>
    /// Creates the message for a feature whose folder does not hold a valid <c>feature.json</c>.
    /// </summary>
    /// <param name="id">The ID of the feature.</param>
    /// <returns>The message, which names the feature and its folder.</returns>
    /// <remarks>The commands report it with different codes, so this method creates only the message.</remarks>
    /// <exception cref="ArgumentException"><paramref name="id" /> does not match the ID pattern.</exception>
    public static string InvalidFeatureMessage(string id)
    {
        return $"The feature '{id}' is not a valid feature: {FeaturePaths.FeatureDirectory(id)} does not hold a " +
               "valid feature.json.";
    }

    /// <summary>
    /// Runs the specified command and turns its IO and git-start failures into error envelopes without warnings.
    /// </summary>
    /// <typeparam name="TData">The type of the command-specific result data.</typeparam>
    /// <param name="repository">The repository the command works on; a git failure names its root.</param>
    /// <param name="command">The command to run.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <paramref name="command" />, an <see cref="ShadeKitCodes.IoError" /> error for a
    /// <see cref="FileOperationException" />, or a <see cref="ShadeKitCodes.GitNotFound" /> error for a
    /// <see cref="GitNotFoundException" />.
    /// </returns>
    public static async Task<Envelope<TData>> MapAsync<TData>(InitializedRepository repository,
        Func<Task<Envelope<TData>>> command)
        where TData : class
    {
        try
        {
            return await command().ConfigureAwait(false);
        }
        catch (FileOperationException exception)
        {
            return Envelope<TData>.Failure(new ShadeKitError(ShadeKitCodes.IoError, exception.Message), []);
        }
        catch (GitNotFoundException)
        {
            return Envelope<TData>.Failure(new ShadeKitError(ShadeKitCodes.GitNotFound,
                $"The git executable cannot be found or started, so the current branch of '{repository.Root}' " +
                "cannot be read."), []);
        }
    }
}
