using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Workflow;

public class WorkflowFailuresTests
{
    [Fact]
    [Trait("Requirement", "cli-phase-commands:FR-11")]
    public async Task MapAsync_FileOperationOrGitNotFound_ReturnsIoErrorOrGitNotFound()
    {
        // Arrange
        var fileFailure = new FileOperationException(".shadekit/features/a-1/feature.json",
            new IOException("Disk failure."));

        // Act
        var ioError = await WorkflowFailures.MapAsync<string>(() => throw fileFailure);
        var gitNotFound = await WorkflowFailures.MapAsync<string>(
            () => throw new GitNotFoundException("git cannot be started"));

        // Assert
        ioError.Ok.Should().BeFalse();
        ioError.Data.Should().BeNull();
        ioError.Warnings.Should().BeEmpty();
        ioError.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            "Disk failure. (.shadekit/features/a-1/feature.json)"));
        gitNotFound.Ok.Should().BeFalse();
        gitNotFound.Data.Should().BeNull();
        gitNotFound.Warnings.Should().BeEmpty();
        gitNotFound.Error.Should().Be(new ShadeKitError(ShadeKitCodes.GitNotFound,
            "The git executable cannot be found or started, so the command cannot read the current branch or the " +
            "git user."));
    }

    [Fact]
    public async Task MapAsync_AsyncCommandFailsAfterAwait_ReturnsIoErrorOrGitNotFound()
    {
        // Act
        var ioError = await WorkflowFailures.MapAsync<string>(async () =>
        {
            await Task.Yield();

            throw new FileOperationException(".shadekit/features/a-1/feature.json", new IOException("Disk failure."));
        });
        var gitNotFound = await WorkflowFailures.MapAsync<string>(async () =>
        {
            await Task.Yield();

            throw new GitNotFoundException("git cannot be started");
        });

        // Assert
        ioError.Error.Should().Be(new ShadeKitError(ShadeKitCodes.IoError,
            "Disk failure. (.shadekit/features/a-1/feature.json)"));
        gitNotFound.Error.Should().NotBeNull();
        gitNotFound.Error.Code.Should().Be(ShadeKitCodes.GitNotFound);
    }

    [Fact]
    public async Task MapAsync_CommandReturnsEnvelope_ReturnsItUnchanged()
    {
        // Arrange
        var warnings = new[] { new ShadeKitWarning(ShadeKitCodes.StalePointer, "The pointer is stale.") };
        var success = Envelope<string>.Success("data", warnings);
        var failure = Envelope<string>.Failure(new ShadeKitError(ShadeKitCodes.NoCurrentFeature, "None."), warnings);

        // Act
        var successResult = await WorkflowFailures.MapAsync(() => Task.FromResult(success));
        var failureResult = await WorkflowFailures.MapAsync(() => Task.FromResult(failure));

        // Assert
        successResult.Should().BeSameAs(success);
        failureResult.Should().BeSameAs(failure);
    }

    [Fact]
    public async Task MapAsync_OtherException_Propagates()
    {
        // Act
        var bug = () => WorkflowFailures.MapAsync<string>(() => throw new InvalidOperationException("Bug."));
        var plainIo = () => WorkflowFailures.MapAsync<string>(() => throw new IOException("Not wrapped."));
        var canceled = () => WorkflowFailures.MapAsync<string>(() => throw new OperationCanceledException());

        // Assert
        await bug.Should().ThrowAsync<InvalidOperationException>().WithMessage("Bug.");
        await plainIo.Should().ThrowExactlyAsync<IOException>().WithMessage("Not wrapped.");
        await canceled.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task MapAsync_NullCommand_ThrowsArgumentNullException()
    {
        // Act
        var act = () => WorkflowFailures.MapAsync<string>(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
