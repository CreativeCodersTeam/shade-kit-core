using System.IO.Abstractions;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Templates;

namespace CreativeCoders.ShadeKit.Cli.IntegrationTests.Infrastructure;

/// <summary>
/// Runs <c>init</c> in the test process against the real file system and the real git.
/// </summary>
/// <remarks>
/// It uses the same services as the CLI, so tests that only check what <c>init</c> does to files run without starting
/// a <c>shade-kit</c> process. Tests of the command-line contract (exit codes, standard output, usage errors) start the
/// process with <see cref="ShadeKitProcess"/> instead.
/// </remarks>
internal static class InProcessInit
{
    /// <summary>
    /// Runs <c>init</c> for the specified start directory.
    /// </summary>
    /// <param name="startDirectory">The directory <c>init</c> starts from.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the envelope.</returns>
    public static Task<Envelope<InitData>> RunAsync(string startDirectory)
    {
        var service = new InitService(new GitCliClient(), new FileSystem(), new EmbeddedTemplateSource());

        return service.InitializeAsync(new InitRequest(startDirectory, ShadeKitApp.CliInformationalVersion),
            TestContext.Current.CancellationToken);
    }
}
