using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Output;

public class ShadeKitCodesTests
{
    [Theory]
    [Trait("Requirement", "IF-6")]
    [InlineData(ShadeKitCodes.NotAGitRepo, "not-a-git-repo", ShadeKitExitCodes.Failure, 1)]
    [InlineData(ShadeKitCodes.BareRepo, "bare-repo", ShadeKitExitCodes.Failure, 1)]
    [InlineData(ShadeKitCodes.InsideGitDir, "inside-git-dir", ShadeKitExitCodes.Failure, 1)]
    [InlineData(ShadeKitCodes.GitNotFound, "git-not-found", ShadeKitExitCodes.Failure, 1)]
    [InlineData(ShadeKitCodes.IoError, "io-error", ShadeKitExitCodes.Failure, 1)]
    [InlineData(ShadeKitCodes.UsageError, "usage-error", ShadeKitExitCodes.Usage, 2)]
    [InlineData(ShadeKitCodes.ManagedSectionMalformed, "managed-section-malformed", ShadeKitExitCodes.Success, 0)]
    public void Codes_CodeTable_MatchSpecifiedValues(string code, string expectedCode, int exitCode,
        int expectedExitCode)
    {
        // Arrange — the code table row is given by the theory data

        // Act — the constants are compile-time values; nothing to execute

        // Assert
        code.Should().Be(expectedCode);
        exitCode.Should().Be(expectedExitCode);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-commands:IF-5")]
    [InlineData(ShadeKitCodes.NotInitialized, "not-initialized", "error", 1)]
    [InlineData(ShadeKitCodes.ConfigInvalid, "config-invalid", "error", 1)]
    [InlineData(ShadeKitCodes.UnsupportedSource, "unsupported-source", "error", 1)]
    [InlineData(ShadeKitCodes.SourceFileNotFound, "source-file-not-found", "error", 1)]
    [InlineData(ShadeKitCodes.SourceInvalid, "source-invalid", "error", 1)]
    [InlineData(ShadeKitCodes.GhNotFound, "gh-not-found", "error", 1)]
    [InlineData(ShadeKitCodes.GhAuthRequired, "gh-auth-required", "error", 1)]
    [InlineData(ShadeKitCodes.IssueReadFailed, "issue-read-failed", "error", 1)]
    [InlineData(ShadeKitCodes.GitUserMissing, "git-user-missing", "error", 1)]
    [InlineData(ShadeKitCodes.FeatureExists, "feature-exists", "error", 1)]
    [InlineData(ShadeKitCodes.FeatureNotFound, "feature-not-found", "error", 1)]
    [InlineData(ShadeKitCodes.FeatureInvalid, "feature-invalid", "warning", 0)]
    [InlineData(ShadeKitCodes.FeatureInvalid, "feature-invalid", "error", 1)]
    [InlineData(ShadeKitCodes.NoCurrentFeature, "no-current-feature", "error", 1)]
    [InlineData(ShadeKitCodes.PointerInvalid, "pointer-invalid", "warning", 0)]
    [InlineData(ShadeKitCodes.StalePointer, "stale-pointer", "warning", 0)]
    [InlineData(ShadeKitCodes.BranchOverridesPointer, "branch-overrides-pointer", "warning", 0)]
    [InlineData(ShadeKitCodes.PointerNotSet, "pointer-not-set", "warning", 0)]
    public void Codes_FeatureCodeTable_MatchSpecifiedValues(string code, string expectedCode, string kind,
        int expectedExitCode)
    {
        // Arrange — a warning never becomes the error of the envelope, so the command ends without an error
        var error = kind == "error" ? new ShadeKitError(code, "message") : null;

        // Act
        var exitCode = ShadeKitExitCodes.For(error);

        // Assert
        code.Should().Be(expectedCode);
        exitCode.Should().Be(expectedExitCode);
    }

    [Theory]
    [Trait("Requirement", "cli-phase-commands:IF-5")]
    [InlineData(ShadeKitCodes.StepNotAllowed, "step-not-allowed", "error", 1)]
    [InlineData(ShadeKitCodes.PlanNotApproved, "plan-not-approved", "error", 1)]
    [InlineData(ShadeKitCodes.ArtifactMissing, "artifact-missing", "error", 1)]
    [InlineData(ShadeKitCodes.StepRequired, "step-required", "error", 1)]
    [InlineData(ShadeKitCodes.WrongPhase, "wrong-phase", "error", 1)]
    [InlineData(ShadeKitCodes.PhaseTransitionInvalid, "phase-transition-invalid", "error", 1)]
    [InlineData(ShadeKitCodes.PlanApprovalReset, "plan-approval-reset", "warning", 0)]
    [InlineData(ShadeKitCodes.GitUserMissing, "git-user-missing", "warning", 0)]
    [InlineData(ShadeKitCodes.FeatureInvalid, "feature-invalid", "error", 1)]
    [InlineData(ShadeKitCodes.NoCurrentFeature, "no-current-feature", "error", 1)]
    public void Codes_PhaseCodeTable_MatchSpecifiedValues(string code, string expectedCode, string kind,
        int expectedExitCode)
    {
        // Arrange — a warning never becomes the error of the envelope, so the command ends without an error
        var error = kind switch
        {
            "error" => new ShadeKitError(code, "message"),
            "warning" => null,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind must be error or warning.")
        };

        // Act
        var exitCode = ShadeKitExitCodes.For(error);

        // Assert
        code.Should().Be(expectedCode);
        exitCode.Should().Be(expectedExitCode);
    }

    [Theory]
    [Trait("Requirement", "cli-feature-drop:FR-6")]
    [Trait("Requirement", "cli-feature-drop:FR-10")]
    [InlineData(ShadeKitCodes.ConfirmationRequired, "confirmation-required", true, 1)]
    [InlineData(ShadeKitCodes.CurrentFeatureDropped, "current-feature-dropped", false, 0)]
    public void Codes_FeatureDropCodeTable_MatchSpecifiedValues(string code, string expectedCode, bool isError,
        int expectedExitCode)
    {
        // Arrange — a warning never becomes the error of the envelope, so the command ends without an error
        var error = isError ? new ShadeKitError(code, "message") : null;

        // Act
        var exitCode = ShadeKitExitCodes.For(error);

        // Assert
        code.Should().Be(expectedCode);
        exitCode.Should().Be(expectedExitCode);
    }

    [Theory]
    [Trait("Requirement", "cli-skill-install:FR-12")]
    [Trait("Requirement", "cli-skill-install:FR-18")]
    [Trait("Requirement", "cli-skill-install:FR-24")]
    [InlineData(ShadeKitCodes.SkillConflict, "skill-conflict", ShadeKitCodes.SkillConflict, 1)]
    [InlineData(ShadeKitCodes.ManifestInvalid, "manifest-invalid", ShadeKitCodes.ManifestInvalid, 1)]
    [InlineData(ShadeKitCodes.SkillModified, "skill-modified", ShadeKitCodes.SkillConflict, 1)]
    [InlineData(ShadeKitCodes.SkillNotManaged, "skill-not-managed", ShadeKitCodes.SkillConflict, 1)]
    [InlineData(ShadeKitCodes.NothingInstalled, "nothing-installed", null, 0)]
    public void Codes_SkillInstallCodeTable_MatchSpecifiedValues(string code, string expectedCode,
        string? errorCodeOfEnvelope, int expectedExitCode)
    {
        // Arrange — skill-modified and skill-not-managed are warnings that always come with the error skill-conflict
        var error = errorCodeOfEnvelope is null ? null : new ShadeKitError(errorCodeOfEnvelope, "message");

        // Act
        var exitCode = ShadeKitExitCodes.For(error);

        // Assert
        code.Should().Be(expectedCode);
        exitCode.Should().Be(expectedExitCode);
    }
}
