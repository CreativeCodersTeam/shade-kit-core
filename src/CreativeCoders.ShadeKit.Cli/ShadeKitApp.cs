using System.IO.Abstractions;
using System.Reflection;
using CreativeCoders.Cli.Hosting;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.GitHub;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Templates;
using CreativeCoders.ShadeKit.Core.Workflow;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli;

/// <summary>
/// Assembles and runs the <c>shade-kit</c> command-line application.
/// </summary>
/// <remarks>
/// This is the composition root: it registers the Core services, the clock, the GitHub issue reader, and the output
/// channels, and lets the CreativeCoders CLI host discover the commands and command groups of this assembly.
/// </remarks>
internal static class ShadeKitApp
{
    // Spectre.Console assumes 80 columns when standard output is redirected and breaks longer lines, which would split
    // paths. Text output to a pipe or file therefore keeps every line in one piece.
    private const int RedirectedOutputWidth = int.MaxValue;

    /// <summary>
    /// Gets the informational version of the CLI assembly.
    /// </summary>
    /// <value>The value of the <see cref="AssemblyInformationalVersionAttribute" />, which may carry build metadata after a <c>+</c>.</value>
    /// <exception cref="InvalidOperationException">The CLI assembly has no informational version.</exception>
    public static string CliInformationalVersion =>
        typeof(ShadeKitApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? throw new InvalidOperationException("The CLI assembly has no informational version.");

    /// <summary>
    /// Creates the CLI host with all commands of this assembly and the services they need.
    /// </summary>
    /// <remarks>
    /// The host gets its own <see cref="IAnsiConsole" />, which does not break lines when standard output is redirected.
    /// </remarks>
    /// <returns>The configured CLI host.</returns>
    public static ICliHost CreateHost()
    {
        return CliHostBuilder.Create()
            .ScanAssemblies(typeof(ShadeKitApp).Assembly)
            .SkipScanEntryAssembly()
            .ConfigureServices(services => services
                .AddSingleton<IGitClient, GitCliClient>()
                .AddSingleton<IFileSystem, FileSystem>()
                .AddSingleton<ITemplateSource, EmbeddedTemplateSource>()
                .AddSingleton<InitService>()
                .AddSingleton(TimeProvider.System)
                .AddSingleton<IGitHubIssueReader, GhCliIssueReader>()
                .AddSingleton<FeatureNewService>()
                .AddSingleton<FeatureCurrentService>()
                .AddSingleton<FeatureListService>()
                .AddSingleton<FeatureShowService>()
                .AddSingleton<WorkflowService>()
                .AddSingleton<StatusService>()
                .AddSingleton<IJsonOutput, ConsoleJsonOutput>()
                .AddSingleton(new CliInfo(CliInformationalVersion))
                .AddSingleton(_ => CreateConsole()))
            .Build();
    }

    /// <summary>
    /// Runs the command that the specified arguments select.
    /// </summary>
    /// <remarks>
    /// The host runs inside <see cref="UsageErrorBoundary" />, so argument-parsing errors end with
    /// <see cref="ShadeKitExitCodes.Usage" /> and the process exit code is always <c>0</c>, <c>1</c>, or <c>2</c>.
    /// </remarks>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the process exit code.</returns>
    public static Task<int> RunAsync(string[] args)
    {
        return UsageErrorBoundary.RunAsync(args, CreateHost().RunMainAsync, Console.Out, Console.Error);
    }

    private static IAnsiConsole CreateConsole()
    {
        var console = AnsiConsole.Create(new AnsiConsoleSettings());

        if (Console.IsOutputRedirected)
        {
            console.Profile.Width = RedirectedOutputWidth;
        }

        return console;
    }
}
