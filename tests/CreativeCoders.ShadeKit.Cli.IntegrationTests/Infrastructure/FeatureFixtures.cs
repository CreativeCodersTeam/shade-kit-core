using System.Text;
using System.Text.Json.Nodes;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Sets up initialised repositories and writes feature folders and pointer files directly to the file system.
/// </summary>
/// <remarks>
/// The feature folders and pointer files are written without the <c>feature</c> services, so a test can set up any
/// state, including states the services never produce.
/// </remarks>
internal static class FeatureFixtures
{
    /// <summary>
    /// The <c>user.name</c> that <see cref="CreateInitializedRepositoryAsync" /> sets in the local git configuration.
    /// </summary>
    public const string UserName = "Jane Doe";

    /// <summary>
    /// The <c>user.email</c> that <see cref="CreateInitializedRepositoryAsync" /> sets in the local git configuration.
    /// </summary>
    public const string UserEmail = "jane@example.com";

    private const string FeaturesDirectory = ".shadekit/features";

    /// <summary>
    /// Creates a repository in a temporary directory, runs <c>init</c> in it, and sets a local git user.
    /// </summary>
    /// <remarks>
    /// The repository is on the unborn branch <c>main</c> and has no commits. The local git configuration has
    /// <see cref="UserName" /> and <see cref="UserEmail" />.
    /// </remarks>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the initialised repository, which
    /// the caller disposes.
    /// </returns>
    /// <exception cref="InvalidOperationException"><c>init</c> or git fails.</exception>
    public static async Task<TempGitRepository> CreateInitializedRepositoryAsync()
    {
        var repository = await TempGitRepository.CreateAsync().ConfigureAwait(false);

        try
        {
            var envelope = await InProcessInit.RunAsync(repository.Root).ConfigureAwait(false);

            if (!envelope.Ok)
            {
                throw new InvalidOperationException(
                    $"init failed with {envelope.Error?.Code}: {envelope.Error?.Message}");
            }

            await repository.RunGitAsync("config", "--local", "user.name", UserName).ConfigureAwait(false);
            await repository.RunGitAsync("config", "--local", "user.email", UserEmail).ConfigureAwait(false);

            return repository;
        }
        catch
        {
            repository.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Writes a valid feature folder with <c>feature.json</c> in the shape of a new feature and a <c>request.md</c>.
    /// </summary>
    /// <remarks>
    /// The title is <c>Title of &lt;id&gt;</c>, the source is a text source, the creator is <see cref="UserName" />
    /// &lt;<see cref="UserEmail" />&gt;, and <c>history</c> is empty. Existing files are replaced.
    /// </remarks>
    /// <param name="repository">The repository to write to.</param>
    /// <param name="id">The ID of the feature, which is also its folder name.</param>
    /// <param name="phase">The phase of the feature.</param>
    /// <param name="createdAt">The value of <c>createdAt</c>, written as it is.</param>
    /// <param name="profile">The value of <c>profile</c>, written as it is.</param>
    /// <param name="completedSteps">
    /// The values of <c>completedSteps</c>, written as they are and in this order, or <see langword="null" /> for an
    /// empty list.
    /// </param>
    /// <param name="planApproved">The value of <c>planApproved</c>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static async Task WriteFeatureAsync(TempGitRepository repository, string id, string phase = "new",
        string createdAt = "2026-11-29T14:15:00+01:00", string profile = "feature",
        IReadOnlyList<string>? completedSteps = null, bool planApproved = false)
    {
        ArgumentNullException.ThrowIfNull(repository);

        var document = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["id"] = id,
            ["title"] = $"Title of {id}",
            ["profile"] = profile,
            ["source"] = new JsonObject { ["kind"] = "text", ["value"] = null },
            ["createdAt"] = createdAt,
            ["createdBy"] = new JsonObject { ["name"] = UserName, ["email"] = UserEmail },
            ["phase"] = phase,
            ["completedSteps"] = new JsonArray((completedSteps ?? []).Select(step => (JsonNode?)step).ToArray()),
            ["planApproved"] = planApproved,
            ["history"] = new JsonArray()
        };

        var folder = $"{FeaturesDirectory}/{id}";
        Directory.CreateDirectory(repository.PathOf(folder));
        await repository.WriteAsync($"{folder}/request.md", $"Request of {id}\n").ConfigureAwait(false);
        await repository.WriteAsync($"{folder}/feature.json", ShadeKitJson.Serialize(document)).ConfigureAwait(false);
    }

    /// <summary>
    /// Writes the specified text as the pointer file <c>.shadekit/features/current-feature.json</c>.
    /// </summary>
    /// <param name="repository">The repository to write to.</param>
    /// <param name="content">The complete content of the pointer file, written as UTF-8 without BOM.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task WritePointerAsync(TempGitRepository repository, string content)
    {
        ArgumentNullException.ThrowIfNull(repository);

        Directory.CreateDirectory(repository.PathOf(FeaturesDirectory));

        return repository.WriteAsync($"{FeaturesDirectory}/current-feature.json",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(content));
    }
}
