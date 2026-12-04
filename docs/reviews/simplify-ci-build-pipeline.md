# Simplify review: uncommitted changes on `feature/ci-build-pipeline`

- **Date:** 2026-12-04
- **Scope:** every uncommitted change in the working tree at `HEAD` 8b2e1c4. That is 27 modified tracked files (`git diff HEAD`) and 40 new untracked files: the workflows, the Cake build, `version`, the service interfaces, tests, and docs.
- **Angles:** Reuse, Simplification, Efficiency, Altitude (whether a fix is at the right depth). This review covers code quality only. It does not look for correctness bugs; use `/code-review` for that.
- **Method:** four review agents ran in parallel. Their findings were merged, duplicates were removed, and the central claims were checked against the source.
- **Report only:** no code was changed. Each finding lists options; none is applied.

**Labels used below:**
- **FACT:** checked in the source while writing this report.
- **UNVERIFIED:** not checked.
- **Severity:** High, Medium, or Low, by maintenance cost or wasted CI time.
- **Constraint:** an option conflicts with a spec requirement or a recorded decision (D-n in `docs/implementation/ci-build-pipeline.md`). Changing it needs that spec or decision changed first.

## Overview

| ID | Area | Title | Angle | Severity |
|----|------|-------|-------|----------|
| SIM-01 | CI | `integration.yml` and `main.yml` are identical | Reuse / Simplification | High |
| SIM-02 | CI | Build job and setup steps copied across 4 workflows | Reuse / Altitude | High |
| SIM-03 | CI | Push to a PR branch runs two full 3-OS matrices | Efficiency | High |
| SIM-04 | CI | No `concurrency` on `integration`, `pull-request`, `main` | Efficiency | Medium |
| SIM-05 | CI | Matrix `targets` is the same in every entry | Simplification | Low |
| SIM-06 | CI | Coverage and pack run on all 3 OS | Efficiency | Low |
| SIM-07 | CI | PR builds publish RIDs nobody uses | Efficiency | Medium |
| SIM-08 | CI | `nuget-push` / `github-release` bootstrap the whole Cake build | Efficiency | Low–Medium |
| SIM-09 | CI | Cake tools not cached; NuGet cache without `restore-keys` | Efficiency | Low–Medium |
| SIM-10 | CI | Release job graph: `verify-tag` blocks the build; redundant `needs` | Efficiency / Simplification | Low |
| SIM-11 | Cake | Push gating and feed choice guessed in Cake | Altitude | Medium |
| SIM-12 | Cake | Release tag recomputed by GitVersion | Altitude | Medium |
| SIM-13 | Cake | `context.Version` runs GitVersion on every access | Efficiency | Medium |
| SIM-14 | Cake | Version computed twice (GitVersion.Tool and GitVersion.MsBuild) | Efficiency | Low–Medium |
| SIM-15 | Cake | `TargetRuntimes`: OS checked twice, RIDs hidden in code | Reuse / Simplification / Altitude | Medium |
| SIM-16 | Cake | `BuildContext` restates library defaults and exposes single-use members | Reuse / Simplification | Low |
| SIM-17 | Cake | Heavy XML docs on trivial build-script members | Simplification | Medium |
| SIM-18 | Build scripts | Bootstrap scripts: unused ceremony, wrong comment | Simplification | Medium |
| SIM-19 | Build | Direct `PackageReference` used only to pin a transitive version | Altitude | Low |
| SIM-20 | Tests / Build | Test-platform extensions added to each test csproj | Altitude | Low |
| SIM-21 | Cake | Binary name `shade-kit` written as a literal several times | Reuse | Low |
| SIM-22 | CLI / Core | Version normalisation split across layers | Altitude | Medium |
| SIM-23 | CLI | `VersionTextRenderer` is the 4th copy of the render skeleton | Reuse | Medium |
| SIM-24 | CLI | JSON-or-text output block copied into 11 commands | Reuse | Low–Medium |
| SIM-25 | CLI / Core | `VersionService` is a pure function behind DI | Simplification | Low |
| SIM-26 | CLI / Core | Interfaces for pure services that no test fakes | Simplification | Low |
| SIM-27 | CLI | Fallback version documented three times; null guard for one caller | Simplification | Low |
| SIM-28 | CLI | Fallback `0.0.1` hides a version-stamping failure | Altitude | Low |
| SIM-29 | Tests | Test helpers copied again | Reuse | Low–Medium |
| SIM-30 | Tests | `CliContractTests` only checks a constant | Simplification | Low |
| SIM-31 | Tests | Three fallback tests that differ only in input | Simplification | Low |
| SIM-32 | Tests | `Version_OutsideGitRepository_Succeeds` repeats the JSON test | Simplification / Efficiency | Low |
| SIM-33 | Docs | Implementation report names a suppression that does not exist | Simplification | Low |
| SIM-34 | Docs | CI pipeline described in three places | Simplification | Low |

---

## CI workflows (`.github/workflows/`)

### SIM-01 — `integration.yml` and `main.yml` are identical

- **Files:** `.github/workflows/integration.yml:1-97`, `.github/workflows/main.yml:1-97`
- **FACT:** `diff` shows only two differences: line 1 (`name:`) and line 6 (the branch filter).

```yaml
name: integration          # main.yml: name: main
on:
  push:
    branches:
      - 'feature/**'       # main.yml: - main
  workflow_dispatch:
```

**Impact:** 97 lines kept in sync by hand. Each action SHA bump, cache-key change, timeout, or artifact path has to be changed twice, and nothing notices if the two copies drift.

**Options:**
1. Merge them into one workflow with `push: branches: [main, 'feature/**']`. Use `${{ github.ref_name }}` where the run name has to differ.
2. Keep two entry files, each about 10 lines, that call a reusable workflow (see SIM-02).
3. Keep them as they are. Only do this on purpose, if staying close to the external reference workflows (D-9/D-21) matters more, and write that reason down.

### SIM-02 — The build job and setup steps are copied across all 4 workflows

- **Files:** `pull-request.yml:12-46`, `integration.yml:15-63`, `main.yml:15-63`, `release.yml:40-91`. The setup steps are copied again in each `nuget-push` job (`integration.yml:67-97`, `main.yml:67-97`, `release.yml:95-124`) and in `github-release` (`release.yml:127-156`).
- **FACT:** `checkout` and `setup-dotnet` appear 17 times in the 4 files. `actions/cache` appears 6 times.

```yaml
- uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
  with:
    fetch-depth: 0
    persist-credentials: false
- uses: actions/setup-dotnet@0f4a354dd5547a28c70b7853dbd95d5b67886e73 # v6.1.0
  with:
    global-json-file: global.json
- name: 'Cache: ~/.nuget/packages'
  uses: actions/cache@55cc8345863c7cc4c66a329aec7e433d2d1c52a9 # v6.1.0
```

**Impact:**
- One SHA bump means editing up to 17 places.
- The copies have already drifted. **FACT:** the `nuget-push` job in `release.yml:95-124` has no cache step; the ones in `integration.yml` and `main.yml` have one.

**Options:**
1. Write a reusable workflow `.github/workflows/build.yml` (`on: workflow_call`). Inputs: `targets`, `upload-dist` (bool), and the nupkg globs (`*.nupkg` alone, or with `*.snupkg`). The other workflows only call it.
2. Write a local composite action `.github/actions/setup/action.yml` for checkout, setup-dotnet, and cache. This is smaller, but it does not remove the duplicated build job.
3. Use options 1 and 2 together: the reusable workflow for the matrix, the composite action for the single-runner jobs.

### SIM-03 — A push to a feature branch with an open PR runs two full 3-OS matrices

- **Files:** `integration.yml:3-7`, `pull-request.yml:3-6`

```yaml
# integration.yml
on:
  push:
    branches:
      - 'feature/**'
# pull-request.yml
on:
  pull_request:
    branches:
      - main
```

**Impact:**
- Each push to `feature/x` with an open PR to `main` starts both workflows: 3 matrix jobs plus `nuget-push` from `integration`, and 3 more matrix jobs from `pull-request`.
- The PR run is a subset of the integration run (`pack` and `smoketest`, without `createdistpackages`), but it builds the merge commit.
- That is about 6 full clean/restore/build/test/publish jobs per push instead of 3. Two of them run on macOS, which bills at a high rate for private repositories.

**Options:**
1. Skip the PR build for feature branches: `if: ${{ !startsWith(github.head_ref, 'feature/') }}`. Trade-off: the merge commit is no longer built for those PRs.
2. Remove the `push` trigger from `integration` and keep only the PR build. Trade-off: feature branches without a PR get no prerelease package.
3. Put both triggers in one workflow and choose the targets by trigger.

### SIM-04 — No `concurrency` / `cancel-in-progress` on `integration`, `pull-request`, and `main`

- **Files:** `integration.yml`, `pull-request.yml`, `main.yml`. **FACT:** only `release.yml:3-5` has a `concurrency` block.

```yaml
# release.yml only
concurrency:
  group: release-${{ github.ref }}
  cancel-in-progress: false
```

**Impact:** a new push does not stop the previous run. The old run keeps doing full 3-OS builds for a commit nobody needs any more. In `integration`, it also pushes an outdated prerelease package to GitHub Packages.

**Options:**
1. Add this to `integration` and `pull-request`:
   ```yaml
   concurrency:
     group: ${{ github.workflow }}-${{ github.ref }}
     cancel-in-progress: true
   ```
2. In `main`, use the same group with `cancel-in-progress: false`, so a package push is never cut off.
3. If SIM-01 or SIM-02 is done, define it once in the merged or calling workflow.

### SIM-05 — The matrix `targets` value is the same in every entry

- **Files:** `pull-request.yml:19-25`, `integration.yml:22-28`, `main.yml:22-28`, `release.yml:48-54`

```yaml
include:
  - os: ubuntu-latest
    targets: -t pack -t smoketest -t createdistpackages
  - os: windows-latest
    targets: -t pack -t smoketest -t createdistpackages
  - os: macos-latest
    targets: -t pack -t smoketest -t createdistpackages
```

**Impact:** `targets` looks like a matrix dimension but never varies. Adding a target means 3 edits per file, 12 in total.

**Options:**
1. Use `matrix: os: [ubuntu-latest, windows-latest, macos-latest]` and write the targets once in the `run:` line or in a job-level `env: TARGETS:`.
2. Pass the targets as an input of the reusable workflow from SIM-02.

### SIM-06 — Coverage and pack run on all 3 operating systems

- **Files:** every build matrix (`-t pack ...`); `build/BuildContext.cs` keeps the library default `GenerateCoverageReport => true`.

```yaml
- name: 'Publish: coverage_report'
  uses: actions/upload-artifact@cf430e03... # v7.0.2
  with:
    name: coverage-report-${{ runner.os }}
    path: .tests/coverage-report
```

**Impact:**
- In CreativeCoders.CakeBuild, `Pack` depends on `CodeCoverage`, which depends on `Test` (agent finding; checked in the library source, not again for this report).
- Each OS therefore runs the tests with coverage, runs reportgenerator, and uploads its own report.
- Each OS also packs a nupkg and an snupkg, but only the Ubuntu nupkg is used.
- Running the tests on all 3 OS is useful. Three coverage reports and three packs are not.

**Options:**
1. Run `-t pack` only on Ubuntu, and use `-t test -t smoketest -t createdistpackages` on Windows and macOS.
2. Override `GenerateCoverageReport` in `BuildContext` so it is true only on Linux or in local builds. **UNVERIFIED:** whether `CodeCoverageTask` copes with missing cobertura files.

### SIM-07 — PR builds publish RIDs that nobody smoke-tests or archives

- **Files:** `build/TargetRuntimes.cs:20-33`, `pull-request.yml:19-25`

```csharp
if (OperatingSystem.IsWindows())
{
    return ["win-x64", "win-arm64"];
}
...
return ["linux-x64", "linux-arm64"];
```

**Impact:**
- `pull-request` runs `pack` and `smoketest` but not `createdistpackages`.
- `SmokeTestTask` only runs the binary for `TargetRuntimes.Host`.
- Even so, each PR job publishes every RID of its OS (self-contained single-file, a full restore and Release build per RID). The `win-arm64` and `linux-arm64` publishes are thrown away.

**Options:**
1. In `pull-request.yml`, pass only the host RID per matrix entry: `--runtime=linux-x64`, `--runtime=win-x64`, `--runtime=osx-arm64`. **FACT:** `BuildContext.Runtimes` already reads `--runtime` (`build/BuildContext.cs:79-81`).
2. Default `Runtimes` to `TargetRuntimes.Host` when `createdistpackages` is not among the targets. This is more implicit, so option 1 is better.

### SIM-08 — `nuget-push` and `github-release` bootstrap the whole Cake build

- **Files:** `integration.yml:67-97`, `main.yml:67-97`, `release.yml:95-124`, `release.yml:127-156`

```yaml
- uses: actions/checkout@... # v7.0.1
  with:
    fetch-depth: 0
...
- name: 'Cache: ~/.nuget/packages'      # integration/main only
...
- name: 'Push to GitHub Packages'
  run: ./build.cmd -t nugetpush --exclusive
```

**Impact:** each of these jobs:
- checks out the full history;
- restores the whole NuGet cache, including test and analyzer packages it never uses;
- compiles `build/Build.csproj`;
- installs GitVersion.Tool and reportgenerator (`build/Program.cs:29-32` always installs both);
- runs GitVersion at least once.

The work itself is one `dotnet nuget push` or one release upload. Estimate, not measured: about 30–90 seconds of setup per job.

**Options:**
1. Keep Cake, but remove the NuGet cache step from `nuget-push`, and `fetch-depth: 0` where GitVersion is not needed. Check first whether the `DefaultHostSetup` of `--exclusive` still calls GitVersion; if it does, the full history is still needed.
2. Push directly with `dotnet nuget push .artifacts/nuget/*.nupkg --source ... --api-key ... --skip-duplicate`. Trade-off: the feed and skip logic moves from `BuildContext` into YAML (see SIM-11).
3. Install reportgenerator only when a coverage target runs. This needs a hook in the library.

### SIM-09 — Cake tools are downloaded again in every job, and the NuGet cache has no `restore-keys`

- **Files:** `build/Program.cs:29-32`, every cache step (for example `integration.yml:37-42`)

```yaml
key: ${{ runner.os }}-${{ hashFiles('**/global.json', '**/*.csproj', '**/Directory.Packages.props') }}
```

**Impact:**
- `InstallTools` installs into a temporary directory (`Path.GetTempPath()/.cake-tools`, per the agent's reading of the library) that no cache step covers. Each of the 4–7 jobs per run downloads GitVersion.Tool and reportgenerator again.
- Without `restore-keys`, any csproj or props change means a fully cold restore, including the runtime packs for every RID.

**Options:**
1. Add `restore-keys: ${{ runner.os }}-` to the NuGet cache.
2. Cache the tools directory with `hashFiles('build/Program.cs')` as the key. **UNVERIFIED:** where `GetTempPath()` resolves on each runner.
3. Declare the tools in `.config/dotnet-tools.json` and cache its restore.

### SIM-10 — Release job graph: `verify-tag` blocks the build, and `github-release` has a redundant `needs`

- **File:** `release.yml:42` and `release.yml:129`

```yaml
build:
  needs: verify-tag
...
github-release:
  needs: [build, nuget-push]
```

**Impact:**
- `build` has no side effects but waits for a separate job (runner start plus full checkout).
- `nuget-push` already depends on `build`, so `build` in `github-release` adds nothing. The artifacts of the same run can be downloaded either way.

**Options:**
1. Remove `needs` from `build`, and use `nuget-push: needs: [verify-tag, build]`. Trade-off: a bad tag wastes build minutes (rare).
2. Use `github-release: needs: nuget-push`. This is cosmetic; keep the list if you want the intent spelled out.

---

## Cake build (`build/`)

### SIM-11 — Push gating and feed choice are guessed in Cake, although the workflow decides them

- **Files:** `build/BuildContext.cs:44-57`, plus the `nuget-push` jobs in `integration.yml`, `main.yml`, and `release.yml`

```csharp
public string NuGetFeedUrl => this.GitHubActions().Environment.Workflow.RefType == GitHubActionsRefType.Tag
    ? "nuget.org"
    : "https://nuget.pkg.github.com/CreativeCodersTeam/index.json";

public bool SkipPush => this.BuildSystem().IsPullRequest ||
                        this.BuildSystem().IsLocalBuild ||
                        this.GitHubActions().Environment.Runner.OS != "Linux";
```

**Impact:**
- **FACT:** only the dedicated `nuget-push` jobs on `ubuntu-latest` run `nugetpush --exclusive`, and `pull-request.yml` never does. Which workflow runs (release or integration/main) already decides the feed and the token.
- Cake works the same decisions out again from environment values. The rule now lives in two places that can disagree:
  - Moving `nuget-push` to another runner OS makes the push skip silently.
  - A manual `workflow_dispatch` of `main.yml` on a tag ref would choose nuget.org but have a `GITHUB_TOKEN`. This is inferred from the code, not run.
- The `Runner.OS != "Linux"` check is left over from the old design, where the matrix itself pushed.

**Options:**
1. The workflow passes the feed explicitly, as an argument (`--nuget-feed=...`) or an env var. `NuGetFeedUrl` reads it, and `SkipPush` keeps only `IsLocalBuild`, or "no token".
2. At least remove the `Runner.OS` clause.
3. **UNVERIFIED:** how CreativeCoders.CakeBuild combines `SkipPush` with `--exclusive`. **FACT:** `NuGetPushTask` checks `SkipPush`, and the default is `false`.

### SIM-12 — The release tag is recomputed by GitVersion instead of read from the pushed tag

- **Files:** `build/BuildContext.cs:111, 117`, `release.yml:26-38`

```csharp
public string ReleaseName => ReleaseVersion;
public string ReleaseVersion => $"v{Version.SemVer}";
```
```bash
# No build metadata (+...): the GitHub release is tagged v<SemVer> and would not match the pushed tag.
if ! [[ "$TAG" =~ ^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?$ ]]; then
```

**Impact:**
- The GitHub release tag and the pushed tag match only by convention.
- The regex excludes `+metadata` just to keep them equal; the comment on line 30 says so.
- If GitVersion falls back to `0.0.0` in the release job (deferred item D-22), the result is a wrong release `v0.0.0`, not a failed job.

**Options:**
1. On tag builds, use `GITHUB_REF_NAME` as `ReleaseVersion` and `ReleaseName`.
2. Keep the derivation, but check once (in `verify-tag` or in Cake) that `v{SemVer} == GITHUB_REF_NAME`, and fail if not. This also replaces the deferred guard D-22.

### SIM-13 — `context.Version` runs GitVersion again on every access

- **Files:** `build/Tasks/SmokeTestTask.cs:73`, `build/BuildContext.cs:117, 132`. The cause is in the library.
- **FACT:** `CreativeCoders.CakeBuild/CakeBuildContext.cs:90` is `public GitVersion Version => this.GetGitVersionSafe();`, and `GetGitVersionSafe` calls `context.GitVersion()` each time, with no cache.

```csharp
public GitVersion Version => this.GetGitVersionSafe();   // library, no cache
...
var expectedVersion = context.Version.SemVer;            // SmokeTestTask.cs:73
public bool IsPreRelease => !string.IsNullOrWhiteSpace(Version.PreReleaseTag); // BuildContext.cs:132
```

**Impact:**
- The agent counted about 11 GitVersion runs per matrix job (`DefaultHostSetup`, `BuildTask` ×5, `PackTask` ×4, `SmokeTestTask`), about 33 per matrix, and 3 more in `github-release`.
- **UNVERIFIED:** that each `GitVersion()` call starts a new process, and how long one takes.

**Options:**
1. Fix it in the library (your own `Core` repo): back `Version` with a `Lazy<GitVersion>` or a cached field. This is the root-cause fix.
2. Until then, in the new code (`SmokeTestTask`, `ReleaseVersion`, `IsPreRelease`), read `context.Version` into a local once. `Version` is not virtual, so `BuildContext` cannot cache it.

### SIM-14 — The version is computed twice: GitVersion.Tool in Cake and GitVersion.MsBuild in every project

- **Files:** `build/Program.cs:29-31`, `Directory.Packages.props:11`

```csharp
.InstallTools(
    // Same version as the GitVersion.MsBuild package, so Cake and MSBuild compute the same version.
    new DotNetToolInstallation("GitVersion.Tool", "6.8.2"),
```

**Impact:**
- GitVersion.MsBuild is a global package reference, so it runs in every project build and in every RID publish.
- Cake computes the same version again and passes it to build and pack as MSBuild properties.
- This means two version sources, and the rule that both versions must be the same (CLAUDE.md, "now 6.8.2") exists only because of that.

**Options:**
1. Use one source. Either keep GitVersion.MsBuild and stop passing version properties from Cake (Cake then needs the version only for the smoke test and the release), or keep Cake's value and pass `/p:DisableGitVersionTask=true` with explicit version properties to build, pack, and publish.
2. Accept the duplication on purpose and write down why.

### SIM-15 — `TargetRuntimes` checks the host OS twice and hides the RIDs in code

- **File:** `build/TargetRuntimes.cs:20-33, 46-57, 67-70`

```csharp
public static IReadOnlyList<string> ForHostOperatingSystem()
{
    if (OperatingSystem.IsWindows()) { return ["win-x64", "win-arm64"]; }
    if (OperatingSystem.IsMacOS()) { return ["osx-arm64"]; }
    return ["linux-x64", "linux-arm64"];
}
private static string HostOperatingSystem
{
    get { if (OperatingSystem.IsWindows()) { return "win"; } return OperatingSystem.IsMacOS() ? "osx" : "linux"; }
}
```

**Impact:**
- The same Windows/macOS/Linux decision is made twice, and `IsWindows(runtime)` (`"win-"` prefix) holds the Windows knowledge a third time.
- Adding an RID, such as the `osx-x64` listed as missing in the implementation report, means editing two branches that have to agree.
- The 3-OS matrix only produces a complete release because of this hidden mapping. The workflows never pass `--runtime`, so nobody can see in the YAML what each matrix leg ships.
- **FACT:** CreativeCoders.CakeBuild has `DotNetRuntime` constants, for example `WinArm64 = "win-arm64"` and `MacOsX64 = "osx-x64"`. The new code types the RID strings by hand.

**Options:**
1. Keep one `HostOperatingSystem` switch and a map `{"win": [...], "osx": [...], "linux": [...]}`; `ForHostOperatingSystem()` becomes `Map[HostOperatingSystem]`.
2. Declare the RIDs per matrix leg in the workflow (`--runtime=win-x64 --runtime=win-arm64`). The host mapping then stays only as the local default.
3. Use the `DotNetRuntime.*` constants for the RIDs that exist there, and a local constant for `osx-arm64`. The agent reported that the library has no `osx-arm64` constant (decompiled; not checked again).

### SIM-16 — `BuildContext` restates library defaults and exposes members used once

- **File:** `build/BuildContext.cs:63-70, 141-156`

```csharp
public FilePath CliProjectFile =>
    RootDir.CombineWithFilePath("src/CreativeCoders.ShadeKit.Cli/CreativeCoders.ShadeKit.Cli.csproj");
public DirectoryPath PublishOutputDir => ArtifactsDir.Combine("published");
...
.. FindFiles(GetRequiredSettings<ICreateDistPackagesTaskSettings>().DistOutputPath, "*.tar.gz"),
.. FindFiles(GetRequiredSettings<ICreateDistPackagesTaskSettings>().DistOutputPath, "*.zip"),
```

**Impact:**
- **FACT:** `IPublishTaskSettings` in the library already has the default `DirectoryPath PublishOutputDir => Context.ArtifactsDir.Combine("published");`. `BuildContext` repeats the same value, so the folder name `"published"` now lives in two places.
- For the dist and pack folders, the same class reads the library default (`GetRequiredSettings<...>()`), so the publish folder is handled differently from its neighbours.
- `CliProjectFile` and `PublishOutputDir` are public, but each is used once inside the class.
- `ReleaseAssets` calls `GetRequiredSettings<ICreateDistPackagesTaskSettings>()` twice.

**Options:**
1. Remove `PublishOutputDir` and use `GetRequiredSettings<IPublishTaskSettings>().PublishOutputDir.Combine(runtime)` in `GetPublishDir`.
2. Make `CliProjectFile` private, or inline it.
3. In `ReleaseAssets`, read the dist folder into a local, or loop over `["*.tar.gz", "*.zip"]`.

### SIM-17 — Heavy XML docs on trivial build-script members

- **Files:** `build/BuildContext.cs` (about half of the lines are `///`), `build/Tasks/SmokeTestTask.cs:12-38, 86-123`, `build/TargetRuntimes.cs`, `build/Program.cs`

```csharp
/// <summary>
/// Gets the description text of the GitHub release.
/// </summary>
/// <value>The fixed text <c>SHADE Kit Core Release</c>.</value>
public string ReleaseBody => "SHADE Kit Core Release";
```

**Impact:**
- About 100 lines of prose that only restate the code.
- `SmokeTestTask` lists its failure conditions three times: in the class remarks, in the `<exception>` of `RunAsyncCore`, and in the helper docs. A new failure case has to be added in three places.
- `build/` opts out of the repository conventions on purpose (its own `Directory.Build.props`), so the full Microsoft XML-doc style is not required there.

**Options:**
1. Keep a one-line `<summary>` only where the member name does not explain itself. Remove `<value>` and `<returns>` that repeat the expression.
2. In `SmokeTestTask`, list the failure conditions once, in the class remarks.
3. Keep the docs, and state in CLAUDE.md that `build/` follows the same doc rules on purpose.

### SIM-18 — The bootstrap scripts carry unused ceremony and a wrong comment

- **Files:** `build.sh:3, 21-32`, `build.ps1:7, 25-41`

```bash
bash --version 2>&1 | head -n 1
...
# If dotnet CLI is installed globally and it matches requested version, use for execution
if [ -x "$(command -v dotnet)" ] && dotnet --version &>/dev/null; then
    export DOTNET_EXE="$(command -v dotnet)"
else
    echo "No matching dotnet version found"
    exit 1
fi
echo "Microsoft (R) .NET SDK version $("$DOTNET_EXE" --version)"
```

**Impact:**
- Nothing checks a "requested version"; `global.json` does that. The comment and the error message are wrong.
- `DOTNET_EXE` is exported, but only the script itself uses it.
- `dotnet --version` runs twice, and the bash version banner is noise.
- `build.ps1` repeats the same logic.

**Options:**
1. Replace the block with `command -v dotnet >/dev/null || { echo "dotnet not found"; exit 1; }` and call `dotnet` directly. In `build.ps1`, use `Get-Command dotnet -ErrorAction Stop`.
2. Optionally merge `dotnet build … --verbosity quiet` and `dotnet run --no-build` into one `dotnet run --project … -- "$@"`. Trade-off: noisier build output.
3. Keep the scripts close to the template they came from, but fix the comment and the error message.

### SIM-19 — A direct `PackageReference` is used only to pin a transitive version

- **Files:** `build/Build.csproj:13-14`, `build/Directory.Packages.props:7-8`

```xml
<!-- Lifts the transitive version from NuGet.Packaging (via Cake) above GHSA-846f-f764-76mx / GHSA-2fmv-rv2c-59x7. -->
<PackageReference Include="System.Security.Cryptography.Pkcs" />
```

**Impact:** the build project now has a fake direct dependency. Nothing tells you when the reason is gone (when Cake or NuGet.Packaging ship a fixed version), so it tends to stay forever.

**Options:**
1. Set `<CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>` in `build/Directory.Packages.props`, keep only the `PackageVersion`, and remove the `PackageReference`. The pin is then declared as a pin.
2. Upgrade CreativeCoders.CakeBuild if a newer version pulls a fixed version. **UNVERIFIED** whether one exists.

### SIM-20 — Test-platform extensions are added to each test csproj

- **Files:** `tests/CreativeCoders.ShadeKit.Core.UnitTests/CreativeCoders.ShadeKit.Core.UnitTests.csproj:29-30`, `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/CreativeCoders.ShadeKit.Cli.IntegrationTests.csproj:23-24`
- **FACT:** both files contain the same two lines, and there is no `tests/Directory.Build.props`.

```xml
<PackageReference Include="Microsoft.Testing.Extensions.CodeCoverage" />
<PackageReference Include="Microsoft.Testing.Extensions.TrxReport" />
```

**Impact:** the Cake test task needs `--coverage --report-trx` in every test project. A third test project without these lines breaks `-t pack`, and the error does not point at the cause.

**Options:**
1. Add a `tests/Directory.Build.props` that imports the parent props and adds both references, and optionally the shared xUnit/MTP settings, for every test project.
2. Add them in the root `Directory.Build.props` with the condition `'$(IsTestProject)' == 'true'`.

### SIM-21 — The binary name `shade-kit` is written as a literal several times

- **Files:** `build/Tasks/SmokeTestTask.cs:58`, `build/BuildContext.cs:23`, plus `AssemblyName` in the CLI csproj

```csharp
"shade-kit.exe" : "shade-kit"      // SmokeTestTask.cs:58
DistPackagePrefix = "shade-kit-"   // BuildContext.cs:23
```

**Impact:** renaming the binary means editing every copy by hand. The risk is small.

**Options:**
1. Add one `const string BinaryName = "shade-kit"` in `BuildContext` and derive the other uses from it.
2. Leave it as it is. A rename is unlikely.

---

## CLI and Core (`src/`)

### SIM-22 — Version normalisation is split across layers

- **Files:** `src/CreativeCoders.ShadeKit.Cli/ShadeKitApp.cs:33, 55-65, 94`, `src/CreativeCoders.ShadeKit.Core/Config/ShadeKitConfig.cs:48`, `src/CreativeCoders.ShadeKit.Core/Versions/VersionService.cs:19`
- **FACT:** `BuildMetadata.Strip(` has exactly two call sites, and both receive the raw informational version through `ICliInfo`.

```csharp
// ShadeKitApp.cs: fallback on the raw value, before any strip
return string.IsNullOrWhiteSpace(informationalVersion)
    ? FallbackInformationalVersion
    : informationalVersion;
// ShadeKitConfig.cs:48
InitializedWith: BuildMetadata.Strip(cliInformationalVersion));
// VersionService.cs:19
var data = new VersionData(BuildMetadata.Strip(cliInformationalVersion), CliContract.Current);
```

**Impact:**
- Every future consumer (for example the planned `install` and `update`) has to remember to call `Strip`.
- The fallback runs in the CLI before the strip runs in Core. This creates the edge case spec FR-2 has to document: an informational version of `+abc` gives an empty version.

**Options:**
1. Normalise once at the composition root. `ICliInfo` exposes `Version`: stripped, with the fallback applied after stripping. Core receives a clean SemVer (`InitRequest.CliVersion`, `ShadeKitConfig.CreateDefault(string cliVersion)`, `VersionService.GetVersion(string version)`), and the FR-2 edge case goes away.
2. Stamp the SemVer into the assembly at build time, for example `<AssemblyMetadata Include="SemVer" Value="$(GitVersion_SemVer)" />`, and read that attribute. **UNVERIFIED:** whether GitVersion.MsBuild 6.8.2 provides `GitVersion_SemVer` at that point of the evaluation.
3. **Constraint:** spec `cli-version-command` FR-2, FR-7, and FR-8 require the current shape (the helper is "used by `version` and by `ShadeKitConfig.CreateDefault`"). Options 1 and 2 need a spec change first.

### SIM-23 — `VersionTextRenderer` is the 4th copy of the render skeleton

- **File:** `src/CreativeCoders.ShadeKit.Cli/Output/VersionTextRenderer.cs:25-37`
- **FACT:** `FeatureTextRenderer.cs:114-127` and `WorkflowTextRenderer.cs:73-86` each contain an identical private `Render<TData>(Envelope<TData>, IAnsiConsole, Action<TData, IAnsiConsole>)`. `InitTextRenderer` inlines the same skeleton.

```csharp
public static void Render(Envelope<VersionData> envelope, IAnsiConsole console)
{
    ArgumentNullException.ThrowIfNull(envelope);
    ArgumentNullException.ThrowIfNull(console);

    if (envelope.Data is not null)
    {
        console.MarkupLine($"shade-kit {Markup.Escape(envelope.Data.Version)}");
        console.MarkupLine($"CLI contract {envelope.Data.Contract}");
    }

    EnvelopeTextRenderer.RenderMessages(envelope.Warnings, envelope.Error, console);
}
```

**Impact:** a change to how envelopes are rendered, for example the order of data and messages, has to be made in 4 places.

**Options:**
1. Move `Render<TData>` to `EnvelopeTextRenderer` as an internal method. `VersionTextRenderer` becomes `EnvelopeTextRenderer.Render(envelope, console, RenderData)`, and the copies in Feature, Workflow, and Init go away.
2. At least give `VersionTextRenderer` the same shape as Feature and Workflow, so it can be extracted later.
3. Optional (agent: Simplification): the two lines contain no markup, so `console.WriteLine(...)` would make the escape and the test `Render_VersionWithSquareBrackets_WritesVersionVerbatim` unnecessary. Trade-off: it differs from the other renderers.

### SIM-24 — The JSON-or-text output block is copied into 11 commands

- **File:** `src/CreativeCoders.ShadeKit.Cli/Versions/VersionCommand.cs:45-54`
- **FACT:** `jsonOutput.Write(ShadeKitJson.Serialize(envelope));` appears in 11 files under `src/`. The new command adds the 11th.

```csharp
if (options.Json)
{
    jsonOutput.Write(ShadeKitJson.Serialize(envelope));
}
else
{
    VersionTextRenderer.Render(envelope, console);
}

return Task.FromResult(new CommandResult(ShadeKitExitCodes.For(envelope.Error)));
```

**Impact:** the CLI contract (exactly one envelope on stdout; exit code from `ShadeKitExitCodes.For`) is kept by copy-paste, not in one place.

**Options:**
1. Add a CLI helper `IEnvelopeOutput.Write<T>(Envelope<T>, bool json, Action<Envelope<T>, IAnsiConsole> renderText)` that returns the `CommandResult`, registered in DI under its interface (CLAUDE.md rule).
2. Add an extension method on `IJsonOutput` in `Output/`.
3. Record it as follow-up work. The new command follows the existing pattern, so this does not block the change.

### SIM-25 — `VersionService` is a pure function behind DI

- **Files:** `src/CreativeCoders.ShadeKit.Core/Versions/VersionService.cs:12-22`, `IVersionService.cs`, `src/CreativeCoders.ShadeKit.Cli/Versions/VersionCommand.cs:43`, `ShadeKitApp.cs:92`

```csharp
var data = new VersionData(BuildMetadata.Strip(cliInformationalVersion), CliContract.Current);
return Envelope<VersionData>.Success(data, []);
```

**Impact:** the service has no state, no dependencies, and no I/O. `VersionCommand` takes two injected dependencies (`ICliInfo`, `IVersionService`) only to call `versionService.GetVersion(cliInfo.InformationalVersion)`. A two-line computation costs an interface, a DI registration, and a constructor parameter.

**Options:**
1. Make it a static `VersionService.GetVersion`, like `BuildMetadata.Strip`, and remove the interface and the registration. **Constraint:** spec §5.1 and D-8 name the DI-injected service.
2. Keep it, to match the other commands. This is the current decision.
3. With SIM-22 option 1, `ICliInfo` could provide the finished `VersionData`, and the service would no longer be needed.

### SIM-26 — Interfaces for pure services that no test fakes

- **Files:** `Core/Features/IFeature{Current,List,New,Show}Service.cs`, `Core/Init/IInitService.cs`, `Core/Workflow/I{Status,Workflow}Service.cs`, `Core/Versions/IVersionService.cs`, `Cli/ICliInfo.cs` (about 300 lines in total)

```csharp
public sealed record CliInfo(string InformationalVersion) : ICliInfo;
```

**Impact:**
- Each interface has exactly one implementation. The agent searched `tests/` and found no `A.Fake<I…Service>` and no other use of these interfaces (not checked again).
- Each service now needs two files, and its docs sit away from the implementation behind `<inheritdoc />`, with no testability gained today.
- This follows the rule "every DI dependency has an interface" that this change adds to CLAUDE.md, so it is a convention decision, not an accident.

**Options:**
1. Keep it as the declared convention.
2. Narrow the rule to real seams (I/O, external processes, time), and exempt pure-logic services and plain data records such as `CliInfo`.

### SIM-27 — The fallback version is documented three times, and the null guard serves one caller

- **File:** `src/CreativeCoders.ShadeKit.Cli/ShadeKitApp.cs:31-65`

```csharp
// The version reported when an assembly has no usable informational version, ...
private const string FallbackInformationalVersion = "0.0.1";
/// <value> ... or <c>0.0.1</c> if the attribute is missing, empty, or whitespace ... </value>
/// <returns> ... or <c>0.0.1</c> if <paramref name="assembly" /> has no such attribute ... </returns>
internal static string GetInformationalVersion(Assembly assembly)
{
    ArgumentNullException.ThrowIfNull(assembly);
```

**Impact:**
- `0.0.1` and the rule behind it are written in three places, which will drift if the rule changes.
- The internal method has one caller, which passes `typeof(ShadeKitApp).Assembly`. The null guard and its test `GetInformationalVersion_NullAssembly_ThrowsArgumentNullException` therefore only protect against a case that cannot happen.

**Options:**
1. Document the rule once, on `GetInformationalVersion`. The property doc refers to it with `<see cref="GetInformationalVersion"/>`.
2. Optionally remove the null guard and its test.

### SIM-28 — The `0.0.1` fallback hides a version-stamping failure

- **File:** `src/CreativeCoders.ShadeKit.Cli/ShadeKitApp.cs:33`

```csharp
private const string FallbackInformationalVersion = "0.0.1";
```

**Impact:**
- The SDK always generates `AssemblyInformationalVersionAttribute` unless it is turned off, and GitVersion.MsBuild is referenced globally.
- So if stamping fails, the CLI reports a plausible fake version and writes it into `initializedWith` in `config.json`.

**Options:**
1. Fail the build when `InformationalVersion` is empty, for example with an MSBuild `<Error Condition=…>` in the CLI csproj. The fallback then has nothing left to do.
2. Keep it as it is. **Constraint:** this was decided on purpose (D-13, spec FR-7) and is listed here only for completeness.

---

## Tests (`tests/`)

### SIM-29 — Test helpers are copied again

- **Files:**
  - `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/Output/VersionTextRendererTests.cs:69-72`
  - `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/Versions/VersionCommandTests.cs:19, 77`
- **FACT:** the line-splitting expression appears 6 times in the integration tests (Version ×2, Workflow ×2, Feature, Init). `EnvelopeProperties` appears 3 times (Version, Feature, Workflow).

```csharp
private static readonly string[] EnvelopeProperties = ["ok", "data", "warnings", "error"];
...
private static IEnumerable<string> Lines(TestConsole console)
{
    return console.Output.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0);
}
```

**Impact:** the envelope field order is part of the JSON contract, but 3 test classes spell it out separately. The output normalisation is copied 6 times.

**Options:**
1. Add `EnvelopeProperties` and an extension `NonEmptyLines(this string output)` to the existing `Infrastructure/EnvelopeJson.cs`. Use them in the version tests now and switch the older tests later.
2. Start with only the new tests, and switch the old ones in a separate cleanup.

### SIM-30 — `CliContractTests` only checks a constant

- **File:** `tests/CreativeCoders.ShadeKit.Core.UnitTests/Versions/CliContractTests.cs:8-20`

```csharp
const int expectedContract = 1;
var contract = CliContract.Current;
contract.Should().Be(expectedContract);
```

**Impact:** the contract number `1` is fixed in three tests: `CliContractTests`, `VersionServiceTests.cs:43`, and `VersionCommandTests.cs:17`. This test only compares a `const` with its own literal value, so it adds nothing beyond the other two.

**Options:**
1. Delete `CliContractTests`, and move its `[Trait("Requirement", "cli-version-command:FR-3")]` to the literal check in `VersionServiceTests`.
2. Keep it if every FR is meant to have its own test class.

### SIM-31 — Three fallback tests that differ only in their input

- **File:** `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/ShadeKitAppTests.cs:25-65`

```csharp
[Fact] public void GetInformationalVersion_AssemblyWithoutAttribute_ReturnsFallbackVersion()  // null
[Fact] public void GetInformationalVersion_EmptyAttribute_ReturnsFallbackVersion()            // ""
[Fact] public void GetInformationalVersion_WhitespaceAttribute_ReturnsFallbackVersion()       // " \t "
```

**Impact:** about 25 lines of copy-paste. A change to the fallback check needs 3 edits.

**Options:**
1. Use one `[Theory]` with `[InlineData(null)]`, `[InlineData("")]`, and `[InlineData(" \t ")]`, named `GetInformationalVersion_MissingOrBlankAttribute_ReturnsFallbackVersion`.

### SIM-32 — `Version_OutsideGitRepository_Succeeds` repeats the JSON test

- **File:** `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/Versions/VersionCommandTests.cs:120-137` vs. `38-62`

```csharp
[Fact]
[Trait("Requirement", "cli-version-command:FR-6")]
public async Task Version_OutsideGitRepository_Succeeds()
{
    // TempDirectory sets GIT_CEILING_DIRECTORIES to its base, so the new directory is not inside any repository.
    using var directory = TempDirectory.Create();
    var result = await ShadeKitProcess.RunAsync(directory.Path, VersionCommand, JsonOption);
    ...
    Directory.EnumerateFileSystemEntries(directory.Path).Should().BeEmpty();
}
```

**Impact:** both tests run `version --json` as a child process in a fresh `TempDirectory`, which is already outside every repository. The second test adds only the check that the directory stays empty. It costs one extra process start per run on each OS (estimated 100–300 ms).

**Options:**
1. Move the empty-directory check into `Version_Json_…`, and give that test a second trait `cli-version-command:FR-6`.
2. Keep it if "one test per FR" is a deliberate rule.

---

## Documentation

### SIM-33 — The implementation report names a suppression that does not exist

- **File:** `docs/implementation/ci-build-pipeline.md:134, 203`
- **FACT:** there is no `CA1822` or `S2325` suppression anywhere in `src/`.

```markdown
- Deviations: CA1822 / S2325 suppressed on `VersionService.GetVersion` (kept as DI-injected instance method, D-8,
- `src/CreativeCoders.ShadeKit.Core/Versions/VersionService.cs` — CA1822 / S2325 suppression (D-8).
```

**Impact:** the report describes an earlier state. The interface (`IVersionService`) made the suppression unnecessary, but readers of the report look for something that is not there.

**Options:**
1. Fix both places: the suppression is no longer needed because `IVersionService` requires an instance member.

### SIM-34 — The CI pipeline is described in three places

- **Files:** `CLAUDE.md` (the new CI paragraph under Architecture), `README.md` (the CI table), `docs/implementation/ci-build-pipeline.md`

**Impact:** every workflow change has to update the workflow file, CLAUDE.md, and the README. The CLAUDE.md paragraph already restates details (job permissions, `timeout-minutes`) that can be read from the YAML.

**Options:**
1. Keep the README table as the description for humans. In CLAUDE.md, keep only the rules an agent must follow (job-level write permissions, `persist-credentials: false`, `timeout-minutes`, push only via `--exclusive`) and link to the README.
2. Leave it as it is, and add a line to the CLAUDE.md "Keep in sync" rules saying that workflow changes must also update the README and CLAUDE.md.

---

## Checked without findings

- **The CLI commands and Core services in the tracked diff:** the switch from concrete types to interfaces and the move of the docs to the interfaces (`<inheritdoc />`) is mechanical. Nothing was duplicated, and no special cases were added (but see SIM-26).
- **`ShadeKitConfig` to `BuildMetadata.Strip`:** this removes duplicated code.
- **CLI startup:** `GetInformationalVersion` reads the attribute once per process, in `CreateHost()`. Nothing new runs on the hot path, and there are no closures that keep large scopes alive.
- **`SmokeTestTask`:** it does not rebuild; it depends only on `Publish`. It has its own JSON parsing because `build/` is isolated from the repository's projects, which is justified.
- **`VersionCommandTests.ExpectedVersion`:** it reimplements the strip rule on purpose, as an independent check, so it was not counted as duplication.
- **`VersionOptions`:** it has the same shape as `StatusOptions` and `PlanApproveOptions`. CLAUDE.md requires one `*Options.cs` per command folder, so it is not a finding.
- **`build/Directory.Build.props` (empty) and `ShadeKitCore.slnx` with `<Build Project="false" />`:** both use the standard mechanism.
- **Release rebuild after `main`:** it is justified, because GitVersion gives a different version for the tag.

## Suggested order

1. **Highest leverage, low risk:** SIM-01 and SIM-02 together with SIM-05 (one reusable build workflow), then SIM-04 and SIM-03 (fewer duplicate runs).
2. **Fast fixes:** SIM-33, SIM-18, SIM-16, SIM-31.
3. **Need a decision or a change outside this repository:** SIM-11 and SIM-12 (where the release and push rules live), SIM-13 (CreativeCoders.CakeBuild), SIM-22 and SIM-25 (spec change), SIM-26 (CLAUDE.md rule).
