using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Config;
using CreativeCoders.ShadeKit.Core.Features.Sources;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.GitHub;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Creates a new feature from text, a file, or a GitHub issue.
/// </summary>
/// <remarks>
/// <para>
/// Every check runs before the first write, so a failed check leaves the file system unchanged: the repository is
/// located and must be initialised, <c>config.json</c> must be valid, the source must be usable, <c>--title</c> must
/// not be empty, the profile must be <c>feature</c> or <c>bugfix</c>, <c>--slug</c> must be a valid slug, the folder
/// of the new feature must not exist yet, and the git user must be set. Then the feature folder is created with
/// <c>request.md</c> and <c>feature.json</c>, the pointer file <c>.shadekit/features/current-feature.json</c> is set
/// to the new feature, and the current feature is resolved as <c>feature current</c> resolves it.
/// </para>
/// <para>
/// An IO failure while the feature folder is written gives <see cref="ShadeKitCodes.IoError" /> naming the path, and
/// the folder created in this run is removed, best effort. An IO failure while the pointer file is written does not
/// fail the run: the feature stays complete and the warning <see cref="ShadeKitCodes.PointerNotSet" /> names the
/// pointer file and the <c>feature set</c> call that repairs it. If the current branch names another feature than the
/// new one, that feature stays the current feature and the warning <see cref="ShadeKitCodes.BranchOverridesPointer" />
/// is added. An IO failure or a git executable that cannot be started while the current feature is resolved does not
/// fail the run either: whether the pointer file was written or not, the current feature is then reported as no
/// feature, resolved by nothing, because the failure may come from the branch as well as from the pointer. No further
/// warning is added; <c>feature current</c> reports the cause.
/// </para>
/// <para>
/// The profile is <see cref="FeatureNewRequest.Profile" /> if it is set; any other value than <c>feature</c> or
/// <c>bugfix</c> gives <see cref="ShadeKitCodes.UsageError" />. Otherwise it is <c>defaultProfile</c> of
/// <c>config.json</c>, and any other value gives <see cref="ShadeKitCodes.ConfigInvalid" />. Both comparisons are
/// case-sensitive. The slug is <see cref="FeatureNewRequest.Slug" /> if it is set, and it must match the feature ID
/// pattern with at most 40 characters, otherwise <see cref="ShadeKitCodes.UsageError" />;
/// without it, the slug is derived from the title. An existing file or folder with the ID of the new feature gives
/// <see cref="ShadeKitCodes.FeatureExists" />, and a git user without <c>user.name</c> or <c>user.email</c> gives
/// <see cref="ShadeKitCodes.GitUserMissing" />; the folder is checked before the git user.
/// </para>
/// <para>
/// A GitHub issue source is read through the issue reader before the title is resolved, so it is read before any
/// write; an error of the reader (<see cref="ShadeKitCodes.GhNotFound" />, <see cref="ShadeKitCodes.GhAuthRequired" />,
/// or <see cref="ShadeKitCodes.IssueReadFailed" />) is returned as it is. For an issue, the title is the issue title,
/// <c>request.md</c> is rendered from the issue and its comments, <c>source.value</c> is the canonical issue URL, and
/// the ID is <c>&lt;prefix&gt;-&lt;number&gt;-&lt;slug&gt;</c> with the prefix <c>trackers["github.com"]</c> of
/// <c>config.json</c>. An ID that does not match the ID pattern because of that prefix gives
/// <see cref="ShadeKitCodes.ConfigInvalid" />. Besides an existing folder, a valid feature whose source is an issue with
/// the same canonical URL, compared case-insensitively, gives <see cref="ShadeKitCodes.FeatureExists" /> naming that
/// feature, whatever its slug; folders that are not valid features are ignored in this check.
/// </para>
/// <para>
/// Before the feature folder is written, an <see cref="IOException" /> or <see cref="UnauthorizedAccessException" />
/// while reading or writing below the repository root gives the error <see cref="ShadeKitCodes.IoError" />, and a git
/// executable that cannot be started gives <see cref="ShadeKitCodes.GitNotFound" />.
/// </para>
/// </remarks>
/// <param name="git">The git client used to locate the repository and to read the git user and the current branch.</param>
/// <param name="fileSystem">The file system that holds the repository and file sources.</param>
/// <param name="issueReader">The reader for GitHub issue sources.</param>
/// <param name="timeProvider">The clock whose local time gives the ID and <c>createdAt</c> of the feature.</param>
public sealed class FeatureNewService(
    IGitClient git,
    IFileSystem fileSystem,
    IGitHubIssueReader issueReader,
    TimeProvider timeProvider)
{
    private const string BranchPrefix = "feature/";

    private const string GitHubHost = "github.com";

    private static readonly string IssueKind = ShadeKitJson.ToOutputName(FeatureSourceKind.Issue);

    private static readonly string[] KnownProfiles = ["feature", "bugfix"];

    private static readonly string KnownProfilesText =
        string.Join(" or ", KnownProfiles.Select(profile => $"'{profile}'"));

    private readonly InitializedRepositoryLocator _locator = new InitializedRepositoryLocator(git, fileSystem);

    private readonly CurrentFeatureResolver _resolver = new CurrentFeatureResolver(git);

    /// <summary>
    /// Runs <c>feature new</c> with the specified request.
    /// </summary>
    /// <param name="request">The input of <c>feature new</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the envelope of
    /// <c>feature new</c>: on success the new feature and the current feature after the run (no feature if it cannot
    /// be resolved because of an IO failure or a missing git executable), with the warnings
    /// <see cref="ShadeKitCodes.PointerNotSet" />, <see cref="ShadeKitCodes.PointerInvalid" />,
    /// <see cref="ShadeKitCodes.StalePointer" />, and <see cref="ShadeKitCodes.BranchOverridesPointer" /> in this order,
    /// where they apply; otherwise, no data and the error of the failed check, or an
    /// <see cref="ShadeKitCodes.IoError" /> or <see cref="ShadeKitCodes.GitNotFound" /> error that occurred before the
    /// feature folder was written.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request" /> or its <see cref="FeatureNewRequest.StartDirectory" /> is <see langword="null" />.
    /// </exception>
    public async Task<Envelope<FeatureNewData>> CreateAsync(FeatureNewRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.StartDirectory);

        var location = await _locator.LocateAsync(request.StartDirectory, cancellationToken).ConfigureAwait(false);

        if (location.Repository is not { } repository)
        {
            // InitializedRepositoryResult carries an error whenever it has no repository.
            return Failure(location.Error!);
        }

        try
        {
            return await CreateAsync(repository, request, cancellationToken).ConfigureAwait(false);
        }
        catch (FileOperationException exception)
        {
            return Failure(new ShadeKitError(ShadeKitCodes.IoError, exception.Message));
        }
        catch (GitNotFoundException)
        {
            return Failure(new ShadeKitError(ShadeKitCodes.GitNotFound,
                $"The git executable cannot be found or started, so 'feature new' cannot run in '{repository.Root}'."));
        }
    }

    private async Task<Envelope<FeatureNewData>> CreateAsync(InitializedRepository repository,
        FeatureNewRequest request, CancellationToken cancellationToken)
    {
        var config = ShadeKitConfigReader.Read(repository.Files);

        if (config.Config is not { } settings)
        {
            // ConfigReadResult carries an error whenever it has no configuration.
            return Failure(config.Error!);
        }

        var (source, sourceError) = await ReadSourceAsync(request, cancellationToken).ConfigureAwait(false);

        if (source is null)
        {
            return Failure(sourceError!);
        }

        var (title, titleError) = ResolveTitle(request.Title, source);

        if (title is null)
        {
            return Failure(titleError!);
        }

        var (profile, profileError) = ResolveProfile(request.Profile, settings.DefaultProfile);

        if (profile is null)
        {
            return Failure(profileError!);
        }

        var (slug, slugError) = ResolveSlug(request.Slug, title);

        if (slug is null)
        {
            return Failure(slugError!);
        }

        var now = timeProvider.GetLocalNow();
        var (id, idError) = ComposeId(source, settings, now, slug);

        if (id is null)
        {
            return Failure(idError!);
        }

        var store = new FeatureStore(repository.Files);

        if (FindDuplicate(store, id, source.IssueUrl) is { } duplicateError)
        {
            return Failure(duplicateError);
        }

        var (creator, userError) = await ReadCreatorAsync(repository, cancellationToken).ConfigureAwait(false);

        if (creator is null)
        {
            return Failure(userError!);
        }

        var document = FeatureDocument.CreateNew(id, title, profile, source.Kind, source.Value, now, creator);

        return await WriteFeatureAsync(repository, store, document, source, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Envelope<FeatureNewData>> WriteFeatureAsync(InitializedRepository repository,
        FeatureStore store, FeatureDocument document, PreparedSource source, CancellationToken cancellationToken)
    {
        var id = document.Id;

        // A FileOperationException of Create becomes io-error in CreateAsync; Create has removed its folder by then.
        var files = store.Create(document, source.Request);

        // From here on the feature is complete (spec FR-22), so no exception may turn the run into a failure.
        var pointerWarning = TrySetPointer(repository.Files, id);
        var (current, currentWarnings) =
            await ResolveCurrentAsync(repository, store, id, cancellationToken).ConfigureAwait(false);
        var data = new FeatureNewData(id, document.Title, document.Profile, source.Kind,
            FeaturePaths.FeatureDirectory(id), files, BranchPrefix + id, current);

        List<ShadeKitWarning> warnings = pointerWarning is null ? [] : [pointerWarning];
        warnings.AddRange(currentWarnings);

        return Envelope<FeatureNewData>.Success(data, warnings);
    }

    private async Task<(CurrentFeatureRef Current, IReadOnlyList<ShadeKitWarning> Warnings)> ResolveCurrentAsync(
        InitializedRepository repository, FeatureStore store, string id, CancellationToken cancellationToken)
    {
        try
        {
            var resolution = await _resolver.ResolveAsync(repository, store, cancellationToken).ConfigureAwait(false);
            List<ShadeKitWarning> warnings = [.. resolution.Warnings];

            if (BranchOverridesPointer(resolution.BranchFeatureId, id) is { } branchWarning)
            {
                warnings.Add(branchWarning);
            }

            return (new CurrentFeatureRef(resolution.Feature?.Id, resolution.ResolvedBy), warnings);
        }
        catch (Exception exception) when (exception is FileOperationException or GitNotFoundException)
        {
            // The feature is complete, so the run still succeeds (spec FR-51). The failure may come from the branch
            // side as well as from the pointer, so no resolution is claimed that was not made: the current feature is
            // unknown, and 'feature current' reports the cause. A failed pointer write already carries pointer-not-set.
            return (new CurrentFeatureRef(Id: null, ResolvedBy.None), []);
        }
    }

    private static ShadeKitWarning? TrySetPointer(RepositoryFiles files, string id)
    {
        try
        {
            CurrentFeaturePointer.Write(files, id);

            return null;
        }
        catch (FileOperationException exception)
        {
            // The feature is complete; feature set can write the pointer later (spec FR-51, decision R-2).
            var reason = exception.InnerException?.Message ?? exception.Message;

            return new ShadeKitWarning(ShadeKitCodes.PointerNotSet,
                $"The feature '{id}' was created, but {FeaturePaths.PointerFile} could not be written ({reason}); " +
                $"run 'feature set {id}' to make it the current feature.");
        }
    }

    private static ShadeKitWarning? BranchOverridesPointer(string? branchFeatureId, string id)
    {
        if (branchFeatureId is null || string.Equals(branchFeatureId, id, StringComparison.Ordinal))
        {
            return null;
        }

        return new ShadeKitWarning(ShadeKitCodes.BranchOverridesPointer,
            $"The current branch names the feature '{branchFeatureId}', which stays the current feature instead of " +
            $"the new feature '{id}'; switch to the branch '{BranchPrefix}{id}' to work on the new feature.");
    }

    private async Task<(PreparedSource? Source, ShadeKitError? Error)> ReadSourceAsync(FeatureNewRequest request,
        CancellationToken cancellationToken)
    {
        var detection = SourceDetector.Detect(request.Source, fileSystem, request.StartDirectory);

        switch (detection.Kind)
        {
            case FeatureSourceKind.Text:
                return (new PreparedSource(FeatureSourceKind.Text, Value: null, RequestContent.FromText(request.Source),
                    FeatureTitles.FromText(request.Source), IssueUrl: null), null);

            case FeatureSourceKind.File:
                return ReadFileSource(request.Source, detection.FilePath!);

            case FeatureSourceKind.Issue:
                return await ReadIssueSourceAsync(detection.IssueUrl!, cancellationToken).ConfigureAwait(false);

            default:
                // SourceDetection carries an error whenever it has no kind.
                return (null, detection.Error!);
        }
    }

    private (PreparedSource? Source, ShadeKitError? Error) ReadFileSource(string givenPath, string fullPath)
    {
        var file = FileSourceReader.Read(fileSystem, fullPath);

        if (file.Content is not { } content)
        {
            // FileSourceResult carries an error whenever it has no content.
            return (null, file.Error!);
        }

        return (new PreparedSource(FeatureSourceKind.File, givenPath, content,
            FeatureTitles.FromFile(file.Text!, fullPath), IssueUrl: null), null);
    }

    private async Task<(PreparedSource? Source, ShadeKitError? Error)> ReadIssueSourceAsync(GitHubIssueUrl url,
        CancellationToken cancellationToken)
    {
        var result = await issueReader.ReadAsync(url, cancellationToken).ConfigureAwait(false);

        if (result.Issue is not { } issue)
        {
            // IssueReadResult carries an error whenever it has no issue.
            return (null, result.Error!);
        }

        return (new PreparedSource(FeatureSourceKind.Issue, url.Canonical, IssueRequestRenderer.Render(issue, url),
            FeatureTitles.Limit(issue.Title), url), null);
    }

    private static (string? Title, ShadeKitError? Error) ResolveTitle(string? titleOption, PreparedSource source)
    {
        if (titleOption is null)
        {
            return (source.DerivedTitle, null);
        }

        var title = titleOption.Trim();

        return title.Length == 0
            ? (null, new ShadeKitError(ShadeKitCodes.UsageError, "--title must not be empty or white space."))
            : (FeatureTitles.Limit(title), null);
    }

    private static (string? Profile, ShadeKitError? Error) ResolveProfile(string? profileOption,
        string defaultProfile)
    {
        if (profileOption is not null)
        {
            return IsKnownProfile(profileOption)
                ? (profileOption, null)
                : (null, new ShadeKitError(ShadeKitCodes.UsageError,
                    $"--profile '{profileOption}' is not a profile; use {KnownProfilesText}."));
        }

        return IsKnownProfile(defaultProfile)
            ? (defaultProfile, null)
            : (null, new ShadeKitError(ShadeKitCodes.ConfigInvalid,
                $"{ShadeKitPaths.ConfigFile} is invalid: the field 'defaultProfile' is '{defaultProfile}', " +
                $"but it must be {KnownProfilesText}."));
    }

    private static bool IsKnownProfile(string profile)
    {
        return KnownProfiles.Contains(profile, StringComparer.Ordinal);
    }

    private static (string? Slug, ShadeKitError? Error) ResolveSlug(string? slugOption, string title)
    {
        if (slugOption is null)
        {
            return (Slugs.FromTitle(title), null);
        }

        return Slugs.IsValid(slugOption)
            ? (slugOption, null)
            : (null, new ShadeKitError(ShadeKitCodes.UsageError,
                $"--slug '{slugOption}' is not a valid slug: use lower-case letters a-z and digits 0-9 in words " +
                $"separated by single hyphens, with at most {Slugs.MaxLength} characters."));
    }

    private static (string? Id, ShadeKitError? Error) ComposeId(PreparedSource source, ShadeKitConfig config,
        DateTimeOffset now, string slug)
    {
        if (source.IssueUrl is not { } issueUrl)
        {
            return (FeatureIds.ForTimestamp(now, slug), null);
        }

        // The config reader merges a missing entry with the init default "gh"; an absent entry here fails the check.
        var prefix = config.Trackers.TryGetValue(GitHubHost, out var trackerPrefix) ? trackerPrefix : string.Empty;
        var id = FeatureIds.ForIssue(prefix, issueUrl.Number, slug);

        // The prefix is only type-checked by the config reader, so the composed ID is checked before it becomes a path.
        return FeatureIds.IsValid(id)
            ? (id, null)
            : (null, new ShadeKitError(ShadeKitCodes.ConfigInvalid,
                $"{ShadeKitPaths.ConfigFile} is invalid: trackers[\"{GitHubHost}\"] is '{prefix}', which gives the " +
                $"feature ID '{id}'; the prefix must use lower-case letters a-z and digits 0-9 in words separated by " +
                "single hyphens."));
    }

    private static ShadeKitError? FindDuplicate(FeatureStore store, string id, GitHubIssueUrl? issueUrl)
    {
        if (store.FolderExists(id))
        {
            return new ShadeKitError(ShadeKitCodes.FeatureExists,
                $"The feature '{id}' already exists in {FeaturePaths.FeatureDirectory(id)}.");
        }

        if (issueUrl is null)
        {
            return null;
        }

        var canonicalUrl = issueUrl.Canonical;

        // Invalid features are ignored here; feature list reports them
        // (spec cli-feature-commands FR-18, decision P-11).
        var existing = store.List().Features.FirstOrDefault(feature => IsSameIssue(feature.Source, canonicalUrl));

        return existing is null
            ? null
            : new ShadeKitError(ShadeKitCodes.FeatureExists,
                $"The feature '{existing.Id}' already exists for the issue {canonicalUrl} in " +
                $"{FeaturePaths.FeatureDirectory(existing.Id)}.");
    }

    private static bool IsSameIssue(FeatureSourceRecord? source, string canonicalUrl)
    {
        return source is { Value: { } value }
            && string.Equals(source.Kind, IssueKind, StringComparison.Ordinal)
            && string.Equals(value, canonicalUrl, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<(FeatureActor? Creator, ShadeKitError? Error)> ReadCreatorAsync(
        InitializedRepository repository, CancellationToken cancellationToken)
    {
        var user = await git.GetUserAsync(repository.Root, cancellationToken).ConfigureAwait(false);

        if (user is { Name: { } name, Email: { } email })
        {
            return (new FeatureActor(name, email), null);
        }

        return (null, new ShadeKitError(ShadeKitCodes.GitUserMissing,
            $"The git user of '{repository.Root}' is incomplete: set user.name and user.email with " +
            "'git config user.name <name>' and 'git config user.email <email>'."));
    }

    private static Envelope<FeatureNewData> Failure(ShadeKitError error)
    {
        return Envelope<FeatureNewData>.Failure(error, []);
    }

    /// <summary>
    /// Represents a source that was read and checked and is ready to be written.
    /// </summary>
    /// <param name="Kind">The kind of the source.</param>
    /// <param name="Value">The <c>source.value</c> of <c>feature.json</c>.</param>
    /// <param name="Request">The complete content of <c>request.md</c>.</param>
    /// <param name="DerivedTitle">The title derived from the source, used when <c>--title</c> is not given.</param>
    /// <param name="IssueUrl">The URL of the issue for an issue source; otherwise, <see langword="null" />.</param>
    private sealed record PreparedSource(FeatureSourceKind Kind, string? Value, byte[] Request, string DerivedTitle,
        GitHubIssueUrl? IssueUrl);
}
