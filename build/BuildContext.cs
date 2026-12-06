using System.Diagnostics.CodeAnalysis;
using Cake.Common.Build;
using Cake.Common.Build.GitHubActions.Data;
using Cake.Common.IO;
using Cake.Core;
using Cake.Core.IO;
using CreativeCoders.CakeBuild;
using CreativeCoders.CakeBuild.Tasks.Defaults;
using CreativeCoders.CakeBuild.Tasks.Templates.Settings;
using JetBrains.Annotations;

namespace Build;

/// <summary>
/// Provides the settings of the SHADE Kit Core build to the default CreativeCoders tasks and to the tasks of this
/// assembly.
/// </summary>
/// <remarks>
/// Package metadata (project url, license) comes from Directory.Build.props, so the pack settings keep their defaults.
/// </remarks>
/// <param name="context">The Cake context the build runs in.</param>
[SuppressMessage("csharpsquid", "S2325", Justification = "Properties are used by Cake Frosting tasks and cannot be static.")]
[UsedImplicitly]
public class BuildContext(ICakeContext context)
    : CakeBuildContext(context), IDefaultTaskSettings, ICreateDistPackagesTaskSettings, ICreateGitHubReleaseTaskSettings
{
    private const string DistPackagePrefix = "shade-kit-";

    /// <summary>
    /// Gets a value indicating whether the test task runs the test projects on Microsoft.Testing.Platform.
    /// </summary>
    /// <value>
    /// Always <see langword="true" />: the test projects use xUnit v3 on Microsoft.Testing.Platform
    /// (<c>global.json</c>).
    /// </value>
    public bool UseMicrosoftTestingPlatform => true;

    /// <summary>
    /// Gets the NuGet feed the push task pushes the tool package to.
    /// </summary>
    /// <remarks>
    /// Only release tags go to nuget.org; every other build pushes to GitHub Packages.
    /// </remarks>
    /// <value>
    /// <c>nuget.org</c> if the GitHub Actions run was triggered by a tag; otherwise, the GitHub Packages feed of
    /// CreativeCodersTeam.
    /// </value>
    public string NuGetFeedUrl => this.GitHubActions().Environment.Workflow.RefType == GitHubActionsRefType.Tag
        ? "nuget.org"
        : "https://nuget.pkg.github.com/CreativeCodersTeam/index.json";

    /// <summary>
    /// Gets a value indicating whether the push task skips pushing the tool package.
    /// </summary>
    /// <value>
    /// <see langword="true" /> for pull request builds, local builds, and builds on a runner other than Linux, so that
    /// only one CI runner pushes the package; otherwise, <see langword="false" />.
    /// </value>
    public bool SkipPush => this.BuildSystem().IsPullRequest ||
                            this.BuildSystem().IsLocalBuild ||
                            this.GitHubActions().Environment.Runner.OS != "Linux";

    /// <summary>
    /// Gets the project file of the <c>shade-kit</c> CLI, which the publish task builds the binaries from.
    /// </summary>
    /// <value>The absolute path of <c>src/CreativeCoders.ShadeKit.Cli/CreativeCoders.ShadeKit.Cli.csproj</c>.</value>
    public FilePath CliProjectFile =>
        RootDir.CombineWithFilePath("src/CreativeCoders.ShadeKit.Cli/CreativeCoders.ShadeKit.Cli.csproj");

    /// <summary>
    /// Gets the directory that holds one subdirectory with the published binary per runtime identifier.
    /// </summary>
    /// <value>The <c>published</c> directory under the artifacts directory, for example <c>.artifacts/published</c>.</value>
    public DirectoryPath PublishOutputDir => ArtifactsDir.Combine("published");

    /// <summary>
    /// Gets the runtime identifiers to publish the single-file binary for.
    /// </summary>
    /// <value>
    /// Every <c>--runtime=&lt;rid&gt;</c> argument, or the runtimes of the host operating system
    /// (<see cref="TargetRuntimes.ForHostOperatingSystem" />) when none is given.
    /// </value>
    public IReadOnlyList<string> Runtimes => Arguments.HasArgument("runtime")
        ? Arguments.GetArguments("runtime").ToArray()
        : TargetRuntimes.ForHostOperatingSystem();

    /// <summary>
    /// Gets the items the publish task publishes: the CLI project as a self-contained binary per runtime.
    /// </summary>
    /// <value>One self-contained <see cref="PublishingItem" /> per entry of <see cref="Runtimes" />.</value>
    public IEnumerable<PublishingItem> PublishingItems => Runtimes
        .Select(runtime => new PublishingItem(CliProjectFile, GetPublishDir(runtime))
        {
            Runtime = runtime,
            SelfContained = true
        });

    /// <summary>
    /// Gets the archives the dist packages task creates from the published binaries.
    /// </summary>
    /// <value>
    /// One <see cref="DistPackage" /> named <c>shade-kit-&lt;rid&gt;</c> per entry of <see cref="Runtimes" />: a ZIP
    /// archive for Windows runtimes and a <c>.tar.gz</c> archive for all others.
    /// </value>
    public IEnumerable<DistPackage> DistPackages => Runtimes
        .Select(runtime => new DistPackage(DistPackagePrefix + runtime, GetPublishDir(runtime))
        {
            Format = TargetRuntimes.IsWindows(runtime) ? DistPackageFormat.Zip : DistPackageFormat.TarGz
        });

    /// <summary>
    /// Gets the name of the GitHub release.
    /// </summary>
    /// <value>The same value as <see cref="ReleaseVersion" />, for example <c>v1.2.0</c>.</value>
    public string ReleaseName => ReleaseVersion;

    /// <summary>
    /// Gets the tag of the GitHub release.
    /// </summary>
    /// <value>The SemVer version of this build with the prefix <c>v</c>, for example <c>v1.2.0</c>.</value>
    public string ReleaseVersion => $"v{Version.SemVer}";

    /// <summary>
    /// Gets the description text of the GitHub release.
    /// </summary>
    /// <value>The fixed text <c>SHADE Kit Core Release</c>.</value>
    public string ReleaseBody => "SHADE Kit Core Release";

    /// <summary>
    /// Gets a value indicating whether the GitHub release is marked as a prerelease.
    /// </summary>
    /// <value>
    /// <see langword="true" /> if the version of this build has a prerelease tag, for example <c>1.2.0-beta.1</c>;
    /// otherwise, <see langword="false" />.
    /// </value>
    public bool IsPreRelease => !string.IsNullOrWhiteSpace(Version.PreReleaseTag);

    /// <summary>
    /// Gets the files the GitHub release task uploads to the release.
    /// </summary>
    /// <value>
    /// Every <c>*.tar.gz</c> and <c>*.zip</c> archive in the dist output directory and every <c>*.nupkg</c> package in
    /// the pack output directory.
    /// </value>
    public IEnumerable<GitHubReleaseAsset> ReleaseAssets =>
    [
        .. FindFiles(GetRequiredSettings<ICreateDistPackagesTaskSettings>().DistOutputPath, "*.tar.gz"),
        .. FindFiles(GetRequiredSettings<ICreateDistPackagesTaskSettings>().DistOutputPath, "*.zip"),
        .. FindFiles(GetRequiredSettings<IPackTaskSettings>().PackOutputDirectory, "*.nupkg")
    ];

    /// <summary>
    /// Returns the directory the binary for the specified runtime identifier is published to.
    /// </summary>
    /// <param name="runtime">The runtime identifier, for example <c>osx-arm64</c>.</param>
    /// <returns>The subdirectory <paramref name="runtime" /> of <see cref="PublishOutputDir" />.</returns>
    public DirectoryPath GetPublishDir(string runtime)
    {
        return PublishOutputDir.Combine(runtime);
    }

    private IEnumerable<GitHubReleaseAsset> FindFiles(DirectoryPath directory, string pattern)
    {
        return this.GetFiles(directory.FullPath + "/" + pattern)
            .Select(file => new GitHubReleaseFileAsset(file.FullPath, null));
    }
}
