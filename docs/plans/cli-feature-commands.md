> **Spec:** docs/specs/cli-feature-commands.md @ uncommitted (written 2026-11-30)
> **Approved:** 2026-11-30
> **Plan set:** 1 of 1

# Development plan: `shade-kit feature …` commands

## 1. Summary

This plan implements the spec `docs/specs/cli-feature-commands.md`: the command group `shade-kit feature` with
`new` (text, file, or GitHub issue source), `current`, `set`, `list`, and `show`, the initial `feature.json`, the
pointer, and the documentation updates in README and concept. It has 18 tasks. Tasks #1–#6 build the Core
foundations (codes and preconditions, naming rules, git extension, GitHub issue reader, source detection, feature
store). Tasks #7–#14 build the services, one command at a time. Tasks #15–#17 add the CLI layer, and #18 updates the
documentation. The first task is #1: codes, exit-code mapping, the `config.json` reader, and the "initialised
repository" precondition that every later task uses.

## 2. Global Constraints

| # | Constraint | Source |
|---|---|---|
| 1 | Target framework `net10.0`; SDK `10.0.402` with `rollForward: patch` | `src/CreativeCoders.ShadeKit.Core/CreativeCoders.ShadeKit.Core.csproj:3`, `global.json:3` |
| 2 | "Warnings are errors (`TreatWarningsAsErrors`, `AnalysisLevel` latest-recommended, `EnforceCodeStyleInBuild`, SonarAnalyzer as a global package reference)." | `CLAUDE.md` Commands; `Directory.Packages.props:13` |
| 2a | SonarAnalyzer (`SonarAnalyzer.CSharp` 10.35.0.4138) runs in every project, including any project a task adds, through the `GlobalPackageReference` in `Directory.Packages.props`. No project adds its own `<PackageReference>` for it, and no task disables or suppresses Sonar rules without a recorded reason. | `Directory.Packages.props:13`; C-4 |
| 3 | "Central package management: versions go only in `Directory.Packages.props`, and `<PackageReference>` has no version." | `CLAUDE.md` Conventions; `Directory.Packages.props:4` |
| 4 | "`.editorconfig` sets LF line endings and requires `new Foo()` over the target-typed `new()`." | `CLAUDE.md` Conventions |
| 5 | "Public and internal APIs carry Microsoft-style XML documentation comments." | `CLAUDE.md` Conventions |
| 6 | "Services return an `Envelope<T>` (`Output/`) and do not throw for domain errors." IO failures surface as `FileOperationException` and become `io-error`. | `CLAUDE.md` Architecture |
| 7 | With `--json`, exactly one envelope on stdout and nothing else; exit codes only `0`, `1`, `2`. | spec FR-3; `CLAUDE.md` Architecture |
| 8 | Logic in `CreativeCoders.ShadeKit.Core`; only `CreativeCoders.ShadeKit.Cli` references `CreativeCoders.Cli.*`. | spec NFR-6 |
| 9 | Test names follow `Method_Condition_ExpectedResult`; the requirement goes into `[Trait("Requirement", "cli-feature-commands:<ID>")]`, not into the name. | `CLAUDE.md` Tests; C-3 |
| 10 | "To check what `init` does to files, use `InProcessInit`. Use `ShadeKitProcess` … only for the CLI contract: exit codes, stdout, and usage errors." The same split applies to the feature commands. | `CLAUDE.md` Tests |
| 11 | No git side effects (P7); writes only below `.shadekit/features/`; IDs and slugs are checked against the ID pattern before they become paths. | spec NFR-7, AC-26 |
| 12 | Files the commands create are UTF-8 without BOM, LF, JSON indented with 2 spaces and ending with a newline; `request.md` keeps the source content. | spec NFR-4 |
| 13 | The skills in `skills/` are not changed. | spec FR-62 |
| 14 | `gh` and the clock are only used through seams (`IGitHubIssueReader`, `TimeProvider`); no test calls GitHub. | spec NFR-8, NFR-9; C-1, C-2 |

## 3. Codebase Findings

**Build and test** (`CLAUDE.md` Commands; FACT): `dotnet build ShadeKitCore.slnx`, `dotnet test ShadeKitCore.slnx`,
one project with `dotnet test --project tests/<project>`, filters `--filter-class`, `--filter-method`,
`--filter-trait "Requirement=cli-feature-commands:FR-8"`. xUnit v3 on Microsoft.Testing.Platform (`global.json:6`).
There is no CI configuration (FACT: no `.github/` directory).

**Analyzers** (FACT, checked 2026-11-30): the repository has four projects (`src/CreativeCoders.ShadeKit.Core`,
`src/CreativeCoders.ShadeKit.Cli`, `tests/CreativeCoders.ShadeKit.Core.UnitTests`,
`tests/CreativeCoders.ShadeKit.Cli.IntegrationTests`; no other `*.csproj`). `SonarAnalyzer.CSharp` 10.35.0.4138 is a
`GlobalPackageReference` (`Directory.Packages.props:13`) and is resolved in the `obj/project.assets.json` of all four.
Nothing has to be added (C-4).

**Layering and entry points** (FACT):

- Composition root `src/CreativeCoders.ShadeKit.Cli/ShadeKitApp.cs:20` (`CreateHost()` registers `IGitClient`,
  `IFileSystem`, `ITemplateSource`, `InitService`, `IJsonOutput`, `CliInfo`, `IAnsiConsole`).
- `UsageErrorBoundary` (`Cli/UsageErrorBoundary.cs`) catches `NotAllArgumentsMatchException`,
  `RequiredArgumentMissingException`, `OptionParserException`, writes a `usage-error` envelope when `--json` is in the
  arguments, and maps any other host exit code to `2`.
- Commands are `[CliCommand([...])]` classes implementing `ICliCommand<TOptions>`; options classes use
  `[Options(AllArgsMustMatch = true)]` and `[OptionParameter("json", …)]` (`Cli/Init/InitCommand.cs`,
  `Cli/Init/InitOptions.cs`). `InitCommand` maps `envelope.Ok` to exit `0`/`1` only.
- The framework supports multi-segment commands with `[assembly: CliCommandGroup(["feature"], "…")]`
  (`AttributeTargets.Assembly`, `CreativeCoders.Cli.Core/CliCommandGroupAttribute.cs:8`), positional values with
  `[OptionValue(index)]`, and required options with `IsRequired` (`OptionBaseAttribute.cs:9`). Verified in the local
  clone of `CreativeCodersTeam/Core` (commit `e758e15`); the referenced package is 6.10.0
  (`Directory.Packages.props:17`). The implementation report of `init` notes the clone may not be at 6.10.0 (K-5), so
  Task #15 confirms the attributes against the package.

**Closest existing feature — `init`** (FACT): `Cli/Init/InitCommand.cs` + `InitOptions.cs` (command shape),
`Core/Init/InitService.cs` (locate repository → write → envelope; `FileOperationException` → `io-error`),
`Core/Init/InitData.cs` (data records), `Cli/Output/InitTextRenderer.cs` (Spectre text, warnings yellow, errors red),
`Core/Init/RepositoryLocator.cs` (`not-a-git-repo` / `bare-repo` / `inside-git-dir` / `git-not-found`).

**Files and JSON** (FACT): `Core/Files/RepositoryFiles.cs` offers `FileExists`, `FileOrDirectoryExists`,
`ReadAllBytes`, `CreateNew` (creates parent directories, `FileMode.CreateNew`, deletes an incomplete file),
`WriteAllBytes`; every call goes through `RepositoryLinkGuard.EnsureInsideRoot` and wraps IO failures in
`FileOperationException`. It has no directory listing and no directory delete. `ShadeKitJson.Serialize`
(`Core/Output/ShadeKitJson.cs`) writes camelCase, 2-space indented JSON with LF and a trailing newline; enums use the
camelCase naming policy. `config.json` is written with `ShadeKitJson` and `Utf8.StrictWithoutBom`
(`Core/Init/ShadeKitStructureWriter.cs:74`). Nothing reads `config.json` yet.

**Git** (FACT): `IGitClient` has `GetWorkingTreeRootAsync`, `IsBareRepositoryAsync`, `IsInsideGitDirAsync`
(`Core/Git/IGitClient.cs`). `GitCliClient` starts `git -C <dir> …` with redirected streams and closed stdin, and maps
`Win32Exception` to `GitNotFoundException` (`Core/Git/GitCliClient.cs`). There is no general process abstraction.

**Tests** (FACT):

- Two projects: `tests/CreativeCoders.ShadeKit.Core.UnitTests` (MockFileSystem, FakeItEasy, AwesomeAssertions) and
  `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests` (real git, Spectre.Console.Testing). Both reference no
  `Microsoft.Extensions.TimeProvider.Testing` yet; the version `10.11.0` is already in `Directory.Packages.props:24`,
  and `FakeTimeProvider.SetLocalTimeZone(TimeZoneInfo)` exists in that package.
- Naming example: `WriteAgentsMd_Missing_CreatesFileWithOnlySection` with `[Trait("Requirement", "FR-12")]`
  (`tests/…Core.UnitTests/Init/AgentFilesWriterTests.cs:28`); Arrange / Act / Assert comments.
- Test doubles: `TestDoubles/FakeGit.cs` (FakeItEasy `IGitClient`), `FaultyFileSystem.cs` (`FailOnWrite`,
  `FailOnContentWrite`), `FileSystemSnapshot.cs`, `FailingWriteStream.cs`.
- Integration infrastructure: `TempDirectory` (sets `GIT_CEILING_DIRECTORIES`), `TempGitRepository` (`CreateAsync`,
  `RunGitAsync`, `CommitAsync`, `PathOf`, `ReadBytesAsync`, `WriteAsync`; initial branch `main`), `InProcessInit`,
  `ShadeKitProcess` (runs `shade-kit.dll`), `GitStateSnapshot`, `EnvelopeJson` (`ErrorCode()` extension).
- FakeItEasy returns an empty string for unconfigured `Task<string?>` members, so `FakeGit` must configure the new
  git members explicitly.

**Mock boundaries:** today `IGitClient`, `IFileSystem`, `ITemplateSource`. New in this plan: `TimeProvider` (C-2),
`IGitHubIssueReader` (spec NFR-8), and the internal `IExternalCommandRunner` (lets `GhCliIssueReader` be unit-tested
without `gh`).

**Looked for and not found:** CI, a clock abstraction, a process abstraction, a JSON reader for `config.json`,
directory listing/deletion in `RepositoryFiles`, a test helper that writes feature folders.

**Noted, not in scope:** the `init` implementation report lists an open finding, "the `..`-through-a-link bypass of
the NFR-7 link guard (r2 F-1)" (`docs/implementation/cli-init-command.md:20`). The feature commands use the same
guard; this plan does not fix it.

## 4. Scope

**Covered:** FR-1…FR-25, FR-30…FR-33, FR-40…FR-44, FR-50, FR-51, FR-60…FR-62; NFR-1…NFR-9; AC-1…AC-30; IF-1…IF-6
(assigned by this plan, see Spec Feedback).

**Not in this plan:** nothing from the spec. The spec's own Out of Scope items (`feature drop`, skill changes,
`status`/`step`/`phase` commands, non-`github.com` trackers, stdin) stay out.

## 5. File Structure

Paths below `src/` and `tests/` are abbreviated: `Core/` = `src/CreativeCoders.ShadeKit.Core/`, `Cli/` =
`src/CreativeCoders.ShadeKit.Cli/`, `UT/` = `tests/CreativeCoders.ShadeKit.Core.UnitTests/`, `IT/` =
`tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/`.

| Path | Status | Responsibility | Tasks |
|---|---|---|---|
| `Core/Output/ShadeKitCodes.cs` | changed | new error and warning codes (IF-5) | #1 |
| `Core/Output/ShadeKitExitCodes.cs` | changed | `For(ShadeKitError?)` exit-code mapping | #1 |
| `Core/Config/ShadeKitConfigReader.cs` | new | reads and validates `config.json` (FR-20) | #1 |
| `Core/Features/InitializedRepository.cs` | new | repository root + files of an initialised repository, and its result type | #1 |
| `Core/Features/InitializedRepositoryLocator.cs` | new | FR-1 and FR-2 precondition for all feature services | #1 |
| `Core/Features/FeatureIds.cs` | new | ID pattern and ID composition (FR-6, FR-17) | #2 |
| `Core/Features/Slugs.cs` | new | slug from title, slug validation (FR-16) | #2 |
| `Core/Features/FeatureTitles.cs` | new | title from text / file, length limit (FR-14) | #2 |
| `Core/Git/IGitClient.cs` | changed | current branch and git user queries | #3 |
| `Core/Git/GitUser.cs` | new | `user.name` / `user.email` value pair | #3 |
| `Core/Git/GitCliClient.cs` | changed | implements the new queries; runs through `ExternalCommandRunner` | #3, #4 |
| `Core/Processes/IExternalCommandRunner.cs` | new | process seam and its result type | #4 |
| `Core/Processes/ExternalCommandRunner.cs` | new | starts a process with closed stdin | #4 |
| `Core/Processes/ExecutableNotFoundException.cs` | new | executable cannot be started | #4 |
| `Core/GitHub/GitHubIssueUrl.cs` | new | parse and canonicalise issue URLs (FR-8, R-4) | #4 |
| `Core/GitHub/GitHubIssue.cs` | new | issue and comment records | #4 |
| `Core/GitHub/IGitHubIssueReader.cs` | new | issue reader seam and its result type (IF-6) | #4 |
| `Core/GitHub/GhCliIssueReader.cs` | new | `gh auth status` + `gh issue view` (FR-10, C-1) | #4 |
| `Core/GitHub/IssueRequestRenderer.cs` | new | `request.md` for an issue (FR-13, IF-3) | #4 |
| `Core/Features/Sources/FeatureSourceKind.cs` | new | `Text`, `File`, `Issue` | #5 |
| `Core/Features/Sources/SourceDetector.cs` | new | source kind detection (FR-7, FR-8) | #5 |
| `Core/Features/Sources/FileSourceReader.cs` | new | read a file source with limits (FR-9, FR-12) | #5 |
| `Core/Features/Sources/RequestContent.cs` | new | `request.md` bytes for text (FR-11) | #5 |
| `Core/Files/RepositoryFiles.cs` | changed | `DirectoryExists`, `ListDirectories`, `ListFiles`, `DeleteDirectory` | #6 |
| `Core/Features/FeaturePaths.cs` | new | paths below `.shadekit/features/` | #6 |
| `Core/Features/FeatureDocument.cs` | new | `feature.json` model (IF-2, FR-23) | #6 |
| `Core/Features/FeatureStore.cs` | new | list, find, create (with rollback) features (FR-22, FR-41, FR-50) | #6 |
| `Core/Features/CurrentFeaturePointer.cs` | new | read and write `current-feature.json` | #6 |
| `Core/Features/CurrentFeatureResolver.cs` | new | branch → pointer → none (FR-30, FR-31) | #7 |
| `Core/Features/FeatureCurrentData.cs` | new | `data` of `feature current` (IF-4) | #7 |
| `Core/Features/FeatureCurrentService.cs` | new | `feature current` and `feature set` services | #7, #12 |
| `Core/Features/FeatureNewRequest.cs` | new | input of `feature new` | #8 |
| `Core/Features/FeatureNewData.cs` | new | `data` of `feature new` (IF-4) | #8 |
| `Core/Features/FeatureNewService.cs` | new | `feature new` orchestration | #8, #9, #10, #11 |
| `Core/Features/FeatureSetRequest.cs` | new | input of `feature set` | #12 |
| `Core/Features/FeatureSetData.cs` | new | `data` of `feature set` (IF-4) | #12 |
| `Core/Features/FeatureListRequest.cs` | new | input of `feature list` | #13 |
| `Core/Features/FeatureListFilter.cs` | new | `--phase` / `--active` parsing (FR-42) | #13 |
| `Core/Features/FeatureListData.cs` | new | `data` of `feature list` (IF-4) | #13 |
| `Core/Features/FeatureListService.cs` | new | `feature list` service | #13 |
| `Core/Features/FeatureShowRequest.cs` | new | input of `feature show` | #14 |
| `Core/Features/FeatureShowData.cs` | new | `data` of `feature show` (IF-4) | #14 |
| `Core/Features/FeatureShowService.cs` | new | `feature show` service | #14 |
| `Cli/Feature/FeatureCommandGroup.cs` | new | `[assembly: CliCommandGroup(["feature"], …)]` | #15 |
| `Cli/Feature/FeatureNewCommand.cs`, `FeatureNewOptions.cs` | new | `feature new` command | #15 |
| `Cli/Feature/FeatureCurrentCommand.cs`, `FeatureCurrentOptions.cs` | new | `feature current` command | #15 |
| `Cli/Feature/FeatureSetCommand.cs`, `FeatureSetOptions.cs` | new | `feature set` command | #15 |
| `Cli/Feature/FeatureListCommand.cs`, `FeatureListOptions.cs` | new | `feature list` command | #15 |
| `Cli/Feature/FeatureShowCommand.cs`, `FeatureShowOptions.cs` | new | `feature show` command | #15 |
| `Cli/ShadeKitApp.cs` | changed | registers feature services, `TimeProvider.System`, `GhCliIssueReader` | #15 |
| `Cli/Output/EnvelopeTextRenderer.cs` | new | shared warning and error lines (extracted from `InitTextRenderer`) | #15 |
| `Cli/Output/InitTextRenderer.cs` | changed | uses `EnvelopeTextRenderer` | #15 |
| `Cli/Output/FeatureTextRenderer.cs` | new | text output of the feature commands (FR-5) | #15, #17 |
| `UT/CreativeCoders.ShadeKit.Core.UnitTests.csproj` | changed | references `Microsoft.Extensions.TimeProvider.Testing` | #8 |
| `UT/Output/ShadeKitCodesTests.cs` | changed | feature code table | #1 |
| `UT/Output/ShadeKitExitCodesTests.cs` | new | exit-code mapping | #1 |
| `UT/Config/ShadeKitConfigReaderTests.cs` | new | FR-20 | #1 |
| `UT/Features/InitializedRepositoryLocatorTests.cs` | new | FR-1, FR-2 | #1 |
| `UT/Architecture/CoreArchitectureTests.cs` | new | NFR-6 | #1 |
| `UT/Features/FeatureIdsTests.cs` | new | FR-6, FR-17, NFR-7 | #2 |
| `UT/Features/SlugsTests.cs` | new | FR-16, AC-9 | #2 |
| `UT/Features/FeatureTitlesTests.cs` | new | FR-14, AC-3 | #2 |
| `UT/TestDoubles/FakeGit.cs` | changed | configures branch and user | #3 |
| `UT/GitHub/GitHubIssueUrlTests.cs` | new | FR-8 (URL part) | #4 |
| `UT/GitHub/GhCliIssueReaderTests.cs` | new | FR-10, IF-6 (gh part) | #4 |
| `UT/GitHub/IssueRequestRendererTests.cs` | new | FR-13, IF-3 | #4 |
| `UT/TestDoubles/FakeCommandRunner.cs` | new | scripted `IExternalCommandRunner` | #4 |
| `UT/Features/Sources/SourceDetectorTests.cs` | new | FR-7, FR-8 | #5 |
| `UT/Features/Sources/FileSourceReaderTests.cs` | new | FR-9, FR-12 | #5 |
| `UT/Features/Sources/RequestContentTests.cs` | new | FR-11 | #5 |
| `UT/TestDoubles/FeatureFolders.cs` | new | writes feature folders and pointers into a `MockFileSystem` | #6 |
| `UT/Features/FeatureDocumentTests.cs` | new | FR-23 | #6 |
| `UT/Features/FeatureDocumentJsonTests.cs` | new | IF-2 | #6 |
| `UT/Features/FeatureStoreTests.cs` | new | FR-22, FR-41, FR-50, NFR-4 | #6 |
| `UT/Features/CurrentFeatureResolverTests.cs` | new | FR-30, FR-31 | #7 |
| `UT/Features/FeatureCurrentServiceTests.cs` | new | FR-32 | #7 |
| `UT/Features/FeatureDataJsonTests.cs` | new | IF-4 per data type | #7, #8, #12, #13, #14 |
| `UT/TestDoubles/FakeIssueReader.cs` | new | FakeItEasy `IGitHubIssueReader` helpers | #8 |
| `UT/Features/FeatureNewServiceTests.cs` | new | FR-15, FR-18, FR-19, FR-21, FR-24, FR-25, FR-51 | #8, #9, #10, #11 |
| `UT/Features/FeatureNewIoErrorTests.cs` | new | AC-27 | #10 |
| `UT/Features/FeatureSetServiceTests.cs` | new | FR-6 (set), FR-33 | #12 |
| `UT/Features/FeaturePointerIoErrorTests.cs` | new | AC-28 | #12 |
| `UT/Features/FeatureListFilterTests.cs` | new | FR-42 | #13 |
| `UT/Features/FeatureListServiceTests.cs` | new | FR-40 | #13 |
| `UT/Features/FeatureShowServiceTests.cs` | new | FR-6 (show), FR-43, FR-44, NFR-1 | #14 |
| `IT/CreativeCoders.ShadeKit.Cli.IntegrationTests.csproj` | changed | references `Microsoft.Extensions.TimeProvider.Testing` | #7 |
| `IT/Git/GitCliClientTests.cs` | changed | IF-6 (git part) with real git | #3 |
| `IT/Infrastructure/InProcessFeature.cs` | new | feature services with real git and file system, `FakeTimeProvider`, fake issue reader | #7, #8, #11, #12, #13, #14 |
| `IT/Infrastructure/FeatureFixtures.cs` | new | initialised repository with git user; writes feature folders and pointers | #7 |
| `IT/Feature/FeatureCurrentTests.cs` | new | AC-17, AC-18 | #7 |
| `IT/Feature/FeatureNewTests.cs` | new | AC-1, AC-2, AC-5, AC-6, AC-7, AC-12, AC-13, AC-15, AC-16 | #8, #9, #10 |
| `IT/Feature/FeatureNewIssueTests.cs` | new | AC-4, AC-8, AC-10, AC-11, AC-30 | #11 |
| `IT/Feature/FeatureSetTests.cs` | new | AC-19 | #12 |
| `IT/Feature/FeatureListTests.cs` | new | AC-20, AC-21 | #13 |
| `IT/Feature/FeatureShowTests.cs` | new | AC-22 | #14 |
| `IT/Feature/FeatureCommandTests.cs` | new | IF-1, FR-3, FR-4, AC-14, AC-23, AC-24 | #15, #17 |
| `IT/Feature/FeatureRunGuaranteeTests.cs` | new | AC-26, AC-29, NFR-3 | #16 |
| `IT/Output/FeatureTextRendererTests.cs` | new | FR-5 | #17 |
| `README.md` | changed | Roadmap and command list (FR-60) | #18 |
| `docs/shade-kit-initial-concept.md` | changed | §3.1, §4.5, §6.6, §7 (FR-61) | #18 |

## 6. Tasks

Test names below are given as `<TestClass>.<TestMethod>`. Every test also carries
`[Trait("Requirement", "cli-feature-commands:<ID>")]` for the ID it verifies (C-3).

### Task #1 — Codes, exit codes, config reader, initialised-repository precondition

Goal: all feature services can locate an initialised repository, read `config.json`, report the new codes, and map
errors to exit codes (FR-1, FR-2, FR-3, FR-20, IF-5, NFR-6).
Depends on: none
Parallel with: #2, #3
Status: done

Consumes:
- `RepositoryLocator.LocateAsync(string startDirectory, CancellationToken)` (existing, `Core/Init/RepositoryLocator.cs`)
- `RepositoryFiles` (existing), `ShadeKitConfig` and `ShadeKitConfig.CreateDefault` (existing)

Provides:
- `ShadeKitCodes.NotInitialized`, `ConfigInvalid`, `UnsupportedSource`, `SourceFileNotFound`, `SourceInvalid`,
  `GhNotFound`, `GhAuthRequired`, `IssueReadFailed`, `GitUserMissing`, `FeatureExists`, `FeatureNotFound`,
  `FeatureInvalid`, `NoCurrentFeature`, `PointerInvalid`, `StalePointer`, `BranchOverridesPointer`, `PointerNotSet`
  (`const string`, values as in spec §6.5) — for all later tasks
- `ShadeKitExitCodes.For(ShadeKitError? error): int` (`null` → 0, `usage-error` → 2, any other → 1) — for #15
- `internal sealed record InitializedRepository(string Root, RepositoryFiles Files)` and
  `internal sealed record InitializedRepositoryResult(InitializedRepository? Repository, ShadeKitError? Error)` —
  for #7, #8, #12, #13, #14
- `internal sealed class InitializedRepositoryLocator(IGitClient git, IFileSystem fileSystem)` with
  `Task<InitializedRepositoryResult> LocateAsync(string startDirectory, CancellationToken cancellationToken)` — for
  #7, #8, #12, #13, #14
- `internal static class ShadeKitConfigReader` with `ConfigReadResult Read(RepositoryFiles files)` and
  `internal sealed record ConfigReadResult(ShadeKitConfig? Config, ShadeKitError? Error)` — for #9

Files: `Core/Output/ShadeKitCodes.cs`, `Core/Output/ShadeKitExitCodes.cs`, `Core/Config/ShadeKitConfigReader.cs`,
`Core/Features/InitializedRepository.cs`, `Core/Features/InitializedRepositoryLocator.cs`,
`UT/Output/ShadeKitCodesTests.cs`, `UT/Output/ShadeKitExitCodesTests.cs`, `UT/Config/ShadeKitConfigReaderTests.cs`,
`UT/Features/InitializedRepositoryLocatorTests.cs`, `UT/Architecture/CoreArchitectureTests.cs`

Verifies:
  FR-1  → unit       InitializedRepositoryLocatorTests.LocateAsync_RepositoryCheckFails_ReturnsLocatorError
  FR-2  → unit       InitializedRepositoryLocatorTests.LocateAsync_ShadeKitFolderOrConfigMissing_ReturnsNotInitialized
  FR-3  → unit       ShadeKitExitCodesTests.For_Error_ReturnsExitCodeOfErrorKind
  FR-20 → unit       ShadeKitConfigReaderTests.Read_ConfigContent_ReturnsConfigWithDefaultsOrConfigInvalid
  IF-5  → contract   ShadeKitCodesTests.Codes_FeatureCodeTable_MatchSpecifiedValues
  NFR-6 → automated  CoreArchitectureTests.CoreAssembly_ReferencedAssemblies_ExcludeCliFramework

Todos:
- [x] Test `InitializedRepositoryLocatorTests.LocateAsync_RepositoryCheckFails_ReturnsLocatorError` for FR-1 (theory: bare, inside `.git`, no repository, git missing via `FakeGit`) — failing
- [x] Test `InitializedRepositoryLocatorTests.LocateAsync_ShadeKitFolderOrConfigMissing_ReturnsNotInitialized` for FR-2 (message names `shade-kit init`) — failing
- [x] Test `ShadeKitExitCodesTests.For_Error_ReturnsExitCodeOfErrorKind` for FR-3 — failing
- [x] Test `ShadeKitConfigReaderTests.Read_ConfigContent_ReturnsConfigWithDefaultsOrConfigInvalid` for FR-20 (rows: invalid JSON, array, missing/2 `schemaVersion`, wrong field type, missing `defaultProfile` → `feature`, missing `trackers` → `gh`, unknown field ignored) — failing
- [x] Test `ShadeKitCodesTests.Codes_FeatureCodeTable_MatchSpecifiedValues` for IF-5 (code, kind, exit per spec §6.5) — failing
- [x] Test `CoreArchitectureTests.CoreAssembly_ReferencedAssemblies_ExcludeCliFramework` for NFR-6 — failing
- [x] Add the codes and `ShadeKitExitCodes.For`
- [x] Implement `ShadeKitConfigReader` with `System.Text.Json` (`JsonDocument`); `defaultProfile` validity is checked by #9, not here
- [x] Implement `InitializedRepositoryLocator` on top of `RepositoryLocator` (FR-1) plus the existence check of `.shadekit/config.json` (FR-2)
- [x] XML documentation for all new types and members

Done when: all six tests pass, build and full test run green.

### Task #2 — Naming rules: IDs, slugs, titles

Goal: pure functions for the ID pattern, ID composition, slug derivation, and title derivation (FR-6, FR-14, FR-16,
FR-17, AC-3, AC-9, NFR-7).
Depends on: none
Parallel with: #1, #3, #4
Status: done

Consumes: none

Provides:
- `internal static class FeatureIds`: `bool IsValid(string? value)` (ID pattern `^[a-z0-9]+(-[a-z0-9]+)*$`),
  `string ForIssue(string prefix, int number, string slug)`, `string ForTimestamp(DateTimeOffset localTime, string slug)`
  — for #6, #8, #11, #12, #14
- `internal static class Slugs`: `const int MaxLength = 40`, `string FromTitle(string title)`,
  `bool IsValid(string? slug)` — for #9
- `internal static class FeatureTitles`: `const int MaxLength = 100`, `string FromText(string text)`,
  `string FromFile(string content, string fileName)`, `string Limit(string title)` — for #8, #11

Files: `Core/Features/FeatureIds.cs`, `Core/Features/Slugs.cs`, `Core/Features/FeatureTitles.cs`,
`UT/Features/FeatureIdsTests.cs`, `UT/Features/SlugsTests.cs`, `UT/Features/FeatureTitlesTests.cs`

Verifies:
  FR-6  → unit       FeatureIdsTests.IsValid_Value_MatchesIdPattern
  FR-14 → unit       FeatureTitlesTests.FromText_Text_ReturnsFirstNonEmptyLineWithoutHashesAndLimited
  FR-16 → unit       SlugsTests.FromTitle_Title_AppliesSlugRules
  FR-17 → unit       FeatureIdsTests.ForIssueAndForTimestamp_Input_ComposeSpecifiedFormat
  AC-3  → unit       FeatureTitlesTests.FromFile_NoLevelOneHeading_FallsBackToFirstLineThenFileName
  AC-9  → unit       SlugsTests.FromTitle_UmlautsPunctuationAndLongTitles_ReturnExpectedSlugs
  NFR-7 → automated  FeatureIdsTests.IsValid_PathTraversalValues_ReturnsFalse

Todos:
- [x] Test `FeatureIdsTests.IsValid_Value_MatchesIdPattern` for FR-6 — failing
- [x] Test `FeatureTitlesTests.FromText_Text_ReturnsFirstNonEmptyLineWithoutHashesAndLimited` for FR-14 — failing
- [x] Test `SlugsTests.FromTitle_Title_AppliesSlugRules` for FR-16 (one row per rule 1–5) — failing
- [x] Test `FeatureIdsTests.ForIssueAndForTimestamp_Input_ComposeSpecifiedFormat` for FR-17 — failing
- [x] Test `FeatureTitlesTests.FromFile_NoLevelOneHeading_FallsBackToFirstLineThenFileName` for AC-3 — failing
- [x] Test `SlugsTests.FromTitle_UmlautsPunctuationAndLongTitles_ReturnExpectedSlugs` for AC-9 — failing
- [x] Test `FeatureIdsTests.IsValid_PathTraversalValues_ReturnsFalse` for NFR-7 (`..`, `../x`, `a/b`, `a\b`, empty, upper case) — failing
- [x] Implement `FeatureIds` with a source-generated `Regex` (`[GeneratedRegex]`)
- [x] Implement `Slugs.FromTitle`: German umlaut mapping, then `NormalizationForm.FormD` and dropping non-spacing marks, then the run/trim/cut rules
- [x] Implement `FeatureTitles`; `Limit` cuts at 100 text elements (`StringInfo`), so no surrogate pair is split (G-10)
- [x] XML documentation

Done when: all seven tests pass, build and full test run green.

### Task #3 — Git client: current branch and git user

Goal: `IGitClient` answers the current branch and the git user (IF-6, git part).
Depends on: none
Parallel with: #1, #2, #5, #6
Status: done

Consumes: `GitCliClient` (existing)

Provides:
- `Task<string?> IGitClient.GetCurrentBranchAsync(string directory, CancellationToken cancellationToken = default)`
  (`git -C <dir> symbolic-ref --quiet --short HEAD`; `null` for a detached HEAD) — for #7
- `Task<GitUser> IGitClient.GetUserAsync(string directory, CancellationToken cancellationToken = default)`
  (`git -C <dir> config --get user.name` / `user.email`; missing or empty → `null`) — for #9
- `public sealed record GitUser(string? Name, string? Email)` — for #9
- `FakeGit` with branch and user configured: `FakeGit.InWorkTree(string root, string? branch = null, GitUser? user = null)`
  (default user `new GitUser("Test User", "test@example.invalid")`) — for #7–#14

Files: `Core/Git/IGitClient.cs`, `Core/Git/GitUser.cs`, `Core/Git/GitCliClient.cs`, `UT/TestDoubles/FakeGit.cs`,
`IT/Git/GitCliClientTests.cs`

Verifies:
  IF-6 → contract   GitCliClientTests.GetCurrentBranchAsync_BranchOrDetachedHead_ReturnsShortNameOrNull
  IF-6 → contract   GitCliClientTests.GetUserAsync_ConfiguredOrEmptyValues_ReturnsValuesOrNull

Todos:
- [x] Test `GitCliClientTests.GetCurrentBranchAsync_BranchOrDetachedHead_ReturnsShortNameOrNull` for IF-6 (real git: `main` on a fresh repository, `feature/gh-142-x` after `checkout -b`, `null` after a commit and `checkout --detach`) — failing
- [x] Test `GitCliClientTests.GetUserAsync_ConfiguredOrEmptyValues_ReturnsValuesOrNull` for IF-6 (local values set; local values set to empty string → `null`, so the developer's global config does not leak in) — failing
- [x] Add the members to `IGitClient` and `GitUser`
- [x] Implement them in `GitCliClient` (exit code ≠ 0 → `null`)
- [x] Update `FakeGit` so every fake configures branch and user (FakeItEasy would return `""` otherwise)
- [x] XML documentation

Done when: both tests pass, existing `GitCliClientTests` and all other tests green.

### Task #4 — GitHub issue reader and issue rendering

Goal: read an issue through `gh` and render it into `request.md` (FR-8 URL part, FR-10, FR-13, IF-3, IF-6 gh part,
NFR-8).
Depends on: #1
Parallel with: #2
Status: done

Consumes: `ShadeKitCodes.GhNotFound`, `GhAuthRequired`, `IssueReadFailed`, `UnsupportedSource` — from #1

Provides:
- `internal interface IExternalCommandRunner` with
  `Task<ExternalCommandResult> RunAsync(string executable, IReadOnlyList<string> arguments, CancellationToken cancellationToken)`;
  `internal sealed record ExternalCommandResult(int ExitCode, string StandardOutput, string StandardError)`;
  `internal sealed class ExternalCommandRunner : IExternalCommandRunner`; `ExecutableNotFoundException` — internal
- `public sealed record GitHubIssueUrl(string Owner, string Repository, int Number)` with
  `static bool TryParse(string value, out GitHubIssueUrl? url)` and `string Canonical` — for #5, #11
- `public sealed record GitHubIssue(string Title, string Body, string Url, IReadOnlyList<GitHubIssueComment> Comments)`,
  `public sealed record GitHubIssueComment(string Author, string CreatedAt, string Body)` — for #11
- `public interface IGitHubIssueReader` with
  `Task<IssueReadResult> ReadAsync(GitHubIssueUrl url, CancellationToken cancellationToken)` and
  `public sealed record IssueReadResult(GitHubIssue? Issue, ShadeKitError? Error)` — for #8, #11, #15
- `public sealed class GhCliIssueReader : IGitHubIssueReader` (public ctor `GhCliIssueReader()`, internal ctor
  `GhCliIssueReader(IExternalCommandRunner runner, string ghExecutable)`) — for #15
- `internal static class IssueRequestRenderer` with `byte[] Render(GitHubIssue issue, GitHubIssueUrl url)` — for #11

Files: `Core/Processes/IExternalCommandRunner.cs`, `Core/Processes/ExternalCommandRunner.cs`,
`Core/Processes/ExecutableNotFoundException.cs`, `Core/Git/GitCliClient.cs`, `Core/GitHub/GitHubIssueUrl.cs`,
`Core/GitHub/GitHubIssue.cs`, `Core/GitHub/IGitHubIssueReader.cs`, `Core/GitHub/GhCliIssueReader.cs`,
`Core/GitHub/IssueRequestRenderer.cs`, `UT/GitHub/GitHubIssueUrlTests.cs`, `UT/GitHub/GhCliIssueReaderTests.cs`,
`UT/GitHub/IssueRequestRendererTests.cs`, `UT/TestDoubles/FakeCommandRunner.cs`

Verifies:
  FR-8  → unit       GitHubIssueUrlTests.TryParse_Value_AcceptsOnlyGitHubIssueUrlsAndCanonicalizes
  FR-10 → unit       GhCliIssueReaderTests.ReadAsync_GhFailures_MapToSpecifiedCodes
  FR-13 → unit       IssueRequestRendererTests.Render_IssueWithComments_WritesTitleSourceBodyAndCommentsInOrder
  IF-3  → contract   IssueRequestRendererTests.Render_IssueWithoutComments_MatchesSpecifiedFormatExactly
  IF-6  → contract   GhCliIssueReaderTests.ReadAsync_AuthenticatedGh_RunsSpecifiedCommandsAndParsesJson
  NFR-8 → manual     Review: `Process.Start` appears only in `ExternalCommandRunner`; `gh` is reached only through `IGitHubIssueReader` — reviewer

Todos:
- [x] Test `GitHubIssueUrlTests.TryParse_Value_AcceptsOnlyGitHubIssueUrlsAndCanonicalizes` for FR-8 (host case, trailing `/`, query, fragment, `http://`, `/pull/7`, other host) — failing
- [x] Test `GhCliIssueReaderTests.ReadAsync_GhFailures_MapToSpecifiedCodes` for FR-10 (executable missing → `gh-not-found`; `auth status` exit 1 → `gh-auth-required` naming `gh auth login`; `issue view` exit 1 → `issue-read-failed` with stderr) — failing
- [x] Test `IssueRequestRendererTests.Render_IssueWithComments_WritesTitleSourceBodyAndCommentsInOrder` for FR-13 — failing
- [x] Test `IssueRequestRendererTests.Render_IssueWithoutComments_MatchesSpecifiedFormatExactly` for IF-3 (byte-exact against spec §6.3) — failing
- [x] Test `GhCliIssueReaderTests.ReadAsync_AuthenticatedGh_RunsSpecifiedCommandsAndParsesJson` for IF-6 (arguments `auth status --hostname github.com`, then `issue view <canonical> --json title,body,comments,url`) — failing
- [x] Manual check NFR-8 noted for the review
- [x] Extract `ExternalCommandRunner` from `GitCliClient` (closed stdin, UTF-8, kill on cancel); `GitCliClient` keeps its public constructor and maps `ExecutableNotFoundException` to `GitNotFoundException` (existing `GitCliClientTests` stay unchanged and green)
- [x] Implement `GitHubIssueUrl`, `GhCliIssueReader` (C-1), `IssueRequestRenderer`; comment author is `author.login`, `createdAt` as `gh` returns it
- [x] Add `FakeCommandRunner` (scripted results per executable + arguments)
- [x] XML documentation

Done when: all five automated tests pass, build and full test run green.

### Task #5 — Source detection and request content

Goal: decide the source kind and produce the `request.md` bytes for text and file sources (FR-7, FR-8, FR-9, FR-11,
FR-12).
Depends on: #1, #4
Parallel with: #3
Status: done

Consumes:
- `GitHubIssueUrl.TryParse` — from #4
- `ShadeKitCodes.UsageError`, `UnsupportedSource`, `SourceFileNotFound`, `SourceInvalid` — from #1

Provides:
- `public enum FeatureSourceKind { Text, File, Issue }` — for #6, #8
- `internal static class SourceDetector` with
  `SourceDetection Detect(string value, IFileSystem fileSystem, string currentDirectory)` and
  `internal sealed record SourceDetection(FeatureSourceKind? Kind, string? FilePath, GitHubIssueUrl? IssueUrl, ShadeKitError? Error)`
  (`FilePath` is the full path) — for #8, #11
- `internal static class FileSourceReader` with `FileSourceResult Read(IFileSystem fileSystem, string fullPath)` and
  `internal sealed record FileSourceResult(byte[]? Content, string? Text, ShadeKitError? Error)` — for #8
- `internal static class RequestContent` with `byte[] FromText(string text)` — for #8

Files: `Core/Features/Sources/FeatureSourceKind.cs`, `Core/Features/Sources/SourceDetector.cs`,
`Core/Features/Sources/FileSourceReader.cs`, `Core/Features/Sources/RequestContent.cs`,
`UT/Features/Sources/SourceDetectorTests.cs`, `UT/Features/Sources/FileSourceReaderTests.cs`,
`UT/Features/Sources/RequestContentTests.cs`

Verifies:
  FR-7  → unit   SourceDetectorTests.Detect_EmptyOrWhitespace_ReturnsUsageError
  FR-8  → unit   SourceDetectorTests.Detect_Value_FollowsSpecifiedOrder
  FR-9  → unit   FileSourceReaderTests.Read_TooLargeOrInvalidUtf8_ReturnsSourceInvalid
  FR-11 → unit   RequestContentTests.FromText_Text_KeepsTextAndEndsWithLineBreak
  FR-12 → unit   FileSourceReaderTests.Read_ValidFile_ReturnsExactBytesIncludingBom

Todos:
- [x] Test `SourceDetectorTests.Detect_EmptyOrWhitespace_ReturnsUsageError` for FR-7 — failing
- [x] Test `SourceDetectorTests.Detect_Value_FollowsSpecifiedOrder` for FR-8 (rows: issue URL, other URL, `http://`, existing relative and absolute file, existing directory, missing `.md`/`.TXT`, multi-line text, single word) — failing
- [x] Test `FileSourceReaderTests.Read_TooLargeOrInvalidUtf8_ReturnsSourceInvalid` for FR-9 (1 MiB + 1 byte; invalid UTF-8; exactly 1 MiB accepted) — failing
- [x] Test `RequestContentTests.FromText_Text_KeepsTextAndEndsWithLineBreak` for FR-11 (CRLF inside kept; LF appended only when missing) — failing
- [x] Test `FileSourceReaderTests.Read_ValidFile_ReturnsExactBytesIncludingBom` for FR-12 (R-6) — failing
- [x] Implement the four types; UTF-8 check with `new UTF8Encoding(false, throwOnInvalidBytes: true)`
- [x] XML documentation

Done when: all five tests pass, build and full test run green.

### Task #6 — Feature document, store, and pointer file

Goal: the `feature.json` model, reading and listing features, creating a feature folder with rollback, and the
pointer file (IF-2, FR-22, FR-23, FR-41, FR-50, NFR-4).
Depends on: #1, #2, #5
Parallel with: #3
Status: done

Consumes:
- `FeatureIds.IsValid` — from #2
- `FeatureSourceKind` — from #5
- `ShadeKitCodes.FeatureInvalid` — from #1; `RepositoryFiles`, `ShadeKitJson`, `Utf8.StrictWithoutBom` (existing)

Provides:
- `RepositoryFiles.DirectoryExists(string relativePath): bool`, `ListDirectories(string relativePath): IReadOnlyList<string>`
  (names, ordinal), `ListFiles(string relativePath): IReadOnlyList<string>` (recursive, repository-relative with `/`,
  ordinal), `DeleteDirectory(string relativePath): void` (recursive) — for #6, #14
- `internal static class FeaturePaths`: `FeaturesDirectory = ".shadekit/features"`, `PointerFile =
  ".shadekit/features/current-feature.json"`, `FeatureDirectory(string id)`, `FeatureFile(string id)`,
  `RequestFile(string id)` — for #7–#14
- `public sealed record FeatureDocument(int SchemaVersion, string Id, string Title, string Profile, FeatureSourceRecord Source, DateTimeOffset CreatedAt, FeatureActor CreatedBy, string Phase, IReadOnlyList<string> CompletedSteps, bool PlanApproved, IReadOnlyList<JsonElement> History)`
  with `static FeatureDocument CreateNew(string id, string title, string profile, FeatureSourceKind kind, string? sourceValue, DateTimeOffset createdAt, FeatureActor createdBy)`
  (seconds precision); `public sealed record FeatureSourceRecord(string Kind, string? Value)`;
  `public sealed record FeatureActor(string Name, string Email)` — for #8
- `internal sealed record StoredFeature(string Id, string Title, string Profile, string Phase, string CreatedAt, DateTimeOffset CreatedAtInstant, FeatureSourceRecord? Source, JsonObject Content)`
- `internal enum FeatureLookupStatus { Found, NotFound, Invalid }`; `internal sealed record FeatureLookup(StoredFeature? Feature, FeatureLookupStatus Status)`
- `internal sealed class FeatureStore(RepositoryFiles files)`: `FeatureListing List()` with
  `internal sealed record FeatureListing(IReadOnlyList<StoredFeature> Features, IReadOnlyList<ShadeKitWarning> Warnings)`;
  `FeatureLookup Find(string id)`; `bool FolderExists(string id)`;
  `IReadOnlyList<string> Create(FeatureDocument document, byte[] request)` (writes `request.md` then `feature.json`;
  on `FileOperationException` deletes the folder best effort and rethrows) — for #7, #8, #11, #13, #14
- `internal static class CurrentFeaturePointer`: `PointerRead Read(RepositoryFiles files)` with
  `internal sealed record PointerRead(string? Id, ShadeKitWarning? Warning)` (missing file → no ID, no warning;
  invalid → `pointer-invalid`); `void Write(RepositoryFiles files, string id)` — for #7, #10, #12
- `UT/TestDoubles/FeatureFolders`: `WriteFeature(MockFileSystem fs, string root, string id, string phase = "new", string createdAt = "2026-11-29T14:15:00+01:00", string? issueUrl = null)`,
  `WriteRaw(MockFileSystem fs, string root, string id, string featureJson)`, `WritePointer(MockFileSystem fs, string root, string content)` — for #7–#14

Files: `Core/Files/RepositoryFiles.cs`, `Core/Features/FeaturePaths.cs`, `Core/Features/FeatureDocument.cs`,
`Core/Features/FeatureStore.cs`, `Core/Features/CurrentFeaturePointer.cs`, `UT/TestDoubles/FeatureFolders.cs`,
`UT/Features/FeatureDocumentTests.cs`, `UT/Features/FeatureDocumentJsonTests.cs`, `UT/Features/FeatureStoreTests.cs`

Verifies:
  IF-2  → contract   FeatureDocumentJsonTests.Serialize_NewFeature_MatchesSpecifiedShape
  FR-22 → unit       FeatureStoreTests.Create_NewFeature_WritesRequestAndFeatureJsonBelowFeatureFolder
  FR-23 → unit       FeatureDocumentTests.CreateNew_SourceKinds_SetsInitialStateAndSourceValue
  FR-41 → unit       FeatureStoreTests.List_InvalidFolders_SkipsThemWithFeatureInvalidWarning
  FR-50 → unit       FeatureStoreTests.Create_WriteFails_RemovesFolderCreatedInThisRun
  NFR-4 → automated  FeatureStoreTests.Create_NewFeature_WritesJsonUtf8WithoutBomIndentedWithLf

Todos:
- [x] Test `FeatureDocumentJsonTests.Serialize_NewFeature_MatchesSpecifiedShape` for IF-2 (field names and order as spec §6.2, `history` `[]`, `source.value` `null` for text) — failing
- [x] Test `FeatureStoreTests.Create_NewFeature_WritesRequestAndFeatureJsonBelowFeatureFolder` for FR-22 — failing
- [x] Test `FeatureDocumentTests.CreateNew_SourceKinds_SetsInitialStateAndSourceValue` for FR-23 — failing
- [x] Test `FeatureStoreTests.List_InvalidFolders_SkipsThemWithFeatureInvalidWarning` for FR-41 (rows: no `feature.json`, broken JSON, `schemaVersion` 2, missing field, `id` ≠ folder, unparseable `createdAt`, folder name not matching the ID pattern; files `current-feature.json` and `.gitkeep` ignored) — failing
- [x] Test `FeatureStoreTests.Create_WriteFails_RemovesFolderCreatedInThisRun` for FR-50 (`FaultyFileSystem.FailOnWrite`) — failing
- [x] Test `FeatureStoreTests.Create_NewFeature_WritesJsonUtf8WithoutBomIndentedWithLf` for NFR-4 — failing
- [x] Extend `RepositoryFiles` (all through the link guard and `FileOperationException`)
- [x] Implement `FeaturePaths`, `FeatureDocument`, `FeatureStore`, `CurrentFeaturePointer` (pointer JSON `{ "schemaVersion": 1, "id": "…" }` via `ShadeKitJson`)
- [x] Add `FeatureFolders` test helper
- [x] XML documentation

Done when: all six tests pass, build and full test run green.

### Task #7 — Current feature: resolver and `feature current`

Goal: resolve the current feature (branch → pointer → none) and return it as `feature current` data (FR-30, FR-31,
FR-32, AC-17, AC-18, IF-4 current).
Depends on: #1, #3, #6
Parallel with: —
Status: done

Consumes:
- `InitializedRepositoryLocator.LocateAsync` — from #1
- `IGitClient.GetCurrentBranchAsync`, `FakeGit.InWorkTree(root, branch, user)` — from #3
- `FeatureStore.Find`, `CurrentFeaturePointer.Read`, `FeatureFolders` — from #6

Provides:
- `public enum ResolvedBy { Branch, Pointer, None }` (serialised `branch` / `pointer` / `none`)
- `internal sealed record CurrentFeatureResolution(StoredFeature? Feature, ResolvedBy ResolvedBy, string? BranchFeatureId, IReadOnlyList<ShadeKitWarning> Warnings)`
  (`BranchFeatureId` is the ID the branch resolved to, if any)
- `internal sealed class CurrentFeatureResolver(IGitClient git)` with
  `Task<CurrentFeatureResolution> ResolveAsync(InitializedRepository repository, FeatureStore store, CancellationToken cancellationToken)`
  — for #8, #10, #12, #13, #14
- `public sealed record FeatureSummary(string Id, string Title, string Profile, string Phase)`;
  `public sealed record FeatureCurrentData(FeatureSummary? Feature, ResolvedBy ResolvedBy)`
- `public sealed class FeatureCurrentService(IGitClient git, IFileSystem fileSystem)` with
  `Task<Envelope<FeatureCurrentData>> GetCurrentAsync(string startDirectory, CancellationToken cancellationToken = default)`
  — for #15
- `IT/Infrastructure/InProcessFeature` (real `GitCliClient`, `FileSystem`, `FakeTimeProvider`, fake
  `IGitHubIssueReader`): `static Task<Envelope<FeatureCurrentData>> CurrentAsync(string startDirectory)` — for #8–#14
- `IT/Infrastructure/FeatureFixtures`: `Task<TempGitRepository> CreateInitializedRepositoryAsync()` (runs
  `InProcessInit`, sets local `user.name` / `user.email`), `WriteFeatureAsync(TempGitRepository repository, string id, string phase = "new", string createdAt = …)`,
  `WritePointerAsync(TempGitRepository repository, string content)` — for #8–#16

Files: `Core/Features/CurrentFeatureResolver.cs`, `Core/Features/FeatureCurrentData.cs`,
`Core/Features/FeatureCurrentService.cs`, `UT/Features/CurrentFeatureResolverTests.cs`,
`UT/Features/FeatureCurrentServiceTests.cs`, `UT/Features/FeatureDataJsonTests.cs`,
`IT/CreativeCoders.ShadeKit.Cli.IntegrationTests.csproj`, `IT/Infrastructure/InProcessFeature.cs`,
`IT/Infrastructure/FeatureFixtures.cs`, `IT/Feature/FeatureCurrentTests.cs`

Verifies:
  FR-30 → unit         CurrentFeatureResolverTests.ResolveAsync_BranchPointerOrNone_FollowsSpecifiedOrder
  FR-31 → unit         CurrentFeatureResolverTests.ResolveAsync_InvalidOrStalePointer_WarnsAndResolvesNone
  FR-32 → unit         FeatureCurrentServiceTests.GetCurrentAsync_NoCurrentFeature_ReturnsOkWithNullFeature
  AC-17 → acceptance   FeatureCurrentTests.Current_BranchNamesFeature_BranchWinsOverPointerUnlessDetached
  AC-18 → acceptance   FeatureCurrentTests.Current_StaleOrBrokenPointer_ReturnsNoneWithWarning
  IF-4  → contract     FeatureDataJsonTests.Serialize_FeatureCurrentData_MatchesSpecifiedShape

Todos:
- [x] Test `CurrentFeatureResolverTests.ResolveAsync_BranchPointerOrNone_FollowsSpecifiedOrder` for FR-30 (rows: `feature/<id>` valid, branch segment not matching the pattern, branch to missing feature → pointer, detached → pointer, nothing → none) — failing
- [x] Test `CurrentFeatureResolverTests.ResolveAsync_InvalidOrStalePointer_WarnsAndResolvesNone` for FR-31 — failing
- [x] Test `FeatureCurrentServiceTests.GetCurrentAsync_NoCurrentFeature_ReturnsOkWithNullFeature` for FR-32 — failing
- [x] Test `FeatureCurrentTests.Current_BranchNamesFeature_BranchWinsOverPointerUnlessDetached` for AC-17 — failing
- [x] Test `FeatureCurrentTests.Current_StaleOrBrokenPointer_ReturnsNoneWithWarning` for AC-18 — failing
- [x] Test `FeatureDataJsonTests.Serialize_FeatureCurrentData_MatchesSpecifiedShape` for IF-4 (both forms of spec §6.4) — failing
- [x] Implement `CurrentFeatureResolver`, `FeatureCurrentData`, `FeatureCurrentService.GetCurrentAsync`
- [x] Add `Microsoft.Extensions.TimeProvider.Testing` to the integration test project; add `InProcessFeature` and `FeatureFixtures`
- [x] XML documentation

Done when: all six tests pass, build and full test run green.

### Task #8 — `feature new`: text and file sources

Goal: `feature new` creates a feature from text or a file, with all checks before the first write (AC-1, AC-2, AC-5,
AC-6, AC-7, FR-21, IF-4 new).
Depends on: #1, #2, #3, #4, #5, #6, #7
Parallel with: —
Status: done

Consumes:
- `InitializedRepositoryLocator`, `ShadeKitConfigReader` — from #1; `FeatureIds`, `FeatureTitles`, `Slugs.FromTitle` — from #2
- `IGitClient.GetUserAsync`, `GitUser` — from #3 (`createdBy`)
- `SourceDetector`, `FileSourceReader`, `RequestContent`, `FeatureSourceKind` — from #5
- `FeatureDocument.CreateNew`, `FeatureStore.Create`, `FeaturePaths` — from #6
- `CurrentFeatureResolver.ResolveAsync`, `ResolvedBy`, `InProcessFeature`, `FeatureFixtures` — from #7
- `IGitHubIssueReader` — from #4 (constructor only; issues are wired in #11)

Provides:
- `public sealed record FeatureNewRequest(string StartDirectory, string Source, string? Title, string? Slug, string? Profile)`
- `public sealed record CurrentFeatureRef(string? Id, ResolvedBy ResolvedBy)`;
  `public sealed record FeatureNewData(string Id, string Title, string Profile, FeatureSourceKind SourceKind, string Path, IReadOnlyList<string> Files, string SuggestedBranch, CurrentFeatureRef Current)`
- `public sealed class FeatureNewService(IGitClient git, IFileSystem fileSystem, IGitHubIssueReader issueReader, TimeProvider timeProvider)`
  with `Task<Envelope<FeatureNewData>> CreateAsync(FeatureNewRequest request, CancellationToken cancellationToken = default)`
  — for #9, #10, #11, #15
- `InProcessFeature.NewAsync(FeatureNewRequest request, FakeTimeProvider? time = null, IGitHubIssueReader? issueReader = null)` — for #9–#16
- `UT/TestDoubles/FakeIssueReader`: `NotCalled()`, `Returns(GitHubIssue issue)`, `Fails(ShadeKitError error)` — for #11

Files: `Core/Features/FeatureNewRequest.cs`, `Core/Features/FeatureNewData.cs`, `Core/Features/FeatureNewService.cs`,
`UT/CreativeCoders.ShadeKit.Core.UnitTests.csproj`, `UT/TestDoubles/FakeIssueReader.cs`,
`UT/Features/FeatureNewServiceTests.cs`, `UT/Features/FeatureDataJsonTests.cs`, `IT/Infrastructure/InProcessFeature.cs`,
`IT/Feature/FeatureNewTests.cs`

Verifies:
  AC-1  → acceptance   FeatureNewTests.New_TextSource_CreatesFeatureFolderWithRequestAndFeatureJson
  AC-2  → acceptance   FeatureNewTests.New_MarkdownFile_CopiesFileAndUsesHeadingAsTitle
  AC-5  → acceptance   FeatureNewTests.New_NonIssueUrl_FailsWithUnsupportedSourceAndWritesNothing
  AC-6  → acceptance   FeatureNewTests.New_MissingFileOrDirectory_FailsWithSourceCodeAndWritesNothing
  AC-7  → acceptance   FeatureNewTests.New_OversizedOrInvalidUtf8File_FailsWithSourceInvalidAndWritesNothing
  FR-21 → unit         FeatureNewServiceTests.CreateAsync_AnyCheckFails_LeavesFileSystemUnchanged
  IF-4  → contract     FeatureDataJsonTests.Serialize_FeatureNewData_MatchesSpecifiedShape

Todos:
- [x] Test `FeatureNewTests.New_TextSource_CreatesFeatureFolderWithRequestAndFeatureJson` for AC-1 (`FakeTimeProvider` at 2026-11-29 14:15 with a fixed local time zone) — failing
- [x] Test `FeatureNewTests.New_MarkdownFile_CopiesFileAndUsesHeadingAsTitle` for AC-2 — failing
- [x] Test `FeatureNewTests.New_NonIssueUrl_FailsWithUnsupportedSourceAndWritesNothing` for AC-5 — failing
- [x] Test `FeatureNewTests.New_MissingFileOrDirectory_FailsWithSourceCodeAndWritesNothing` for AC-6 — failing
- [x] Test `FeatureNewTests.New_OversizedOrInvalidUtf8File_FailsWithSourceInvalidAndWritesNothing` for AC-7 — failing
- [x] Test `FeatureNewServiceTests.CreateAsync_AnyCheckFails_LeavesFileSystemUnchanged` for FR-21 (`FileSystemSnapshot` over every failing check of this task) — failing
- [x] Test `FeatureDataJsonTests.Serialize_FeatureNewData_MatchesSpecifiedShape` for IF-4 — failing
- [x] (implementation detail) Tests for `--title` precedence and an empty `--title` → `usage-error` (G-4)
- [x] Implement `FeatureNewService` for text and file: locate → config read (defaults only; profile rules in #9) → detect → read → title → slug → ID (`timeProvider.GetLocalNow()`) → git user → create → resolve current; a URL source returns `unsupported-source` until #11
- [x] Add the TimeProvider testing package to the unit test project; add `FakeIssueReader`; extend `InProcessFeature`
- [x] XML documentation

Done when: all seven tests pass, build and full test run green.

### Task #9 — `feature new`: profile, config, git user, collisions

Goal: `feature new` applies the profile rules, the config errors, the git-user check, and the folder collision
(FR-15, FR-19, AC-12, AC-13, AC-15).
Depends on: #1, #2, #3, #6, #8
Parallel with: —
Status: done

Consumes:
- `ShadeKitConfigReader.Read` — from #1; `Slugs.IsValid` — from #2; `IGitClient.GetUserAsync`, `GitUser` — from #3
- `FeatureStore.FolderExists` — from #6; `FeatureNewService`, `InProcessFeature.NewAsync` — from #8

Provides: `FeatureNewService` with profile, `--slug`, git-user, and collision rules — for #10, #11

Files: `Core/Features/FeatureNewService.cs`, `UT/Features/FeatureNewServiceTests.cs`, `IT/Feature/FeatureNewTests.cs`

Verifies:
  FR-15 → unit         FeatureNewServiceTests.CreateAsync_ProfileOptionOrDefault_UsesValidProfileOrFails
  FR-19 → unit         FeatureNewServiceTests.CreateAsync_GitUserIncomplete_FailsWithGitUserMissing
  AC-12 → acceptance   FeatureNewTests.New_SameTitleInSameMinute_FailsWithFeatureExists
  AC-13 → acceptance   FeatureNewTests.New_UserEmailMissing_FailsWithGitUserMissingAndWritesNothing
  AC-15 → acceptance   FeatureNewTests.New_ProfileAndConfigVariants_UsesDefaultsOrFailsWithSpecifiedCode

Todos:
- [x] Test `FeatureNewServiceTests.CreateAsync_ProfileOptionOrDefault_UsesValidProfileOrFails` for FR-15 — failing
- [x] Test `FeatureNewServiceTests.CreateAsync_GitUserIncomplete_FailsWithGitUserMissing` for FR-19 (name missing, email missing) — failing
- [x] Test `FeatureNewTests.New_SameTitleInSameMinute_FailsWithFeatureExists` for AC-12 — failing
- [x] Test `FeatureNewTests.New_UserEmailMissing_FailsWithGitUserMissingAndWritesNothing` for AC-13 (local `user.email` set to empty) — failing
- [x] Test `FeatureNewTests.New_ProfileAndConfigVariants_UsesDefaultsOrFailsWithSpecifiedCode` for AC-15 — failing — prefix row added by #11 (`New_ConfigWithoutTrackers_UsesPrefixGh`)
- [x] Implement: `--profile` → `usage-error`; `defaultProfile` → `config-invalid`; `--slug` → `Slugs.IsValid` else `usage-error`; `FolderExists` → `feature-exists`; git user → `git-user-missing`; all before the first write
- [x] XML documentation

Done when: all five tests pass, build and full test run green.

### Task #10 — `feature new`: pointer, current, and IO errors

Goal: `feature new` sets the pointer, reports the current feature and the branch warning, and handles write
failures (FR-24, FR-25, FR-51, AC-16, AC-27).
Depends on: #6, #7, #9
Parallel with: —
Status: done

Consumes:
- `CurrentFeaturePointer.Write`, `FeatureStore.Create` rollback, `FaultyFileSystem` — from #6
- `CurrentFeatureResolver` (`BranchFeatureId`) — from #7; `FeatureNewService` — from #9

Provides: `FeatureNewService` with pointer, `branch-overrides-pointer`, and `pointer-not-set` — for #11, #15

Files: `Core/Features/FeatureNewService.cs`, `UT/Features/FeatureNewServiceTests.cs`,
`UT/Features/FeatureNewIoErrorTests.cs`, `IT/Feature/FeatureNewTests.cs`

Verifies:
  FR-24 → unit         FeatureNewServiceTests.CreateAsync_Success_WritesPointerToNewFeature
  FR-25 → unit         FeatureNewServiceTests.CreateAsync_BranchNamesOtherFeature_AddsBranchOverridesPointerWarning
  FR-51 → unit         FeatureNewServiceTests.CreateAsync_PointerWriteFails_ReturnsOkWithPointerNotSet
  AC-16 → acceptance   FeatureNewTests.New_OnMainBranch_BecomesCurrentThroughPointer
  AC-27 → acceptance   FeatureNewIoErrorTests.CreateAsync_FeatureJsonWriteFails_ReturnsIoErrorAndRemovesFolder

Todos:
- [x] Test `FeatureNewServiceTests.CreateAsync_Success_WritesPointerToNewFeature` for FR-24 — failing
- [x] Test `FeatureNewServiceTests.CreateAsync_BranchNamesOtherFeature_AddsBranchOverridesPointerWarning` for FR-25 — failing
- [x] Test `FeatureNewServiceTests.CreateAsync_PointerWriteFails_ReturnsOkWithPointerNotSet` for FR-51 — failing
- [x] Test `FeatureNewTests.New_OnMainBranch_BecomesCurrentThroughPointer` for AC-16 (followed by `InProcessFeature.CurrentAsync`) — failing
- [x] Test `FeatureNewIoErrorTests.CreateAsync_FeatureJsonWriteFails_ReturnsIoErrorAndRemovesFolder` for AC-27 (in-process with `FaultyFileSystem.FailOnContentWrite` on `feature.json`) — failing
- [x] Implement: write pointer after create; on `FileOperationException` of the pointer → `pointer-not-set` warning; `current` from the resolver after the run; warning when `BranchFeatureId` ≠ new ID
- [x] XML documentation

Done when: all five tests pass, build and full test run green.

### Task #11 — `feature new`: GitHub issue source and duplicates

Goal: `feature new` with an issue URL reads the issue, renders `request.md`, builds `<prefix>-<n>-<slug>`, and
rejects duplicates by canonical URL (AC-4, AC-8, AC-10, AC-11, AC-30, FR-18, NFR-2).
Depends on: #4, #6, #8, #10
Parallel with: —
Status: done

Consumes:
- `GitHubIssueUrl`, `IGitHubIssueReader`, `IssueRequestRenderer` — from #4
- `FeatureStore.List` (valid features with `Source`) — from #6
- `FakeIssueReader` — from #8; `FeatureNewService` — from #10; `InProcessFeature.NewAsync(…, issueReader)` — from #8

Provides: `FeatureNewService` complete — for #15

Files: `Core/Features/FeatureNewService.cs`, `UT/Features/FeatureNewServiceTests.cs`,
`IT/Infrastructure/InProcessFeature.cs`, `IT/Feature/FeatureNewIssueTests.cs`

Verifies:
  FR-18 → unit         FeatureNewServiceTests.CreateAsync_ExistingFolderOrSameIssueUrl_FailsWithFeatureExists
  AC-4  → acceptance   FeatureNewIssueTests.New_IssueUrl_RendersIssueAndUsesTrackerPrefix
  AC-8  → acceptance   FeatureNewIssueTests.New_GhMissingUnauthenticatedOrFailing_FailsAndWritesNothing
  AC-10 → acceptance   FeatureNewIssueTests.New_SlugOption_UsesValidSlugOrFailsWithUsageError
  AC-11 → acceptance   FeatureNewIssueTests.New_SameIssueUrlAgain_FailsWithFeatureExistsUnlessOtherRepository
  AC-30 → acceptance   FeatureNewIssueTests.New_IssueUrlWithFragmentOrHttp_StoresCanonicalUrlOrFails
  NFR-2 → manual       With the network off: `feature new --source "x" --json` succeeds; `feature new --source https://github.com/<owner>/<repo>/issues/1 --json` fails with `issue-read-failed` or `gh-auth-required` — developer

Todos:
- [x] Test `FeatureNewServiceTests.CreateAsync_ExistingFolderOrSameIssueUrl_FailsWithFeatureExists` for FR-18 (same URL with other slug and other case; invalid features are ignored, G-11) — failing
- [x] Test `FeatureNewIssueTests.New_IssueUrl_RendersIssueAndUsesTrackerPrefix` for AC-4 — failing
- [x] Test `FeatureNewIssueTests.New_GhMissingUnauthenticatedOrFailing_FailsAndWritesNothing` for AC-8 — failing
- [x] Test `FeatureNewIssueTests.New_SlugOption_UsesValidSlugOrFailsWithUsageError` for AC-10 — failing
- [x] Test `FeatureNewIssueTests.New_SameIssueUrlAgain_FailsWithFeatureExistsUnlessOtherRepository` for AC-11 — failing
- [x] Test `FeatureNewIssueTests.New_IssueUrlWithFragmentOrHttp_StoresCanonicalUrlOrFails` for AC-30 — failing
- [x] Manual check NFR-2 noted for the developer
- [x] Implement the issue branch: read before any write; title from the issue; prefix `trackers["github.com"]`; `source.value` = canonical URL; duplicate check over valid features
- [x] XML documentation

Done when: all six automated tests pass, build and full test run green.

### Task #12 — `feature set`

Goal: `feature set <id>` validates the ID, writes the pointer, and warns when the branch wins (FR-6, FR-33, AC-19,
AC-28, IF-4 set).
Depends on: #2, #6, #7, #10
Parallel with: —
Status: done

Consumes:
- `FeatureIds.IsValid` — from #2; `FeatureStore.Find`, `CurrentFeaturePointer.Write` — from #6
- `CurrentFeatureResolver` — from #7; `FeatureNewService` — from #10 (for AC-28)

Provides:
- `public sealed record FeatureSetRequest(string StartDirectory, string Id)`;
  `public sealed record FeatureSetData(string Id, string Pointer)`
- `FeatureCurrentService.SetAsync(FeatureSetRequest request, CancellationToken cancellationToken = default): Task<Envelope<FeatureSetData>>` — for #15
- `InProcessFeature.SetAsync(FeatureSetRequest request)` — for #16

Files: `Core/Features/FeatureSetRequest.cs`, `Core/Features/FeatureSetData.cs`, `Core/Features/FeatureCurrentService.cs`,
`UT/Features/FeatureSetServiceTests.cs`, `UT/Features/FeaturePointerIoErrorTests.cs`,
`UT/Features/FeatureDataJsonTests.cs`, `IT/Infrastructure/InProcessFeature.cs`, `IT/Feature/FeatureSetTests.cs`

Verifies:
  FR-6  → unit         FeatureSetServiceTests.SetAsync_InvalidId_FailsWithUsageErrorWithoutTouchingFiles
  FR-33 → unit         FeatureSetServiceTests.SetAsync_UnknownOrValidId_FailsOrWritesPointer
  AC-19 → acceptance   FeatureSetTests.Set_UnknownIdOrOtherBranch_FailsOrWarnsBranchOverridesPointer
  AC-28 → acceptance   FeaturePointerIoErrorTests.NewAndSet_PointerWriteFails_NewWarnsAndSetFailsWithIoError
  IF-4  → contract     FeatureDataJsonTests.Serialize_FeatureSetData_MatchesSpecifiedShape

Todos:
- [x] Test `FeatureSetServiceTests.SetAsync_InvalidId_FailsWithUsageErrorWithoutTouchingFiles` for FR-6 — failing
- [x] Test `FeatureSetServiceTests.SetAsync_UnknownOrValidId_FailsOrWritesPointer` for FR-33 — failing
- [x] Test `FeatureSetTests.Set_UnknownIdOrOtherBranch_FailsOrWarnsBranchOverridesPointer` for AC-19 — failing
- [x] Test `FeaturePointerIoErrorTests.NewAndSet_PointerWriteFails_NewWarnsAndSetFailsWithIoError` for AC-28 — failing
- [x] Test `FeatureDataJsonTests.Serialize_FeatureSetData_MatchesSpecifiedShape` for IF-4 — failing
- [x] Implement `SetAsync` (pointer IO error → `io-error`)
- [x] XML documentation

Done when: all five tests pass, build and full test run green.

### Task #13 — `feature list`

Goal: list valid features sorted, mark the current one, and filter by phase (FR-40, FR-42, AC-20, AC-21, IF-4 list).
Depends on: #1, #6, #7
Parallel with: —
Status: done

Consumes: `InitializedRepositoryLocator` — from #1; `FeatureStore.List` — from #6; `CurrentFeatureResolver` — from #7

Provides:
- `public sealed record FeatureListRequest(string StartDirectory, string? Phases, bool Active)`
- `internal sealed record FeatureListFilter(IReadOnlySet<string>? Phases)` with
  `static FeatureListFilterParse Parse(string? phases, bool active)` (`internal sealed record FeatureListFilterParse(FeatureListFilter? Filter, ShadeKitError? Error)`)
- `public sealed record FeatureListItem(string Id, string Title, string Profile, string Phase, string CreatedAt, bool IsCurrent)`;
  `public sealed record FeatureListData(IReadOnlyList<FeatureListItem> Features)`
- `public sealed class FeatureListService(IGitClient git, IFileSystem fileSystem)` with
  `Task<Envelope<FeatureListData>> ListAsync(FeatureListRequest request, CancellationToken cancellationToken = default)` — for #15
- `InProcessFeature.ListAsync(FeatureListRequest request)` — for #16

Files: `Core/Features/FeatureListRequest.cs`, `Core/Features/FeatureListFilter.cs`, `Core/Features/FeatureListData.cs`,
`Core/Features/FeatureListService.cs`, `UT/Features/FeatureListFilterTests.cs`, `UT/Features/FeatureListServiceTests.cs`,
`UT/Features/FeatureDataJsonTests.cs`, `IT/Infrastructure/InProcessFeature.cs`, `IT/Feature/FeatureListTests.cs`

Verifies:
  FR-40 → unit         FeatureListServiceTests.ListAsync_Features_SortsByCreatedAtThenIdAndMarksCurrent
  FR-42 → unit         FeatureListFilterTests.Parse_PhaseAndActiveOptions_ReturnsFilterOrUsageError
  AC-20 → acceptance   FeatureListTests.List_ValidAndBrokenFeatures_ReturnsSortedValidOnesAndWarning
  AC-21 → acceptance   FeatureListTests.List_ActiveOrPhaseFilter_ReturnsMatchingFeaturesOrUsageError
  IF-4  → contract     FeatureDataJsonTests.Serialize_FeatureListData_MatchesSpecifiedShape

Todos:
- [x] Test `FeatureListServiceTests.ListAsync_Features_SortsByCreatedAtThenIdAndMarksCurrent` for FR-40 (different offsets compared as instants) — failing
- [x] Test `FeatureListFilterTests.Parse_PhaseAndActiveOptions_ReturnsFilterOrUsageError` for FR-42 — failing
- [x] Test `FeatureListTests.List_ValidAndBrokenFeatures_ReturnsSortedValidOnesAndWarning` for AC-20 — failing
- [x] Test `FeatureListTests.List_ActiveOrPhaseFilter_ReturnsMatchingFeaturesOrUsageError` for AC-21 — failing
- [x] Test `FeatureDataJsonTests.Serialize_FeatureListData_MatchesSpecifiedShape` for IF-4 — failing
- [x] Implement filter, data, and `FeatureListService` (filter errors before reading the store)
- [x] XML documentation

Done when: all five tests pass, build and full test run green.

### Task #14 — `feature show`

Goal: show one feature by ID or the current one, with its files (FR-6, FR-43, FR-44, AC-22, IF-4 show, NFR-1).
Depends on: #1, #2, #6, #7
Parallel with: —
Status: done

Consumes: `InitializedRepositoryLocator` — from #1; `FeatureIds.IsValid` — from #2; `FeatureStore.Find`,
`RepositoryFiles.ListFiles` — from #6; `CurrentFeatureResolver` — from #7

Provides:
- `public sealed record FeatureShowRequest(string StartDirectory, string? Id)`;
  `public sealed record FeatureShowData(JsonObject Feature, IReadOnlyList<string> Files)`
- `public sealed class FeatureShowService(IGitClient git, IFileSystem fileSystem)` with
  `Task<Envelope<FeatureShowData>> ShowAsync(FeatureShowRequest request, CancellationToken cancellationToken = default)` — for #15
- `InProcessFeature.ShowAsync(FeatureShowRequest request)` — for #16

Files: `Core/Features/FeatureShowRequest.cs`, `Core/Features/FeatureShowData.cs`, `Core/Features/FeatureShowService.cs`,
`UT/Features/FeatureShowServiceTests.cs`, `UT/Features/FeatureDataJsonTests.cs`, `IT/Infrastructure/InProcessFeature.cs`,
`IT/Feature/FeatureShowTests.cs`

Verifies:
  FR-6  → unit         FeatureShowServiceTests.ShowAsync_InvalidId_FailsWithUsageError
  FR-43 → unit         FeatureShowServiceTests.ShowAsync_IdOrCurrent_ResolvesTargetOrFailsWithSpecifiedCode
  FR-44 → unit         FeatureShowServiceTests.ShowAsync_ValidFeature_ReturnsContentAndSortedFiles
  AC-22 → acceptance   FeatureShowTests.Show_NoCurrentCurrentOrUnknownId_ReturnsSpecifiedResult
  IF-4  → contract     FeatureDataJsonTests.Serialize_FeatureShowData_MatchesSpecifiedShape
  NFR-1 → automated    FeatureShowServiceTests.ShowAsync_ValidFeature_ReturnsRepositoryRelativeSlashPaths

Todos:
- [x] Test `FeatureShowServiceTests.ShowAsync_InvalidId_FailsWithUsageError` for FR-6 — failing
- [x] Test `FeatureShowServiceTests.ShowAsync_IdOrCurrent_ResolvesTargetOrFailsWithSpecifiedCode` for FR-43 (`no-current-feature`, `feature-not-found`, `feature-invalid`) — failing
- [x] Test `FeatureShowServiceTests.ShowAsync_ValidFeature_ReturnsContentAndSortedFiles` for FR-44 — failing
- [x] Test `FeatureShowTests.Show_NoCurrentCurrentOrUnknownId_ReturnsSpecifiedResult` for AC-22 — failing
- [x] Test `FeatureDataJsonTests.Serialize_FeatureShowData_MatchesSpecifiedShape` for IF-4 (unknown fields of `feature.json` kept) — failing
- [x] Test `FeatureShowServiceTests.ShowAsync_ValidFeature_ReturnsRepositoryRelativeSlashPaths` for NFR-1 — failing
- [x] Implement `FeatureShowService`
- [x] XML documentation

Done when: all six tests pass, build and full test run green.

### Task #15 — CLI commands and JSON contract

Goal: the five commands exist in the CLI, parse their options, and keep the envelope and exit-code contract (IF-1,
FR-3, FR-4, AC-14, AC-23).
Depends on: #1, #4, #7, #11, #12, #13, #14
Parallel with: —
Status: done

Consumes:
- `ShadeKitExitCodes.For` — from #1; `GhCliIssueReader` — from #4
- `FeatureCurrentService` (`GetCurrentAsync`, `SetAsync`) — from #7, #12; `FeatureNewService` — from #11;
  `FeatureListService` — from #13; `FeatureShowService` — from #14
- `IJsonOutput`, `IAnsiConsole`, `UsageErrorBoundary` (existing)

Provides:
- `[assembly: CliCommandGroup(["feature"], "Creates features and chooses the current one.")]`
- `[CliCommand(["feature", "new"])] FeatureNewCommand` with `FeatureNewOptions` (`--source` required, `--title`,
  `--slug`, `--profile`, `--json`); `[CliCommand(["feature", "current"])] FeatureCurrentCommand`
  (`--json`); `[CliCommand(["feature", "set"])] FeatureSetCommand` (`[OptionValue(0, IsRequired = true)] Id`,
  `--json`); `[CliCommand(["feature", "list"])] FeatureListCommand` (`--phase`, `--active`, `--json`);
  `[CliCommand(["feature", "show"])] FeatureShowCommand` (`[OptionValue(0)] Id`, `--json`); all with
  `[Options(AllArgsMustMatch = true)]` — for #16, #17
- `internal static class EnvelopeTextRenderer` with
  `void RenderMessages(IReadOnlyList<ShadeKitWarning> warnings, ShadeKitError? error, IAnsiConsole console)`
- `internal static class FeatureTextRenderer` with one `Render(Envelope<T>, IAnsiConsole)` overload per data type
  (warnings and errors only in this task) — for #17

Files: `Cli/Feature/FeatureCommandGroup.cs`, `Cli/Feature/FeatureNewCommand.cs`, `Cli/Feature/FeatureNewOptions.cs`,
`Cli/Feature/FeatureCurrentCommand.cs`, `Cli/Feature/FeatureCurrentOptions.cs`, `Cli/Feature/FeatureSetCommand.cs`,
`Cli/Feature/FeatureSetOptions.cs`, `Cli/Feature/FeatureListCommand.cs`, `Cli/Feature/FeatureListOptions.cs`,
`Cli/Feature/FeatureShowCommand.cs`, `Cli/Feature/FeatureShowOptions.cs`, `Cli/ShadeKitApp.cs`,
`Cli/Output/EnvelopeTextRenderer.cs`, `Cli/Output/InitTextRenderer.cs`, `Cli/Output/FeatureTextRenderer.cs`,
`IT/Feature/FeatureCommandTests.cs`

Verifies:
  IF-1  → contract     FeatureCommandTests.FeatureCommands_SpecifiedArguments_AreAccepted
  FR-3  → contract     FeatureCommandTests.FeatureCommands_DomainOrUsageErrors_ExitWithOneOrTwo
  FR-4  → contract     FeatureCommandTests.FeatureCommands_UnknownOption_ExitWithUsageErrorEnvelope
  AC-14 → acceptance   FeatureCommandTests.FeatureCommands_NotInitialized_FailWithNotInitialized
  AC-23 → acceptance   FeatureCommandTests.FeatureCommands_Json_WriteExactlyOneEnvelope

Todos:
- [x] Test `FeatureCommandTests.FeatureCommands_SpecifiedArguments_AreAccepted` for IF-1 (every form of spec §6.1 via `ShadeKitProcess`) — failing
- [x] Test `FeatureCommandTests.FeatureCommands_DomainOrUsageErrors_ExitWithOneOrTwo` for FR-3 (`feature-not-found` → 1; `--profile quick`, `--phase foo`, `set ../x` → 2) — failing
- [x] Test `FeatureCommandTests.FeatureCommands_UnknownOption_ExitWithUsageErrorEnvelope` for FR-4 — failing
- [x] Test `FeatureCommandTests.FeatureCommands_NotInitialized_FailWithNotInitialized` for AC-14 — failing
- [x] Test `FeatureCommandTests.FeatureCommands_Json_WriteExactlyOneEnvelope` for AC-23 — failing
- [x] Confirm `CliCommandGroup`, `OptionValue`, and `IsRequired` against the referenced package 6.10.0 (finding K-5)
- [x] Add the command group, options, and commands; exit code via `ShadeKitExitCodes.For(envelope.Error)`
- [x] Register `FeatureNewService`, `FeatureCurrentService`, `FeatureListService`, `FeatureShowService`, `TimeProvider.System`, and `IGitHubIssueReader` → `GhCliIssueReader` in `ShadeKitApp.CreateHost()`
- [x] Extract `EnvelopeTextRenderer` from `InitTextRenderer` (existing `InitTextRendererTests` stay unchanged and green); add `FeatureTextRenderer` with warnings and errors only
- [x] XML documentation

Done when: all five tests pass, build and full test run green.

### Task #16 — Run guarantees

Goal: the feature commands leave git state untouched, are not blocked by an invalid config (except `new`), and never
wait for input (AC-26, AC-29, NFR-1, NFR-3, NFR-5).
Depends on: #7, #15
Parallel with: #17, #18
Status: done

Consumes: the five commands — from #15; `GitStateSnapshot`, `ShadeKitProcess`, `FeatureFixtures` (existing / from #7)

Provides: —

Files: `IT/Feature/FeatureRunGuaranteeTests.cs`

Verifies:
  AC-26 → acceptance   FeatureRunGuaranteeTests.FeatureCommands_AnyRun_LeaveGitStateUnchangedExceptShadeKitFiles
  AC-29 → acceptance   FeatureRunGuaranteeTests.FeatureCommands_InvalidConfig_OnlyNewFailsWithConfigInvalid
  NFR-3 → automated    FeatureRunGuaranteeTests.FeatureCommands_StandardInputOpen_CompleteWithoutReading
  NFR-1 → manual       Run `dotnet test ShadeKitCore.slnx` on Windows and on Linux; record the result in the implementation report — developer
  NFR-5 → manual       Time `feature new` and `feature list --json` once on a repository with 20 features; record the values (no target) — developer

Todos:
- [x] Test `FeatureRunGuaranteeTests.FeatureCommands_AnyRun_LeaveGitStateUnchangedExceptShadeKitFiles` for AC-26 — failing
- [x] Test `FeatureRunGuaranteeTests.FeatureCommands_InvalidConfig_OnlyNewFailsWithConfigInvalid` for AC-29 — failing
- [x] Test `FeatureRunGuaranteeTests.FeatureCommands_StandardInputOpen_CompleteWithoutReading` for NFR-3 — failing
- [x] Manual checks NFR-1 and NFR-5 noted for the developer
- [x] Fix whatever the tests reveal (no new production files expected)

Done when: all three automated tests pass, build and full test run green.

### Task #17 — Text output

Goal: human-readable output of every feature command (FR-5, AC-24).
Depends on: #15
Parallel with: #16, #18
Status: done

Consumes: `FeatureTextRenderer`, `EnvelopeTextRenderer`, the five commands — from #15

Provides: `FeatureTextRenderer` complete

Files: `Cli/Output/FeatureTextRenderer.cs`, `IT/Output/FeatureTextRendererTests.cs`, `IT/Feature/FeatureCommandTests.cs`

Verifies:
  FR-5  → contract     FeatureTextRendererTests.Render_FeatureEnvelopes_PrintsSpecifiedLines
  AC-24 → acceptance   FeatureCommandTests.FeatureNewAndList_WithoutJson_PrintIdBranchAndTable

Todos:
- [x] Test `FeatureTextRendererTests.Render_FeatureEnvelopes_PrintsSpecifiedLines` for FR-5 (Spectre `TestConsole`; markup characters in titles escaped) — failing
- [x] Test `FeatureCommandTests.FeatureNewAndList_WithoutJson_PrintIdBranchAndTable` for AC-24 — failing
- [x] Implement data rendering: `new` (ID, title, profile, folder, suggested branch), `list` (table, current marked), `current` / `show` / `set` (key-value lines)
- [x] XML documentation

Done when: both tests pass, build and full test run green.

### Task #18 — Documentation

Goal: README and concept match the spec; the skills stay unchanged (FR-60, FR-61, FR-62, AC-25, NFR-9).
Depends on: #15
Parallel with: #16, #17
Status: done

Consumes: the final command forms — from #15

Provides: —

Files: `README.md`, `docs/shade-kit-initial-concept.md`

Verifies:
  FR-60 → manual   README Roadmap row `feature new` / `list` / `current` / `show` / `set` is Available and lists the options of spec §6.1 — reviewer
  FR-61 → manual   Concept §3.1, §4.5, §6.6, §7 match the spec; decided points changed from Proposed to Decided; §9 unchanged except where the spec resolves it — reviewer
  FR-62 → manual   `git diff --stat -- skills/` is empty — reviewer
  AC-25 → manual   Walk README Roadmap and concept §3.1, §4.5, §6.6, §7 against spec §4 and §6, item by item — reviewer
  NFR-9 → manual   Review the test suite: no test starts `gh` or reaches GitHub (`GhCliIssueReader` only with `FakeCommandRunner`); integration tests use real git in `TempDirectory` — reviewer

Todos:
- [x] Manual check FR-60 noted for the review
- [x] Manual check FR-61 noted for the review
- [x] Manual check FR-62 noted for the review
- [x] Manual check AC-25 noted for the review
- [x] Manual check NFR-9 noted for the review
- [x] Update README.md (Roadmap, command list)
- [x] Update `docs/shade-kit-initial-concept.md` (§3.1, §4.5, §6.6, §7; status line)

Done when: the five manual checks are done and recorded, build and full test run green.

## 7. Traceability Matrix

| ID | Kind | Task | Test type | Test name / manual step | Automated |
|---|---|---|---|---|---|
| AC-1 | behaviour | #8 | acceptance | FeatureNewTests.New_TextSource_CreatesFeatureFolderWithRequestAndFeatureJson | yes |
| AC-2 | behaviour | #8 | acceptance | FeatureNewTests.New_MarkdownFile_CopiesFileAndUsesHeadingAsTitle | yes |
| AC-3 | rule | #2 | unit | FeatureTitlesTests.FromFile_NoLevelOneHeading_FallsBackToFirstLineThenFileName | yes |
| AC-4 | behaviour | #11 | acceptance | FeatureNewIssueTests.New_IssueUrl_RendersIssueAndUsesTrackerPrefix | yes |
| AC-5 | behaviour | #8 | acceptance | FeatureNewTests.New_NonIssueUrl_FailsWithUnsupportedSourceAndWritesNothing | yes |
| AC-6 | behaviour | #8 | acceptance | FeatureNewTests.New_MissingFileOrDirectory_FailsWithSourceCodeAndWritesNothing | yes |
| AC-7 | behaviour | #8 | acceptance | FeatureNewTests.New_OversizedOrInvalidUtf8File_FailsWithSourceInvalidAndWritesNothing | yes |
| AC-8 | behaviour | #11 | acceptance | FeatureNewIssueTests.New_GhMissingUnauthenticatedOrFailing_FailsAndWritesNothing | yes |
| AC-9 | rule | #2 | unit | SlugsTests.FromTitle_UmlautsPunctuationAndLongTitles_ReturnExpectedSlugs | yes |
| AC-10 | behaviour | #11 | acceptance | FeatureNewIssueTests.New_SlugOption_UsesValidSlugOrFailsWithUsageError | yes |
| AC-11 | behaviour | #11 | acceptance | FeatureNewIssueTests.New_SameIssueUrlAgain_FailsWithFeatureExistsUnlessOtherRepository | yes |
| AC-12 | behaviour | #9 | acceptance | FeatureNewTests.New_SameTitleInSameMinute_FailsWithFeatureExists | yes |
| AC-13 | behaviour | #9 | acceptance | FeatureNewTests.New_UserEmailMissing_FailsWithGitUserMissingAndWritesNothing | yes |
| AC-14 | behaviour | #15 | acceptance | FeatureCommandTests.FeatureCommands_NotInitialized_FailWithNotInitialized | yes |
| AC-15 | behaviour | #9 | acceptance | FeatureNewTests.New_ProfileAndConfigVariants_UsesDefaultsOrFailsWithSpecifiedCode | yes |
| AC-16 | behaviour | #10 | acceptance | FeatureNewTests.New_OnMainBranch_BecomesCurrentThroughPointer | yes |
| AC-17 | behaviour | #7 | acceptance | FeatureCurrentTests.Current_BranchNamesFeature_BranchWinsOverPointerUnlessDetached | yes |
| AC-18 | behaviour | #7 | acceptance | FeatureCurrentTests.Current_StaleOrBrokenPointer_ReturnsNoneWithWarning | yes |
| AC-19 | behaviour | #12 | acceptance | FeatureSetTests.Set_UnknownIdOrOtherBranch_FailsOrWarnsBranchOverridesPointer | yes |
| AC-20 | behaviour | #13 | acceptance | FeatureListTests.List_ValidAndBrokenFeatures_ReturnsSortedValidOnesAndWarning | yes |
| AC-21 | behaviour | #13 | acceptance | FeatureListTests.List_ActiveOrPhaseFilter_ReturnsMatchingFeaturesOrUsageError | yes |
| AC-22 | behaviour | #14 | acceptance | FeatureShowTests.Show_NoCurrentCurrentOrUnknownId_ReturnsSpecifiedResult | yes |
| AC-23 | behaviour | #15 | acceptance | FeatureCommandTests.FeatureCommands_Json_WriteExactlyOneEnvelope | yes |
| AC-24 | behaviour | #17 | acceptance | FeatureCommandTests.FeatureNewAndList_WithoutJson_PrintIdBranchAndTable | yes |
| AC-25 | behaviour | #18 | manual | Walk README Roadmap and concept §3.1, §4.5, §6.6, §7 against spec §4, §6 — reviewer | no |
| AC-26 | behaviour | #16 | acceptance | FeatureRunGuaranteeTests.FeatureCommands_AnyRun_LeaveGitStateUnchangedExceptShadeKitFiles | yes |
| AC-27 | behaviour | #10 | acceptance | FeatureNewIoErrorTests.CreateAsync_FeatureJsonWriteFails_ReturnsIoErrorAndRemovesFolder | yes |
| AC-28 | behaviour | #12 | acceptance | FeaturePointerIoErrorTests.NewAndSet_PointerWriteFails_NewWarnsAndSetFailsWithIoError | yes |
| AC-29 | behaviour | #16 | acceptance | FeatureRunGuaranteeTests.FeatureCommands_InvalidConfig_OnlyNewFailsWithConfigInvalid | yes |
| AC-30 | behaviour | #11 | acceptance | FeatureNewIssueTests.New_IssueUrlWithFragmentOrHttp_StoresCanonicalUrlOrFails | yes |
| FR-1 | rule | #1 | unit | InitializedRepositoryLocatorTests.LocateAsync_RepositoryCheckFails_ReturnsLocatorError | yes |
| FR-2 | rule | #1 | unit | InitializedRepositoryLocatorTests.LocateAsync_ShadeKitFolderOrConfigMissing_ReturnsNotInitialized | yes |
| FR-3 | rule | #1 | unit | ShadeKitExitCodesTests.For_Error_ReturnsExitCodeOfErrorKind | yes |
| FR-3 | contract | #15 | contract | FeatureCommandTests.FeatureCommands_DomainOrUsageErrors_ExitWithOneOrTwo | yes |
| FR-4 | contract | #15 | contract | FeatureCommandTests.FeatureCommands_UnknownOption_ExitWithUsageErrorEnvelope | yes |
| FR-5 | contract | #17 | contract | FeatureTextRendererTests.Render_FeatureEnvelopes_PrintsSpecifiedLines | yes |
| FR-6 | rule | #2 | unit | FeatureIdsTests.IsValid_Value_MatchesIdPattern | yes |
| FR-6 | rule | #12 | unit | FeatureSetServiceTests.SetAsync_InvalidId_FailsWithUsageErrorWithoutTouchingFiles | yes |
| FR-6 | rule | #14 | unit | FeatureShowServiceTests.ShowAsync_InvalidId_FailsWithUsageError | yes |
| FR-7 | rule | #5 | unit | SourceDetectorTests.Detect_EmptyOrWhitespace_ReturnsUsageError | yes |
| FR-8 | rule | #4 | unit | GitHubIssueUrlTests.TryParse_Value_AcceptsOnlyGitHubIssueUrlsAndCanonicalizes | yes |
| FR-8 | rule | #5 | unit | SourceDetectorTests.Detect_Value_FollowsSpecifiedOrder | yes |
| FR-9 | rule | #5 | unit | FileSourceReaderTests.Read_TooLargeOrInvalidUtf8_ReturnsSourceInvalid | yes |
| FR-10 | rule | #4 | unit | GhCliIssueReaderTests.ReadAsync_GhFailures_MapToSpecifiedCodes | yes |
| FR-11 | rule | #5 | unit | RequestContentTests.FromText_Text_KeepsTextAndEndsWithLineBreak | yes |
| FR-12 | rule | #5 | unit | FileSourceReaderTests.Read_ValidFile_ReturnsExactBytesIncludingBom | yes |
| FR-13 | rule | #4 | unit | IssueRequestRendererTests.Render_IssueWithComments_WritesTitleSourceBodyAndCommentsInOrder | yes |
| FR-14 | rule | #2 | unit | FeatureTitlesTests.FromText_Text_ReturnsFirstNonEmptyLineWithoutHashesAndLimited | yes |
| FR-15 | rule | #9 | unit | FeatureNewServiceTests.CreateAsync_ProfileOptionOrDefault_UsesValidProfileOrFails | yes |
| FR-16 | rule | #2 | unit | SlugsTests.FromTitle_Title_AppliesSlugRules | yes |
| FR-17 | rule | #2 | unit | FeatureIdsTests.ForIssueAndForTimestamp_Input_ComposeSpecifiedFormat | yes |
| FR-18 | rule | #11 | unit | FeatureNewServiceTests.CreateAsync_ExistingFolderOrSameIssueUrl_FailsWithFeatureExists | yes |
| FR-19 | rule | #9 | unit | FeatureNewServiceTests.CreateAsync_GitUserIncomplete_FailsWithGitUserMissing | yes |
| FR-20 | rule | #1 | unit | ShadeKitConfigReaderTests.Read_ConfigContent_ReturnsConfigWithDefaultsOrConfigInvalid | yes |
| FR-21 | rule | #8 | unit | FeatureNewServiceTests.CreateAsync_AnyCheckFails_LeavesFileSystemUnchanged | yes |
| FR-22 | rule | #6 | unit | FeatureStoreTests.Create_NewFeature_WritesRequestAndFeatureJsonBelowFeatureFolder | yes |
| FR-23 | rule | #6 | unit | FeatureDocumentTests.CreateNew_SourceKinds_SetsInitialStateAndSourceValue | yes |
| FR-24 | rule | #10 | unit | FeatureNewServiceTests.CreateAsync_Success_WritesPointerToNewFeature | yes |
| FR-25 | rule | #10 | unit | FeatureNewServiceTests.CreateAsync_BranchNamesOtherFeature_AddsBranchOverridesPointerWarning | yes |
| FR-30 | rule | #7 | unit | CurrentFeatureResolverTests.ResolveAsync_BranchPointerOrNone_FollowsSpecifiedOrder | yes |
| FR-31 | rule | #7 | unit | CurrentFeatureResolverTests.ResolveAsync_InvalidOrStalePointer_WarnsAndResolvesNone | yes |
| FR-32 | rule | #7 | unit | FeatureCurrentServiceTests.GetCurrentAsync_NoCurrentFeature_ReturnsOkWithNullFeature | yes |
| FR-33 | rule | #12 | unit | FeatureSetServiceTests.SetAsync_UnknownOrValidId_FailsOrWritesPointer | yes |
| FR-40 | rule | #13 | unit | FeatureListServiceTests.ListAsync_Features_SortsByCreatedAtThenIdAndMarksCurrent | yes |
| FR-41 | rule | #6 | unit | FeatureStoreTests.List_InvalidFolders_SkipsThemWithFeatureInvalidWarning | yes |
| FR-42 | rule | #13 | unit | FeatureListFilterTests.Parse_PhaseAndActiveOptions_ReturnsFilterOrUsageError | yes |
| FR-43 | rule | #14 | unit | FeatureShowServiceTests.ShowAsync_IdOrCurrent_ResolvesTargetOrFailsWithSpecifiedCode | yes |
| FR-44 | rule | #14 | unit | FeatureShowServiceTests.ShowAsync_ValidFeature_ReturnsContentAndSortedFiles | yes |
| FR-50 | rule | #6 | unit | FeatureStoreTests.Create_WriteFails_RemovesFolderCreatedInThisRun | yes |
| FR-51 | rule | #10 | unit | FeatureNewServiceTests.CreateAsync_PointerWriteFails_ReturnsOkWithPointerNotSet | yes |
| FR-60 | quality | #18 | manual | README Roadmap row Available, options of spec §6.1 listed — reviewer | no |
| FR-61 | quality | #18 | manual | Concept §3.1, §4.5, §6.6, §7 match the spec; Proposed → Decided — reviewer | no |
| FR-62 | quality | #18 | manual | `git diff --stat -- skills/` empty — reviewer | no |
| IF-1 | contract | #15 | contract | FeatureCommandTests.FeatureCommands_SpecifiedArguments_AreAccepted | yes |
| IF-2 | contract | #6 | contract | FeatureDocumentJsonTests.Serialize_NewFeature_MatchesSpecifiedShape | yes |
| IF-3 | contract | #4 | contract | IssueRequestRendererTests.Render_IssueWithoutComments_MatchesSpecifiedFormatExactly | yes |
| IF-4 | contract | #7 | contract | FeatureDataJsonTests.Serialize_FeatureCurrentData_MatchesSpecifiedShape | yes |
| IF-4 | contract | #8 | contract | FeatureDataJsonTests.Serialize_FeatureNewData_MatchesSpecifiedShape | yes |
| IF-4 | contract | #12 | contract | FeatureDataJsonTests.Serialize_FeatureSetData_MatchesSpecifiedShape | yes |
| IF-4 | contract | #13 | contract | FeatureDataJsonTests.Serialize_FeatureListData_MatchesSpecifiedShape | yes |
| IF-4 | contract | #14 | contract | FeatureDataJsonTests.Serialize_FeatureShowData_MatchesSpecifiedShape | yes |
| IF-5 | contract | #1 | contract | ShadeKitCodesTests.Codes_FeatureCodeTable_MatchSpecifiedValues | yes |
| IF-6 | contract | #3 | contract | GitCliClientTests.GetCurrentBranchAsync_BranchOrDetachedHead_ReturnsShortNameOrNull | yes |
| IF-6 | contract | #3 | contract | GitCliClientTests.GetUserAsync_ConfiguredOrEmptyValues_ReturnsValuesOrNull | yes |
| IF-6 | contract | #4 | contract | GhCliIssueReaderTests.ReadAsync_AuthenticatedGh_RunsSpecifiedCommandsAndParsesJson | yes |
| NFR-1 | quality | #14 | automated | FeatureShowServiceTests.ShowAsync_ValidFeature_ReturnsRepositoryRelativeSlashPaths | yes |
| NFR-1 | quality | #16 | manual | Run `dotnet test ShadeKitCore.slnx` on Windows and Linux — developer | no |
| NFR-2 | quality | #11 | manual | Network off: text source succeeds, issue source fails with `issue-read-failed` / `gh-auth-required` — developer | no |
| NFR-3 | quality | #16 | automated | FeatureRunGuaranteeTests.FeatureCommands_StandardInputOpen_CompleteWithoutReading | yes |
| NFR-4 | quality | #6 | automated | FeatureStoreTests.Create_NewFeature_WritesJsonUtf8WithoutBomIndentedWithLf | yes |
| NFR-5 | quality | #16 | manual | Time `feature new` and `feature list --json` with 20 features; record (no target) — developer | no |
| NFR-6 | quality | #1 | automated | CoreArchitectureTests.CoreAssembly_ReferencedAssemblies_ExcludeCliFramework | yes |
| NFR-7 | quality | #2 | automated | FeatureIdsTests.IsValid_PathTraversalValues_ReturnsFalse | yes |
| NFR-8 | quality | #4 | manual | Review: `Process.Start` only in `ExternalCommandRunner`; `gh` only through `IGitHubIssueReader` — reviewer | no |
| NFR-9 | quality | #18 | manual | Review: no test starts `gh` or reaches GitHub; integration tests use real git — reviewer | no |

## 8. Clarification Log

| ID | Question | Decision | Rationale | Origin |
|---|---|---|---|---|
| C-scope | One plan or several? | One plan with 18 tasks | All parts depend on `feature.json` and the store; `/shade-kit-new` needs `new`, `current`, and `list` together | proposal |
| C-1 | How is `gh-auth-required` detected? (spec §8, G-1) | `gh auth status --hostname github.com` before `gh issue view`; exit ≠ 0 → `gh-auth-required` | Does not depend on the wording of `gh` error messages | proposal |
| C-2 | Which clock seam? (G-2) | `TimeProvider` through DI (`TimeProvider.System`); tests use `FakeTimeProvider` from `Microsoft.Extensions.TimeProvider.Testing` (already in `Directory.Packages.props`) | BCL standard; local time zone is controllable in tests | proposal |
| C-3 | How are requirement IDs of this spec marked in tests? (G-12) | `[Trait("Requirement", "cli-feature-commands:<ID>")]` | IDs of this spec collide with those of `cli-init-command` already used in traits | proposal (alternative) |
| C-4 | Add SonarAnalyzer as a NuGet package to all existing projects, if not done yet (raised at the draft review) | Already done: `GlobalPackageReference` in `Directory.Packages.props:13`, resolved in all four projects; no task, no per-project `<PackageReference>`; recorded as Global Constraint 2a | A second, per-project reference would only duplicate the global one; the global reference also covers projects added later | user's own (draft review) |

## 9. Open Questions

n/a — every blocking gap was answered (C-1, C-2, C-3, C-scope).

## 10. Spec Feedback

- **IDs assigned by the plan:** IF-1 → spec §6.1 (commands); IF-2 → §6.2 (`feature.json`); IF-3 → §6.3 (`request.md`
  for an issue); IF-4 → §6.4 (envelope `data`); IF-5 → §6.5 (codes); IF-6 → §6.7 (git and gh abstractions).
- **C-1** → spec §8 Open Question resolved: `gh auth status --hostname github.com` first; §8 can become `n/a`.
- **C-2** → spec NFR-9 / §6.7: name the clock seam (`TimeProvider`).
- **C-3** → test traits of this spec use `cli-feature-commands:<ID>`; `CLAUDE.md` Tests says "A spec requirement ID
  goes into `[Trait("Requirement", "FR-n")]`" and could name the prefix.
- **G-3** *unverified FR*: FR-1 has no AC (planned as unit test in #1).
- **G-4** *happy-path-only*: FR-7 (empty `--source`) and FR-14 (`--title` precedence, empty `--title`) have no AC for
  the error or option case (planned as unit / implementation-detail tests in #5 and #8).
- **G-5** *unverified FR*: FR-25 has no AC (planned as unit test in #10).
- **G-6** *unverified FR*: FR-6 for IDs of `show` / `set` (`../x`) has no AC; AC-10 covers only `--slug` (unit tests in
  #12, #14; contract test in #15).
- **G-7** *unlinked AC*: AC-26 names only P7; link it to NFR-7.
- **G-8** *unverified FR*: FR-62 has no AC (manual check in #18).
- **G-9** *no target*: NFR-1 has no CI to run on Windows/Linux (manual in #16); NFR-5 explicitly has no target (manual
  measurement in #16).
- **G-10** *untestable as written*: FR-14 "cut to 100 characters" — the plan counts text elements (`StringInfo`) so no
  surrogate pair is split.
- **G-11** *missing requirement*: FR-18 does not say how invalid features are treated in the duplicate check — the
  plan ignores them silently (they are reported by `list`).
- **G-13** *missing requirement*: "valid feature" (spec §3) does not require a parseable `createdAt`, but FR-40 sorts
  by it — the plan treats an unparseable `createdAt` as invalid.
- **G-14** *missing requirement*: "missing" git user values — the plan treats an empty configured value like a missing
  one (needed to test AC-13 without touching the global git config).
- **G-15** *terminology*: AC-3 says "an empty-headed file"; read as "a file whose only content is blank lines".

## 11. Change Log

Frozen on 2026-11-30 (approval). Test names and interfaces above are fixed; changes during
implementation are recorded here, not applied silently.

| Date | Task | Change | Reason | Origin |
|---|---|---|---|---|
| 2026-11-30 | #1 | `ShadeKitConfigReader.Read` checks UTF-8 validity (`System.Text.Unicode.Utf8.IsValid`) before `JsonDocument.Parse` and reports `config-invalid` | `JsonDocument` accepts invalid UTF-8 inside strings and `GetString()` then throws; non-UTF-8 is not valid JSON (FR-20 "invalid JSON") | implement-dev-plan |
| 2026-11-30 | #1 | Six extra tests beyond Verifies (`LocateAsync_ConfigFileExists_ReturnsRepositoryAtRootReportedByGit`, `LocateAsync_NullStartDirectory_ThrowsArgumentNullException`, `Read_InvalidConfig_ErrorMessageNamesReason`, `Read_InvalidUtf8InString_ReturnsConfigInvalid`, `Read_ConfigFileMissing_ThrowsFileOperationExceptionNamingPath`, `Read_NullFiles_ThrowsArgumentNullException`) | dotnet-tester coverage-gap pass; same test files | implement-dev-plan |
| 2026-11-30 | #2 | `FeatureIds` is `internal static partial class` | `[GeneratedRegex]` (Todo) requires a partial class | implement-dev-plan |
| 2026-11-30 | #2 | ID regex `^[a-z0-9]+(?:-[a-z0-9]+)*\z` instead of `…$` | .NET `$` matches before a final `\n`; `\z` keeps the whole-string meaning of the spec pattern | implement-dev-plan |
| 2026-11-30 | #2 | `Slugs.FromTitle` normalises to FormC before the umlaut mapping | a decomposed `ü` (macOS file names) would otherwise become `u` instead of `ue` (FR-16 rule 2) | implement-dev-plan |
| 2026-11-30 | #2 | `FeatureTitles.FromFile` ignores a leading U+FEFF; whitespace-only lines count as empty | BOM files (FR-12, R-6) must still find their `# ` heading; G-15 reading of AC-3 | implement-dev-plan |
| 2026-11-30 | #11 | AC-4 test expects ID `gh-142-login-with-sso` for issue title `Login with SSO` | AC-4's `gh-142-login-sso` contradicts FR-16 (slug `login-with-sso`); per D-7 the test follows FR-16; spec fix left to the user | implement-dev-plan |
| 2026-11-30 | #11 | `feature new` with an issue source checks the composed ID with `FeatureIds.IsValid` before any write; failure → `config-invalid` naming `trackers["github.com"]` | NFR-7 gap: the config prefix is only type-checked; per D-8 (user's own) | implement-dev-plan |
| 2026-11-30 | #3 | `FakeGit.Create` gets the same optional `branch` / `user` parameters as `InWorkTree`; new `FakeGit.DefaultUser` holds `new GitUser("Test User", "test@example.invalid")` | every fake must configure the new members; one home for the default user value | implement-dev-plan |
| 2026-11-30 | #3 | `GitCliClient` gets a private `RunInDirectoryAsync` (directory guard + `-C <dir>`); class remarks list rev-parse, symbolic-ref, `config --get` | DRY across the five queries; the old remark ("only rev-parse") became false | implement-dev-plan |
| 2026-11-30 | #4 | `ExecutableNotFoundException` stays internal with `[SuppressMessage]` for Sonar S3871 (justification: never leaves Core, mapped by `GitCliClient` / `GhCliIssueReader`) | S3871 breaks the build; making it public would contradict the plan; reason recorded per Global Constraint 2a | implement-dev-plan |
| 2026-11-30 | #4 | `GitCliClient` holds a concrete `ExternalCommandRunner` field (no injection ctor); `GitNotFoundException.InnerException` stays the original `Win32Exception` | CA1859 on an interface-typed private field; keeps the unchanged `…ExecutableMissing_ThrowsGitNotFoundException` test green | implement-dev-plan |
| 2026-11-30 | #4 | `GitHubIssueUrl` is `public sealed partial record`; `TryParse(string value, [NotNullWhen(true)] out GitHubIssueUrl? url)` | `[GeneratedRegex]` needs `partial`; nullable flow for callers | implement-dev-plan |
| 2026-11-30 | #4 | `IssueRequestRenderer`: blocks separated by one blank line; a block without a final LF gets one; an empty issue or comment body is left out with its blank line; `Source:` uses the canonical URL | reading of spec §6.3 / FR-13 for cases §6.3 does not show | implement-dev-plan |
| 2026-11-30 | #5 | Todo row "exactly 1 MiB accepted" is the separate test `FileSourceReaderTests.Read_ExactlyMaxSize_ReturnsContent` (trait FR-9), not a row of `Read_TooLargeOrInvalidUtf8_ReturnsSourceInvalid` | the planned test asserts `source-invalid`; an accepted row cannot live in it | implement-dev-plan |
| 2026-11-30 | #5 | `SourceDetection` / `FileSourceResult` declared in `SourceDetector.cs` / `FileSourceReader.cs`; UTF-8 check reuses `Utf8.StrictWithoutBom`; an unreadable source file → `io-error` naming the path | §5 lists no files for the result records; DRY; Global Constraint 6 (IO failures become `io-error`) | implement-dev-plan |
| 2026-11-30 | #6 | Extra test files `UT/Features/CurrentFeaturePointerTests.cs` and `UT/Files/RepositoryFilesTests.cs` | `CurrentFeaturePointer` and the new `RepositoryFiles` members (e.g. `ListFiles`) had no planned test | implement-dev-plan |
| 2026-11-30 | #6 | `FeatureDocument.CurrentSchemaVersion` / `InitialPhase` (internal consts); `ArgumentException` guards for invalid IDs in `CreateNew`, `FeaturePaths.*`, `CurrentFeaturePointer.Write` | one home for the constants; NFR-7 (IDs checked before they become paths) | implement-dev-plan |
| 2026-11-30 | #6 | `RepositoryFiles.ListFiles` does not descend into symlinked subdirectories; `feature.json` with duplicate property names counts as invalid | following directory links can loop or leave the root; stricter reading of "valid JSON" (spec §3) | implement-dev-plan |
| 2026-11-30 | #7 | `ResolvedBy.Pointer` carries `[SuppressMessage("Naming", "CA1720")]` | CA1720 breaks the build; member name and JSON name `pointer` are fixed by plan and spec §6.4 (reason recorded per Global Constraint 2a) | implement-dev-plan |
| 2026-11-30 | #7 | `FeatureCurrentService` also maps a `GitNotFoundException` from `GetCurrentBranchAsync` to `git-not-found` | FR-1 code for a path the plan did not name; services do not throw for domain errors (Global Constraint 6) | implement-dev-plan |
| 2026-11-30 | #7 | The resolver does not read the pointer when the branch resolved (no `pointer-invalid` / `stale-pointer` then) | FR-30 "otherwise the pointer"; FR-31's warnings belong to step 2 | implement-dev-plan |
| 2026-11-30 | #7 | `InProcessFeature.CurrentAsync` uses only `GitCliClient` + `FileSystem` (FakeTimeProvider / issue reader wired by #8, #11); `FeatureFixtures.UserName` / `UserEmail` constants | YAGNI for `feature current`; one home for the git user values | implement-dev-plan |
| 2026-11-30 | #8 | `FeatureNewService` stores the issue reader in `_issueReader` with `[SuppressMessage("Major Code Smell", "S1144")]` until #11 uses it | CS9113 / S1144 break the build; reason recorded per Global Constraint 2a; #11 removes the attribute | implement-dev-plan |
| 2026-11-30 | #8 | `git-user-missing` check implemented already in #8 (tested in #9); `request.Slug` ignored until #9; a successful run carries the resolver's warnings | nullable `FeatureActor` forces the decision; an unvalidated slug must not become a path (NFR-7); FR-25 reports the current-feature resolution | implement-dev-plan |
| 2026-11-30 | #8 | Extra unit tests in `FeatureNewServiceTests` (title precedence G-4 tests `CreateAsync_TitleOptionOrSource_UsesTrimmedOptionBeforeDerivedTitle`, `CreateAsync_TitleOptionLongerThanLimit_CutsTitleToLimit`, `CreateAsync_EmptyTitleOption_FailsWithUsageError`, plus 12 more) | implementation-detail Todo (G-4) and dotnet-tester coverage pass | implement-dev-plan |
| 2026-11-30 | #9 | AC-15 row "a config without `trackers` gives the prefix `gh`" deferred to #11, to be added to `FeatureNewTests.New_ProfileAndConfigVariants_UsesDefaultsOrFailsWithSpecifiedCode` | issue sources (and so the tracker prefix) are wired only in #11 | implement-dev-plan |
| 2026-11-30 | #9 | FR-19 / AC-13 tests were green from the start; nine extra unit tests (`--slug`, folder collision, check order) | #8 already implemented `git-user-missing`; dotnet-tester coverage of the task's rules | implement-dev-plan |
| 2026-11-30 | #10 | #8 test `CreateAsync_TextSource_WritesFeatureAndReturnsData` now expects `current` = (new ID, `pointer`) | FR-24 makes the new feature current; the #8 expectation predated the pointer write | implement-dev-plan |
| 2026-11-30 | #10 | AC-27 test was green before the #10 change; FR-51 test uses `FaultyFileSystem.FailOnWrite(mock, 3)`; warning order `pointer-not-set`, resolver warnings, `branch-overrides-pointer` | rollback (#6) and `io-error` mapping (#8) already covered AC-27; `CurrentFeaturePointer.Write` uses `File.WriteAllBytes`, which `FailOnContentWrite` cannot target | implement-dev-plan |
| 2026-11-30 | #11 | AC-15 prefix row is the sibling test `FeatureNewTests.New_ConfigWithoutTrackers_UsesPrefixGh` (trait AC-15) in `IT/Feature/FeatureNewTests.cs`; #9 is now done | the existing AC-15 theory has no issue-reader parameter; file outside #11's Files, authorised by the #9 deferral | implement-dev-plan |
| 2026-11-30 | #11 | #8 placeholder tests replaced: FR-21 row `https://…/issues/142 → unsupported-source` now uses `http://…`; `CreateAsync_IssueSource_DoesNotCallIssueReader` → `CreateAsync_IssueSource_WritesRenderedRequestAndCanonicalSource`; G-11 case is the separate test `CreateAsync_InvalidFeatureWithSameIssueUrl_IgnoresItAndCreatesFeature` | they pinned the pre-#11 placeholder; a success row cannot live in the "Fails" theory | implement-dev-plan |
| 2026-11-30 | #11 | D-8 implemented with test `FeatureNewServiceTests.CreateAsync_TrackerPrefixGivesInvalidId_FailsWithConfigInvalidAndWritesNothing` (trait FR-20); a missing `trackers["github.com"]` in a hand-built config counts as empty prefix; the issue reader's own `url` is ignored, the requested canonical URL is used | per D-8; avoids a KeyNotFoundException; FR-23 `source.value` = canonical URL | implement-dev-plan |
| 2026-11-30 | #12 | New test-double method `FaultyFileSystem.FailOnWriteTo(MockFileSystem inner, string failingFullPath)` in `UT/TestDoubles/FaultyFileSystem.cs` | AC-28 needs a failure of only the pointer write; `FailOnContentWrite` cannot target `File.WriteAllBytes`, `FailOnWrite(n)` depends on write order | implement-dev-plan |
| 2026-11-30 | #12 | `GetCurrentAsync`'s exception mapping moved into a private `RunAsync<TData>` shared with `SetAsync`; `FeatureSetData` carries a CA1720 suppression (as `ResolvedBy.Pointer`); `set` keeps its own one-line branch-warning rule and message | DRY within the service; CA1720 breaks the build on the planned name `Pointer`; messages of `new` and `set` differ | implement-dev-plan |
| 2026-11-30 | #13 | `FeatureListFilter(IReadOnlySet<string>? Phases)` → `FeatureListFilter(IReadOnlySet<string>? Phases, bool ActiveOnly)` + `bool Matches(string phase)` | FR-42 `--active` = phase "is not `done`"; a precomputed set {new, spec, implement} would hide valid features with other stored phases | implement-dev-plan |
| 2026-11-30 | #13 | `FeatureListService` has its own private `RunAsync` exception mapping (same messages as `FeatureCurrentService`); `--phase` is split at `,` without trimming, case-sensitive, empty entries are usage errors; locate runs before the filter check | sharing the mapping needs an unplanned type (refactor candidate); literal FR-42 reading | implement-dev-plan |
| 2026-11-30 | #14 | `feature show` without `<id>` reports the resolver's `pointer-invalid` / `stale-pointer` warnings (also next to `no-current-feature`); with `<id>` neither branch nor pointer is read; a third private `RunAsync` exception mapping in `FeatureShowService` | FR-31 warnings belong to the resolution `show` performs; the shared mapping needs an unplanned type (refactor candidate) | implement-dev-plan |
| 2026-11-30 | #15 | Two extra tests in `FeatureCommandTests`: `FeatureCommands_OptionsAndValues_ReachServices` (IF-1) and `FeatureCommands_TextDomainOrUsageError_PrintErrorWithoutEnvelope` (FR-3); a valueless `--source` is passed to Core as `""` (Core reports `usage-error`, FR-7) | option-to-request mapping and text-mode exit codes were otherwise untested; validation stays in Core (NFR-6) | implement-dev-plan |
| 2026-11-30 | #17 | Two extra tests `FeatureTextRendererTests.Render_NullEnvelope_ThrowsArgumentNullException` / `Render_NullConsole_ThrowsArgumentNullException`; #15's private `RenderMessages<TData>` became `Render<TData>` with a data delegate; list marks the current feature with `*`, an empty list prints `No features.` | documented argument contract was untested; one home for "data, then warnings, then error"; FR-5 leaves the exact layout open | implement-dev-plan |
| 2026-11-30 | #18 | README: new section `## shade-kit feature` holds the command list (spec §6.1) and the codes; the Roadmap row links to it. Concept §6.6 keeps the old later-state example as an explicitly Proposed illustration; §7 also states the FR-16 slug rule; ID examples for "Login with SSO" use `gh-142-login-with-sso` | the README has no separate command list; the spec does not decide `history` entries; consistency with FR-16 per D-7 | implement-dev-plan |
| 2026-11-30 | #10 | R-1: after `FeatureStore.Create`, a `FileOperationException` / `GitNotFoundException` from the resolver no longer fails `feature new`; `current` falls back to (new ID, `pointer`) when the pointer was written, else (null, `none`) with `pointer-not-set`; no new warning code. New tests `FeatureNewIoErrorTests.CreateAsync_PointerWriteAndReadFail_ReturnsOkWithPointerNotSetAndNoCurrentFeature`, `CreateAsync_BranchReadThrowsGitNotFoundAfterWrite_ReturnsOkWithNewFeatureByPointer`; new test double `FaultyFileSystem.FailOnReadAndWriteTo` | review F M-1 (FR-51), per D-9 | implement-dev-plan |
| 2026-11-30 | #15 | R-2: `UsageErrorBoundary.MoveFlagsToEnd` moves bare `--json` / `--active` to the end before the host parses (also affects `init`: `init --json extra` → usage error). Consequences: `show --json true <id>` is now a usage error; `new --source --json "x"` now creates feature "x". New tests `FeatureShow_JsonBeforeId_ShowsThatFeatureAsJson`, `FeatureSet_JsonBeforeId_SetsThatFeatureAsJson`, `FeatureCommands_JsonBeforeStrayArgument_ExitWithUsageErrorEnvelope`, `FeatureList_ActiveAndJsonInEitherOrder_ListsOnlyActiveFeaturesAsJson`, `UsageErrorBoundaryTests.MoveFlagsToEnd_*`, `RunAsync_JsonBeforeValue_PassesFlagsLastToHost`, `RunAsync_ParserThrowsWithJsonBeforeValue_WritesUsageEnvelope` | review F M-2 (FR-4, IF-1; CreativeCoders.Cli 6.10.0 lets a bool option consume the next token), per D-9 | implement-dev-plan |
| 2026-11-30 | #10 | R-3 (supersedes the fallback of the R-1 row): a resolver failure after `FeatureStore.Create` always reports `current` = (null, `none`), still `ok:true`, `pointer-not-set` only when the pointer write failed, no new code. Test `FeatureNewIoErrorTests.CreateAsync_BranchReadThrowsGitNotFoundAfterWrite_ReturnsOkWithNewFeatureByPointer` → `CreateAsync_BranchReadThrowsGitNotFoundAfterWrite_ReturnsOkWithoutCurrentFeature`. R-4: new tests `FeatureNewIoErrorTests.CreateAsync_PointerReadFailsAfterWrite_ReturnsOkWithoutCurrentFeature`, `InitUsageTests.Init_JsonBeforeStrayArgument_ExitsWithUsageErrorEnvelope`; new test double `FaultyFileSystem.FailOnReadOf` | review round 2 m-1 option A, s-2, s-3, per D-11; the failure may come from the branch side, so no resolution is claimed; spec FR-51 sentence left to the user | implement-dev-plan |
