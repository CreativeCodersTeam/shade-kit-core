namespace CreativeCoders.ShadeKit.Core.Output;

/// <summary>
/// Provides the kebab-case error and warning codes that commands report in the JSON envelope.
/// </summary>
/// <remarks>
/// Every error code except <see cref="UsageError" /> ends a command with <see cref="ShadeKitExitCodes.Failure" />;
/// <see cref="UsageError" /> ends it with <see cref="ShadeKitExitCodes.Usage" />
/// (see <see cref="ShadeKitExitCodes.For" />). The warning codes <see cref="ManagedSectionMalformed" />,
/// <see cref="PointerInvalid" />, <see cref="StalePointer" />, <see cref="BranchOverridesPointer" />,
/// <see cref="PointerNotSet" />, <see cref="PlanApprovalReset" />, and <see cref="CurrentFeatureDropped" /> do not
/// change the exit code.
/// <see cref="FeatureInvalid" /> is a warning in <c>feature list</c> and an error in <c>feature show</c>,
/// <c>status</c>, <c>step done</c>, <c>plan approve</c>, and <c>phase enter</c>. <see cref="GitUserMissing" /> is an
/// error in <c>feature new</c> and a warning in the writing commands <c>step done</c>, <c>plan approve</c>, and
/// <c>phase enter</c>.
/// </remarks>
public static class ShadeKitCodes
{
    /// <summary>
    /// The error code reported when the working directory is not inside a git working tree.
    /// </summary>
    public const string NotAGitRepo = "not-a-git-repo";

    /// <summary>
    /// The error code reported when the working directory belongs to a bare repository.
    /// </summary>
    public const string BareRepo = "bare-repo";

    /// <summary>
    /// The error code reported when the working directory is inside the <c>.git</c> directory.
    /// </summary>
    public const string InsideGitDir = "inside-git-dir";

    /// <summary>
    /// The error code reported when the git executable cannot be found or started.
    /// </summary>
    public const string GitNotFound = "git-not-found";

    /// <summary>
    /// The error code reported when a file or directory cannot be read or written.
    /// </summary>
    public const string IoError = "io-error";

    /// <summary>
    /// The error code reported when the command line is invalid.
    /// </summary>
    public const string UsageError = "usage-error";

    /// <summary>
    /// The warning code reported when the markers of a managed section are malformed.
    /// </summary>
    public const string ManagedSectionMalformed = "managed-section-malformed";

    /// <summary>
    /// The error code reported when the repository has no <c>.shadekit/</c> directory or no
    /// <c>.shadekit/config.json</c>.
    /// </summary>
    public const string NotInitialized = "not-initialized";

    /// <summary>
    /// The error code reported when <c>.shadekit/config.json</c> is not valid JSON or does not match the configuration
    /// schema.
    /// </summary>
    public const string ConfigInvalid = "config-invalid";

    /// <summary>
    /// The error code reported when a feature source is a URL that is not a GitHub issue URL.
    /// </summary>
    public const string UnsupportedSource = "unsupported-source";

    /// <summary>
    /// The error code reported when the file named as feature source does not exist.
    /// </summary>
    public const string SourceFileNotFound = "source-file-not-found";

    /// <summary>
    /// The error code reported when a feature source is a directory or a file that cannot be used as request.
    /// </summary>
    public const string SourceInvalid = "source-invalid";

    /// <summary>
    /// The error code reported when the <c>gh</c> executable cannot be found or started.
    /// </summary>
    public const string GhNotFound = "gh-not-found";

    /// <summary>
    /// The error code reported when <c>gh</c> is not authenticated for <c>github.com</c>.
    /// </summary>
    public const string GhAuthRequired = "gh-auth-required";

    /// <summary>
    /// The error code reported when <c>gh</c> cannot read the GitHub issue.
    /// </summary>
    public const string IssueReadFailed = "issue-read-failed";

    /// <summary>
    /// The code reported when git <c>user.name</c> or <c>user.email</c> is not set for the repository: an error in
    /// <c>feature new</c>, a warning in the writing commands.
    /// </summary>
    public const string GitUserMissing = "git-user-missing";

    /// <summary>
    /// The error code reported when a feature for the same source already exists.
    /// </summary>
    public const string FeatureExists = "feature-exists";

    /// <summary>
    /// The error code reported when no feature with the given ID exists.
    /// </summary>
    public const string FeatureNotFound = "feature-not-found";

    /// <summary>
    /// The code reported for a feature folder whose <c>feature.json</c> is missing or invalid: a warning in
    /// <c>feature list</c>, an error in <c>feature show</c> and in the workflow commands.
    /// </summary>
    public const string FeatureInvalid = "feature-invalid";

    /// <summary>
    /// The error code reported when a command needs the current feature and there is none.
    /// </summary>
    public const string NoCurrentFeature = "no-current-feature";

    /// <summary>
    /// The warning code reported when the current-feature pointer cannot be read or is invalid.
    /// </summary>
    public const string PointerInvalid = "pointer-invalid";

    /// <summary>
    /// The warning code reported when the current-feature pointer names a feature that does not exist.
    /// </summary>
    public const string StalePointer = "stale-pointer";

    /// <summary>
    /// The warning code reported when the current branch determines the current feature instead of the pointer.
    /// </summary>
    public const string BranchOverridesPointer = "branch-overrides-pointer";

    /// <summary>
    /// The warning code reported when <c>feature new</c> created the feature but could not write the pointer.
    /// </summary>
    public const string PointerNotSet = "pointer-not-set";

    /// <summary>
    /// The error code reported when a step is not a step of the current phase in the profile of the feature.
    /// </summary>
    public const string StepNotAllowed = "step-not-allowed";

    /// <summary>
    /// The error code reported when a step needs an approved development plan and the plan is not approved.
    /// </summary>
    public const string PlanNotApproved = "plan-not-approved";

    /// <summary>
    /// The error code reported when the artifact of a step is not present in the feature folder.
    /// </summary>
    public const string ArtifactMissing = "artifact-missing";

    /// <summary>
    /// The error code reported when a command needs a completed step that is not completed.
    /// </summary>
    public const string StepRequired = "step-required";

    /// <summary>
    /// The error code reported when a command is called in a phase that does not allow it.
    /// </summary>
    public const string WrongPhase = "wrong-phase";

    /// <summary>
    /// The error code reported when the requested phase is not the next phase of the current one.
    /// </summary>
    public const string PhaseTransitionInvalid = "phase-transition-invalid";

    /// <summary>
    /// The warning code reported when recording the development plan again reset the plan approval.
    /// </summary>
    public const string PlanApprovalReset = "plan-approval-reset";

    /// <summary>
    /// The error code reported when a command that deletes files was not confirmed.
    /// </summary>
    public const string ConfirmationRequired = "confirmation-required";

    /// <summary>
    /// The warning code reported when <c>feature drop</c> deleted the feature that was the current feature.
    /// </summary>
    public const string CurrentFeatureDropped = "current-feature-dropped";
}
