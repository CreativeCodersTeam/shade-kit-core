using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Workflow;
using Microsoft.Extensions.Time.Testing;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the workflow commands in the test process against the real file system and the real git.
/// </summary>
/// <remarks>
/// It uses the same <see cref="WorkflowService" /> and <see cref="StatusService" /> as the CLI, so tests that only
/// check what a workflow command does to <c>feature.json</c> and which envelope it returns run without starting a
/// <c>shade-kit</c> process. Tests of the command-line contract (exit codes, standard output, usage errors) start the
/// process with <see cref="ShadeKitProcess" /> instead. <see cref="WorkflowService" /> gets a <c>FakeTimeProvider</c>,
/// so the time of the <c>history</c> entries does not depend on the time of day or on the time zone of the machine.
/// </remarks>
internal static class InProcessWorkflow
{
    /// <summary>
    /// The UTC time of the clock that is used when no clock is given: 2026-12-02 10:00 local time.
    /// </summary>
    private static readonly DateTimeOffset DefaultUtcNow = new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// The local time zone of the clock that is used when no clock is given: UTC+01:00 without daylight saving time.
    /// </summary>
    private static readonly TimeZoneInfo DefaultTimeZone =
        TimeZoneInfo.CreateCustomTimeZone("ShadeKit+01:00", TimeSpan.FromHours(1), "UTC+01:00", "UTC+01:00");

    /// <summary>
    /// Runs <c>phase enter</c> with the specified request.
    /// </summary>
    /// <param name="request">The input of <c>phase enter</c>.</param>
    /// <param name="time">
    /// The clock to use, or <see langword="null" /> to use a clock that stands at 2026-12-02 10:00 in UTC+01:00.
    /// </param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<WorkflowStateData>> EnterPhaseAsync(PhaseEnterRequest request,
        FakeTimeProvider? time = null)
    {
        return CreateService(time).EnterPhaseAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Runs <c>step done</c> with the specified request.
    /// </summary>
    /// <param name="request">The input of <c>step done</c>.</param>
    /// <param name="time">
    /// The clock to use, or <see langword="null" /> to use a clock that stands at 2026-12-02 10:00 in UTC+01:00.
    /// </param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<WorkflowStateData>> StepDoneAsync(StepDoneRequest request,
        FakeTimeProvider? time = null)
    {
        return CreateService(time).StepDoneAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Runs <c>plan approve</c> on the current feature of the repository that contains the specified directory.
    /// </summary>
    /// <param name="startDirectory">The directory to start from; the repository is located from it.</param>
    /// <param name="time">
    /// The clock to use, or <see langword="null" /> to use a clock that stands at 2026-12-02 10:00 in UTC+01:00.
    /// </param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<WorkflowStateData>> ApprovePlanAsync(string startDirectory,
        FakeTimeProvider? time = null)
    {
        return CreateService(time).ApprovePlanAsync(startDirectory, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Runs <c>status</c> on the current feature of the repository that contains the specified directory.
    /// </summary>
    /// <remarks>
    /// <c>status</c> reads no clock, so <see cref="StatusService" /> gets no <c>FakeTimeProvider</c>.
    /// </remarks>
    /// <param name="startDirectory">The directory to start from; the repository is located from it.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<StatusData>> StatusAsync(string startDirectory)
    {
        return new StatusService(new GitCliClient(), new FileSystem())
            .GetStatusAsync(startDirectory, TestContext.Current.CancellationToken);
    }

    private static WorkflowService CreateService(FakeTimeProvider? time)
    {
        return new WorkflowService(new GitCliClient(), new FileSystem(), time ?? CreateDefaultTime());
    }

    private static FakeTimeProvider CreateDefaultTime()
    {
        var time = new FakeTimeProvider(DefaultUtcNow);
        time.SetLocalTimeZone(DefaultTimeZone);

        return time;
    }
}
