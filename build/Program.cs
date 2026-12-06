using CreativeCoders.CakeBuild;

namespace Build;

/// <summary>
/// Contains the entry point of the Cake Frosting build of SHADE Kit Core.
/// </summary>
/// <remarks>
/// The build is started through <c>build.sh</c>, <c>build.cmd</c>, or <c>build.ps1</c> in the repository root, which
/// build this project and run it with the given arguments, for example <c>./build.sh -t pack -t smoketest</c>.
/// </remarks>
internal static class Program
{
    /// <summary>
    /// Builds the Cake host with the default CreativeCoders tasks and the tasks of this assembly, and runs the
    /// targets named in <paramref name="args" />.
    /// </summary>
    /// <param name="args">
    /// The Cake command-line arguments, for example <c>-t build</c> or <c>--runtime=linux-x64</c>.
    /// </param>
    /// <returns>The exit code of the build: <c>0</c> if every target ran successfully; otherwise, a non-zero value.</returns>
    internal static int Main(string[] args)
    {
        return CakeHostBuilder.Create()
            .UseBuildContext<BuildContext>()
            // Tasks of this assembly (e.g. SmokeTest) are discovered by Cake Frosting itself.
            .AddDefaultTasks()
            .AddBuildServerIntegration()
            .InstallTools(
                // Same version as the GitVersion.MsBuild package, so Cake and MSBuild compute the same version.
                new DotNetToolInstallation("GitVersion.Tool", "6.8.2"),
                new DotNetToolInstallation("dotnet-reportgenerator-globaltool", "5.5.11"))
            .Build()
            .Run(args);
    }
}
