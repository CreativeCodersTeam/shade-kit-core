using System.IO.Abstractions;
using System.Reflection;
using CreativeCoders.Cli.Hosting;
using CreativeCoders.ShadeKit.Cli.Output;
using CreativeCoders.ShadeKit.Core.Features;
using CreativeCoders.ShadeKit.Core.Git;
using CreativeCoders.ShadeKit.Core.GitHub;
using CreativeCoders.ShadeKit.Core.Init;
using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Templates;
using CreativeCoders.ShadeKit.Core.Versions;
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

    // The version reported when an assembly has no usable version, so a missing attribute never stops the CLI from
    // starting.
    private const string FallbackVersion = "0.0.1";

    /// <summary>
    /// Gets the version of the CLI assembly.
    /// </summary>
    /// <value>The SemVer version of the CLI assembly without build metadata (see <see cref="GetVersion" />).</value>
    public static string CliVersion => GetVersion(typeof(ShadeKitApp).Assembly);

    /// <summary>
    /// Gets the SemVer version of the specified assembly without build metadata, or a constant fallback version.
    /// </summary>
    /// <remarks>
    /// This is the only place that normalizes the CLI version. Every consumer gets the result through
    /// <see cref="ICliInfo.Version" />.
    /// </remarks>
    /// <param name="assembly">The assembly whose informational version is read.</param>
    /// <returns>
    /// The value of the <see cref="AssemblyInformationalVersionAttribute" /> of <paramref name="assembly" /> up to the
    /// first <c>+</c> (see <see cref="BuildMetadata.Strip" />); or <c>0.0.1</c> if <paramref name="assembly" /> has no
    /// such attribute or the part before the first <c>+</c> is empty or consists only of white-space characters.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="assembly" /> is <see langword="null" />.</exception>
    internal static string GetVersion(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        var informationalVersion =
            assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        var version = informationalVersion is null ? null : BuildMetadata.Strip(informationalVersion);

        return string.IsNullOrWhiteSpace(version)
            ? FallbackVersion
            : version;
    }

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
                .AddSingleton<IInitService, InitService>()
                .AddSingleton(TimeProvider.System)
                .AddSingleton<IGitHubIssueReader, GhCliIssueReader>()
                .AddSingleton<IFeatureNewService, FeatureNewService>()
                .AddSingleton<IFeatureCurrentService, FeatureCurrentService>()
                .AddSingleton<IFeatureListService, FeatureListService>()
                .AddSingleton<IFeatureShowService, FeatureShowService>()
                .AddSingleton<IFeatureDropService, FeatureDropService>()
                .AddSingleton<IWorkflowService, WorkflowService>()
                .AddSingleton<IStatusService, StatusService>()
                .AddSingleton<IVersionService, VersionService>()
                .AddSingleton<IUserFolder, UserFolder>()
                .AddSingleton<ISkillSource, EmbeddedSkillSource>()
                .AddSingleton<ISkillInstallService, SkillInstallService>()
                .AddSingleton<ISkillUpdateService, SkillUpdateService>()
                .AddSingleton<ISkillUninstallService, SkillUninstallService>()
                .AddSingleton<IJsonOutput, ConsoleJsonOutput>()
                .AddSingleton<IConfirmationPrompt, ConsoleConfirmationPrompt>()
                .AddSingleton<ICliInfo>(new CliInfo(CliVersion))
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
            // Spectre.Console turns ANSI on in CI environments such as GitHub Actions even when standard output is
            // redirected. Text output to a pipe or file stays plain text without escape sequences.
            console.Profile.Capabilities.Ansi = false;
        }

        if (Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            // Nobody can answer a question, so no command may ask one. Spectre.Console detects redirected streams
            // itself; this safeguard keeps the rule independent of its detection.
            console.Profile.Capabilities.Interactive = false;
        }

        return console;
    }
}
