# Plan: `shade-kit init` — set up a repository for SHADE Kit Core

## 1. Summary

This plan builds the first CLI command, `shade-kit init`, from `docs/specs/cli-init-command.md`. The
command creates `.shadekit/` (config, team-owned templates, `features/`, `discussions/`) at the git
repository root, maintains a marked section in `AGENTS.md` / `CLAUDE.md`, and reports through the shared
`--json` envelope that all later commands will reuse. It also introduces the git abstraction, the
embedded templates, and the cleanup of templates and concept. The work is cut into 12 tasks. Task #1
sets up the two test projects (precondition I-3 of the spec) together with the git abstraction. Core
logic (Tasks #2–#5, #7–#10) stays free of the CLI framework. The CLI (Tasks #6, #11) only parses,
wires the host, and renders. Task #12 (templates and concept) runs in parallel to the rest.

## 2. Global Constraints

| # | Constraint | Source |
|---|---|---|
| 1 | `<TargetFramework>net10.0</TargetFramework>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<AnalysisLevel>latest-recommended</AnalysisLevel>`, `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` | Directory.Build.props:4-10 |
| 2 | SDK `"version": "10.0.402", "rollForward": "patch"`; `"test": { "runner": "Microsoft.Testing.Platform" }` | global.json |
| 3 | Central package management: `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>`; versions only in `Directory.Packages.props`. `GlobalPackageReference` `GitVersion.MsBuild` 6.8.2 and `SonarAnalyzer.CSharp` ("findings break the build like all other analyzer warnings") apply to every project, test projects included | Directory.Packages.props:4,11,13 |
| 4 | `CreativeCoders.Cli.Hosting`, `CreativeCoders.Core`, `CreativeCoders.SysConsole.Core` at `6.10.0` | Directory.Packages.props:16-18 |
| 5 | `.editorconfig`: `charset = utf-8`, `end_of_line = lf`, `insert_final_newline = true`, `indent_size = 4` for `*.cs`; `csharp_style_implicit_object_creation_when_type_is_apparent = false:warning` (write `new Foo()`, not `new()`) | .editorconfig |
| 6 | "Only the CLI tool package is published; every other project opts out." (`<IsPackable>false</IsPackable>`) | Directory.Build.props:13-15 |
| 7 | "the logic (init service, git interface and git CLI implementation, template access, envelope model) lives in `CreativeCoders.ShadeKit.Core`. The CLI parses arguments and renders text or JSON only." | spec NFR-6 |
| 8 | "Only `CreativeCoders.ShadeKit.Cli` references `CreativeCoders.Cli.*`. `CreativeCoders.ShadeKit.Core` has no reference to the framework." `CreativeCoders.Cli.Core` stays a transitive reference of the CLI (C-6) | spec NFR-8, Q-34; C-6 |
| 9 | "All git access of the kit goes through one interface in Core. […] Code outside the implementation never starts `git` itself." | spec FR-20 |
| 10 | "`init` never runs `git init` and never changes git state or git configuration." | spec FR-6 (P7) |
| 11 | "Files that `init` creates are UTF-8 without BOM with LF line endings. JSON is indented with 2 spaces and ends with a newline." | spec NFR-4 |
| 12 | "`init` needs no network access." / "`init` never asks questions and never waits for input" | spec NFR-2, NFR-3 |
| 13 | Tests: xUnit v3 (`xunit.v3` 4.0.3), AwesomeAssertions 9.6.0, FakeItEasy 9.0.1, Spectre.Console.Testing 0.57.2 (versions already in CPM); `System.IO.Abstractions` / `System.IO.Abstractions.TestingHelpers` 22.3.0 (new, C-3) | Directory.Packages.props:20-33; C-3 |
| 14 | Test projects `tests/CreativeCoders.ShadeKit.Core.UnitTests` and `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests`; test names `Method_Condition_ExpectedResult`; every test carries `[Trait("Requirement", "<ID>")]` for each ID it verifies | C-1 |
| 15 | Integration tests run `shade-kit` as a child process (`dotnet shade-kit.dll`) with the working directory set to a temporary repository and stdin closed. They remove every temporary file and directory, also when a test fails | C-2; spec §7 test approach (Q-17) |

## 3. Codebase Findings

**Build and test**
- Build: `dotnet build ShadeKitCore.slnx`. **FACT** (run 2026-11-28): green, 0 warnings, 0 errors. The spec's
  Context (§3: `NU1015`, "CLI does not reference Core") is outdated. Commit `503dec8` added
  `Directory.Packages.props` and the Core reference (`src/CreativeCoders.ShadeKit.Cli/CreativeCoders.ShadeKit.Cli.csproj:23-25`).
- Test: `dotnet test ShadeKitCore.slnx` (Microsoft.Testing.Platform per `global.json`). **FACT:** no test project exists yet;
  `ShadeKitCore.slnx` has an empty `/tests/` folder.
- CI: **FACT:** no `.github/` folder, no CI workflow. Cross-OS runs are deferred (C-5).
- No `.gitattributes` (**FACT**, `git ls-files`). On Windows with `core.autocrlf=true`, a checkout would turn the templates
  into CRLF before they are embedded. Task #3 adds a `.gitattributes` rule.

**Entry points and layering**
- `src/CreativeCoders.ShadeKit.Cli/Program.cs`: `internal static class Program` with `internal static void Main` → "Hello, World!".
- `src/CreativeCoders.ShadeKit.Cli/CreativeCoders.ShadeKit.Cli.csproj`: `AssemblyName` `shade-kit`, `OutputType` Exe,
  single-file self-contained when a RID is set; references `CreativeCoders.Cli.Hosting`, `CreativeCoders.SysConsole.Core`, Core.
- `src/CreativeCoders.ShadeKit.Core/CreativeCoders.ShadeKit.Core.csproj`: no package references, no code;
  templates under `Templates/Resources/` (10 files, **not** embedded yet).
- Closest existing feature: none (first command). The shape for the command class comes from the framework sample
  `Core/samples/CliHostSampleApp/DemoCliCommandWithOptions.cs` (`[CliCommand([...])]`, `ICliCommand<TOptions>`) and
  `DemoOptions.cs` (`[OptionParameter(...)]`).

**CLI framework** (local clone `/Users/chris/src/github/Core` at tag `v6.10.0` = the referenced package version, **FACT**)
- `CliHostBuilder.Create()` → `DefaultCliHostBuilder` (`source/Cli/CreativeCoders.Cli.Hosting/DefaultCliHostBuilder.cs`):
  by default it scans the **entry assembly** for commands (`ScanEntryAssemblyIfNecessary`, l.191-204). `ScanAssemblies(...)` and
  `SkipScanEntryAssembly()` make this explicit. `ConfigureServices` actions run **before** `AddCliHosting()` (l.184-186), and
  `AddCliHosting` uses `TryAddSingleton`, so our own `IAnsiConsole` and services win
  (`CliHostingServiceCollectionExtensions.cs`). The default is `IAnsiConsole` = `AnsiConsole.Console`.
- Commands are created with `CreateInstance<object>(_serviceProvider)` (`DefaultCliHost.cs:60`). Constructor injection works.
- `DefaultCliHost.RunAsync` (l.120-185) catches only `CliCommandConstructionFailedException`, `CliCommandNotFoundException`,
  `CliCommandOptionsInvalidException`, `CliCommandAbortException`, and `CliExitException`. Parser exceptions propagate.
- `OptionParser.Parse` (`SysConsole.Cli.Parsing/OptionParser.cs`) throws `NotAllArgumentsMatchException` when
  `[Options(AllArgsMustMatch = true)]` is set and an argument is unmatched. Other parser exceptions are `RequiredArgumentMissingException`,
  `OptionParserException`, and `OptionCreationFailedException`. All derive directly from `Exception`; there is no common base (**FACT**).
- A `bool` option without a value is set to `true` (`OptionProperties/CliValueConverters.cs:41-45`), so `[OptionParameter("json")] bool Json` works as a switch.
- `CliExitCodes` (`CliExitCodes.cs`): `Success = 0`, `CommandNotFound = int.MinValue`, … `PostProcessorFailed = int.MinValue + 5`.
- Unknown command → `PrintNearestMatch` writes Spectre markup and returns `CommandNotFound` (`DefaultCliHost.cs:161-166, 293-309`).

**git behaviour** (**FACT**, git 2.54.0, probed in temporary repositories 2026-11-28)

| Location | `--show-toplevel` | `--is-bare-repository` | `--is-inside-git-dir` |
|---|---|---|---|
| not a repository | rc 128 | rc 128 | rc 128 |
| work-tree subdirectory | rc 0, root (resolved real path, e.g. `/private/tmp/...` on macOS) | `false` | `false` |
| `.git` directory | rc 128 "must be run in a work tree" | `false` | `true` |
| bare repository | rc 128 | `true` | **`true`** |

So the check order is: git available → bare → inside git dir → work-tree root. A bare repository also reports `inside-git-dir`.

**Test conventions** (no tests in this repo; the team's convention is taken from `CreativeCodersTeam/Core`)
- `Core/tests/CreativeCoders.Cli.Tests/Hosting/DefaultCliHostBuilderTests.cs`: class `<Type>Tests`, `[Fact]`, names like
  `Build_WithHelpEnabled_RegistersHelpHandlerAndSettings`, `// Arrange / // Act / // Assert`, FakeItEasy `A.Fake<T>()`,
  AwesomeAssertions `.Should()`. C-1 adopts these names and adds `[Trait("Requirement", "<ID>")]`.
- Mock boundaries (new, decided in this plan): `IGitClient` (fake in unit tests, real `GitCliClient` in integration tests),
  `System.IO.Abstractions.IFileSystem` (`MockFileSystem` in unit tests; real file system in integration tests),
  `ITemplateSource` (fake only to test path guarding), Spectre `TestConsole` for text rendering.

**Cross-cutting patterns:** none in this repo yet. Core repo's guidance "Use IAnsiConsole via dependency injection" is followed
for text output. JSON output bypasses Spectre: whether Spectre wraps long lines on redirected stdout is unverified, so the envelope goes through `IJsonOutput` → `Console.Out` (FR-22).

**Looked for and not found:** tests, CI, `.gitattributes`, `CLAUDE.md`/`AGENTS.md` in this repo, ADR folder,
`build/Program.cs` (mentioned in `Directory.Packages.props:7`), any existing process or file-system abstraction.

## 4. Scope

**Covered:** FR-1…FR-28, NFR-1…NFR-8, AC-1…AC-23, IF-1…IF-7 (IF assigned by this plan, see Spec Feedback).

**Not in this plan:**
- CI workflow (GitHub Actions OS matrix): later, separately (C-5). The cross-OS part of AC-19 and AC-22 is under Open Questions.
- Everything in spec §9 Out of Scope.

## 5. File Structure

Paths are relative to the repository root. `Core` = `src/CreativeCoders.ShadeKit.Core`, `Cli` = `src/CreativeCoders.ShadeKit.Cli`,
`UT` = `tests/CreativeCoders.ShadeKit.Core.UnitTests`, `IT` = `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests`.

| Path | Status | Responsibility | Tasks |
|---|---|---|---|
| `ShadeKitCore.slnx` | changed | adds both test projects under `/tests/` | #1 |
| `Directory.Packages.props` | changed | adds `System.IO.Abstractions`, `System.IO.Abstractions.TestingHelpers` 22.3.0 | #1 |
| `.gitattributes` | new | keeps the templates LF on every checkout | #3 |
| `Core/CreativeCoders.ShadeKit.Core.csproj` | changed | `System.IO.Abstractions` reference (#1), embedded template resources (#3), `InternalsVisibleTo` UT (#1) | #1, #3 |
| `Core/Git/IGitClient.cs` | new | the git abstraction (IF-7) | #1 |
| `Core/Git/GitCliClient.cs` | new | `IGitClient` over the `git` executable | #1 |
| `Core/Output/Envelope.cs` | new | envelope model `{ ok, data, warnings, error }` (IF-4) | #2 |
| `Core/Output/ShadeKitError.cs` | new | `{ code, message }` error | #2 |
| `Core/Output/ShadeKitWarning.cs` | new | `{ code, message }` warning | #2 |
| `Core/Output/ShadeKitCodes.cs` | new | the code table of §6.6 (IF-6) | #2 |
| `Core/Output/ShadeKitExitCodes.cs` | new | exit codes 0/1/2 (FR-23) | #2 |
| `Core/Output/ShadeKitJson.cs` | new | shared JSON serialisation (camelCase, 2 spaces, LF, final newline) | #2 |
| `Core/Config/ShadeKitConfig.cs` | new | `config.json` model and defaults (IF-2, FR-9) | #2 |
| `Core/Init/InitData.cs` | new | `InitData`, `InitEntry`, `EntryResult` (IF-5) | #2 |
| `Core/Templates/ShippedTemplate.cs` | new | one shipped template (relative path + bytes) | #3 |
| `Core/Templates/ITemplateSource.cs` | new | access to shipped templates | #3 |
| `Core/Templates/EmbeddedTemplateSource.cs` | new | reads the embedded resources | #3 |
| `Core/Templates/Resources/*.md`, `Core/Templates/Resources/checks/*.md` | changed | content cleanup (FR-25, C-4) | #12 |
| `Core/AgentFiles/ManagedSection.cs` | new | section text and markers (IF-3, FR-16) | #4 |
| `Core/AgentFiles/ManagedSectionEditor.cs` | new | replace / append / unchanged / malformed decision on a file's text | #4 |
| `Core/AgentFiles/LineEndings.cs` | new | line-ending detection and conversion (FR-27) | #4 |
| `Core/AgentFiles/AgentFilesWriter.cs` | new | applies the section to `AGENTS.md` (#8) and `CLAUDE.md` (#9) | #8, #9 |
| `Core/Init/RepositoryLocator.cs` | new | precondition checks and root resolution via `IGitClient` | #5 |
| `Core/Init/InitRequest.cs` | new | input of `InitService` | #5 |
| `Core/Init/InitOutcome.cs` | new | result of `InitService` (data / warnings / error, exit code, envelope) | #5 |
| `Core/Init/InitService.cs` | new / changed | orchestrates `init` | #5, #7, #8, #9, #10 |
| `Core/Init/ShadeKitPaths.cs` | new | FR-7 path list, path guard (NFR-7) | #7 |
| `Core/Init/ShadeKitStructureWriter.cs` | new | creates missing `.shadekit/` paths, skips existing ones | #7 |
| `docs/shade-kit-initial-concept.md` | changed | concept update (FR-26) | #12 |
| `Cli/CreativeCoders.ShadeKit.Cli.csproj` | changed | `InternalsVisibleTo` IT | #6 |
| `Cli/Program.cs` | changed | `Main` → `ShadeKitApp.RunAsync` | #6, #11 |
| `Cli/ShadeKitApp.cs` | new | host creation, DI registration, CLI version | #6, #11 |
| `Cli/Init/InitOptions.cs` | new | options of `init` (`--json`, `AllArgsMustMatch`) | #6 |
| `Cli/Init/InitCommand.cs` | new | `[CliCommand(["init"])]`: calls `InitService`, renders | #6 |
| `Cli/Output/IJsonOutput.cs` | new | writes a JSON document to raw stdout | #6 |
| `Cli/Output/ConsoleJsonOutput.cs` | new | `IJsonOutput` over `Console.Out` | #6 |
| `Cli/Output/InitTextRenderer.cs` | new | text rendering of an `InitOutcome` | #6 |
| `Cli/UsageErrorBoundary.cs` | new | parse-exception handling and exit-code mapping (FR-28) | #11 |
| `UT/CreativeCoders.ShadeKit.Core.UnitTests.csproj` | new | unit test project; links the template sources as test content (#3) | #1, #3 |
| `UT/Git/GitCliClientTests.cs` | new | `GitCliClient` without git (missing executable) | #1 |
| `UT/Output/EnvelopeTests.cs` | new | IF-4 | #2 |
| `UT/Output/ShadeKitCodesTests.cs` | new | IF-6 | #2 |
| `UT/Output/ShadeKitJsonTests.cs` | new | NFR-4 (JSON format) | #2 |
| `UT/Config/ShadeKitConfigTests.cs` | new | IF-2, FR-9 | #2 |
| `UT/Init/InitDataJsonTests.cs` | new | IF-5 | #2 |
| `UT/Templates/EmbeddedTemplateSourceTests.cs` | new | FR-7 (template set), FR-8, NFR-4 | #3 |
| `UT/Templates/TemplateContentTests.cs` | new | AC-17 | #12 |
| `UT/AgentFiles/ManagedSectionTests.cs` | new | IF-3, FR-16 | #4 |
| `UT/AgentFiles/ManagedSectionEditorTests.cs` | new | FR-17, FR-18, FR-19, FR-27 | #4 |
| `UT/AgentFiles/LineEndingsTests.cs` | new | FR-27 | #4 |
| `UT/AgentFiles/AgentFilesWriterTests.cs` | new | FR-12 (#8), FR-13–FR-15 (#9) | #8, #9 |
| `UT/Init/RepositoryLocatorTests.cs` | new | FR-1–FR-5 | #5 |
| `UT/Init/InitServicePreconditionTests.cs` | new | AC-6 | #5 |
| `UT/Init/ShadeKitStructureWriterTests.cs` | new | FR-7, FR-10, FR-11, NFR-4, NFR-7 | #7 |
| `UT/Init/InitServiceTests.cs` | new | NFR-1 | #7 |
| `UT/Init/InitServiceIoErrorTests.cs` | new | FR-24, AC-15 | #10 |
| `UT/TestDoubles/FaultyFileSystem.cs` | new | `MockFileSystem` whose n-th file write throws `IOException` | #10 |
| `IT/CreativeCoders.ShadeKit.Cli.IntegrationTests.csproj` | new | integration test project (refs Cli + Core) | #1 |
| `IT/Infrastructure/TempDirectory.cs` | new | temporary directory with guaranteed cleanup | #1 |
| `IT/Infrastructure/TempGitRepository.cs` | new | temporary real git repository (work tree / bare) | #1 |
| `IT/Infrastructure/ShadeKitProcess.cs` | new | runs `dotnet shade-kit.dll` as a child process | #6 |
| `IT/Infrastructure/GitStateSnapshot.cs` | new | git status / refs / HEAD / config snapshot for AC-16 | #11 |
| `IT/Git/GitCliClientTests.cs` | new | FR-20, IF-7, FR-6 against real git | #1 |
| `IT/Architecture/ArchitectureTests.cs` | new | NFR-8, AC-23 | #6 |
| `IT/Init/InitCommandTests.cs` | new | IF-1, FR-22, NFR-3 | #6 |
| `IT/Init/InitPreconditionTests.cs` | new | AC-3, AC-4, AC-5 | #6 |
| `IT/Output/InitTextRendererTests.cs` | new | FR-21 (in-process, `TestConsole`) | #6 |
| `IT/Init/InitStructureTests.cs` | new | AC-1, AC-7, AC-8 | #7 |
| `IT/Init/InitAgentsMdTests.cs` | new | AC-12, AC-13, AC-20, AC-21 | #8 |
| `IT/Init/InitAgentFilesTests.cs` | new | AC-2, AC-9, AC-10, AC-11 | #9 |
| `IT/Boundary/UsageErrorBoundaryTests.cs` | new | FR-23, FR-28 (in-process) | #11 |
| `IT/Init/InitUsageTests.cs` | new | AC-14, AC-22 | #11 |
| `IT/Init/InitRunGuaranteeTests.cs` | new | AC-16, AC-19 | #11 |

## 6. Tasks

Test-name convention for every Verifies entry: `Class.Method`, and the test carries `[Trait("Requirement", "<ID>")]` (C-1).

### Task #1 — Test projects and git abstraction

Goal: Both test projects exist and run. All git access goes through `IGitClient`, implemented over the `git` CLI (FR-20, IF-7, FR-5, FR-6). This is precondition I-3 of the spec.
Depends on: none
Parallel with: —
Status: ready

Consumes:
- nothing from other tasks

Provides:
- `public interface IGitClient` (namespace `CreativeCoders.ShadeKit.Core.Git`) — for #5, #6
  - `Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)`
  - `Task<string?> GetWorkingTreeRootAsync(string directory, CancellationToken cancellationToken = default)` — `null` when `directory` is not inside a work tree
  - `Task<bool> IsBareRepositoryAsync(string directory, CancellationToken cancellationToken = default)` — `false` when not a repository
  - `Task<bool> IsInsideGitDirAsync(string directory, CancellationToken cancellationToken = default)` — `false` when not a repository
- `public sealed class GitCliClient(string gitExecutable = "git") : IGitClient` — for #6
- test projects `UT`, `IT` in `ShadeKitCore.slnx`; CPM entries `System.IO.Abstractions` / `.TestingHelpers` 22.3.0 — for #2–#12
- `IT` helpers — for #6–#11:
  - `sealed class TempDirectory : IDisposable` — `static TempDirectory Create()`, `string Path` (resolved real path), deletes recursively (read-only attributes cleared) in `Dispose`
  - `sealed class TempGitRepository : IDisposable` — `static Task<TempGitRepository> CreateAsync()`, `static Task<TempGitRepository> CreateBareAsync()`, `string Root`, `string GitDirectory`, `Task<string> RunGitAsync(params string[] args)`
  - environment variable `GIT_CEILING_DIRECTORIES` set to the temp base for every git and CLI child process

Files: `ShadeKitCore.slnx` (changed), `Directory.Packages.props` (changed), `Core/CreativeCoders.ShadeKit.Core.csproj` (changed), `Core/Git/IGitClient.cs` (new), `Core/Git/GitCliClient.cs` (new), `UT/CreativeCoders.ShadeKit.Core.UnitTests.csproj` (new), `UT/Git/GitCliClientTests.cs` (new), `IT/CreativeCoders.ShadeKit.Cli.IntegrationTests.csproj` (new), `IT/Infrastructure/TempDirectory.cs` (new), `IT/Infrastructure/TempGitRepository.cs` (new), `IT/Git/GitCliClientTests.cs` (new)

Verifies:
  IF-7  → contract  `GitCliClientTests.Queries_Location_ReturnExpectedAnswers` (IT; theory: not a repository, work-tree subdirectory, `.git` directory, bare repository → the four answers from the table in §3)
  FR-20 → contract  `GitCliClientTests.GetWorkingTreeRootAsync_Subdirectory_ReturnsTopLevel` (IT)
  FR-20 → manual    reviewer checks that no file outside `Core/Git/GitCliClient.cs` uses `System.Diagnostics.Process` / `ProcessStartInfo` — reviewer
  FR-5  → contract  `GitCliClientTests.IsAvailableAsync_ExecutableMissing_ReturnsFalse` (UT; `new GitCliClient("shade-kit-no-such-git")`)
  FR-6  → contract  `GitCliClientTests.AllQueries_Repository_LeaveGitStateUnchanged` (IT; `.git/config`, `HEAD`, refs byte-identical after all four queries)

Todos:
- [ ] Test `GitCliClientTests.Queries_Location_ReturnExpectedAnswers` for IF-7 — failing
  - first create `UT`, `IT` projects (`xunit.v3`, `AwesomeAssertions`, `FakeItEasy`; IT also references Cli and Core) and add them to `ShadeKitCore.slnx`
  - add `TempDirectory`, `TempGitRepository` (cleanup in `Dispose`, also on failure; resolve the real path, e.g. `/private/tmp`)
- [ ] Test `GitCliClientTests.GetWorkingTreeRootAsync_Subdirectory_ReturnsTopLevel` for FR-20 — failing
- [ ] Test `GitCliClientTests.IsAvailableAsync_ExecutableMissing_ReturnsFalse` for FR-5 — failing
- [ ] Test `GitCliClientTests.AllQueries_Repository_LeaveGitStateUnchanged` for FR-6 — failing
- [ ] Add `System.IO.Abstractions` / `System.IO.Abstractions.TestingHelpers` 22.3.0 to `Directory.Packages.props`; reference `System.IO.Abstractions` from Core, TestingHelpers from UT; `InternalsVisibleTo` UT in Core
- [ ] Implement `IGitClient` and `GitCliClient`: `ProcessStartInfo` with `ArgumentList` (no shell), stdin redirected and closed, stdout/stderr captured; `Win32Exception` on start → `IsAvailableAsync` = `false`; exit code ≠ 0 → `false` / `null`; only `rev-parse --show-toplevel | --is-bare-repository | --is-inside-git-dir` and `--version`
- [ ] Verify that `dotnet test ShadeKitCore.slnx` runs both projects with Microsoft.Testing.Platform (global.json) and that a test failure fails the run
- [ ] XML documentation for `IGitClient` and `GitCliClient`
- [ ] Reviewer step for FR-20 (manual) noted in the task's review

Done when: all Verifies tests pass, `dotnet build` and `dotnet test` green, no temporary directory left after the test run.

### Task #2 — Core JSON contracts: envelope, codes, config, init data

Goal: The shared envelope, the code table, `config.json`, and the `init` data payload serialise exactly as the spec fixes them (IF-2, IF-4, IF-5, IF-6, FR-9, NFR-4).
Depends on: #1
Parallel with: #3, #4
Status: ready

Consumes:
- `UT` project — from #1

Provides (namespace `CreativeCoders.ShadeKit.Core.Output` unless stated) — for #5–#11:
- `public sealed record ShadeKitError(string Code, string Message)`
- `public sealed record ShadeKitWarning(string Code, string Message)`
- `public static class ShadeKitCodes` — `const string NotAGitRepo = "not-a-git-repo"`, `BareRepo = "bare-repo"`, `InsideGitDir = "inside-git-dir"`, `GitNotFound = "git-not-found"`, `IoError = "io-error"`, `UsageError = "usage-error"`, `ManagedSectionMalformed = "managed-section-malformed"`
- `public static class ShadeKitExitCodes` — `const int Success = 0`, `Failure = 1`, `Usage = 2`
- `public sealed record Envelope<TData>(bool Ok, TData? Data, IReadOnlyList<ShadeKitWarning> Warnings, ShadeKitError? Error) where TData : class` with `static Envelope<TData> Success(TData data, IReadOnlyList<ShadeKitWarning> warnings)` and `static Envelope<TData> Failure(ShadeKitError error, IReadOnlyList<ShadeKitWarning> warnings)`
- `public static class ShadeKitJson` — `static string Serialize<T>(T value)`: camelCase properties, no dictionary key policy, nulls written, enums as camelCase strings, indent 2 spaces, `NewLine = "\n"`, result ends with `"\n"`
- `CreativeCoders.ShadeKit.Core.Config.ShadeKitConfig` — `public sealed record ShadeKitConfig(int SchemaVersion, string DefaultProfile, IReadOnlyDictionary<string, string> Trackers, string Report, decimal? CoverageThreshold, string InitializedWith)` with `static ShadeKitConfig CreateDefault(string cliInformationalVersion)` (strips everything from the first `+`)
- `CreativeCoders.ShadeKit.Core.Init`: `public enum EntryResult { Created, Skipped, Updated, Unchanged }`, `public sealed record InitEntry(string Path, EntryResult Result)`, `public sealed record InitData(string Root, IReadOnlyList<InitEntry> Entries)`

Files: `Core/Output/Envelope.cs`, `Core/Output/ShadeKitError.cs`, `Core/Output/ShadeKitWarning.cs`, `Core/Output/ShadeKitCodes.cs`, `Core/Output/ShadeKitExitCodes.cs`, `Core/Output/ShadeKitJson.cs`, `Core/Config/ShadeKitConfig.cs`, `Core/Init/InitData.cs` (all new); `UT/Output/EnvelopeTests.cs`, `UT/Output/ShadeKitCodesTests.cs`, `UT/Output/ShadeKitJsonTests.cs`, `UT/Config/ShadeKitConfigTests.cs`, `UT/Init/InitDataJsonTests.cs` (all new)

Verifies:
  IF-4  → contract  `EnvelopeTests.Serialize_SuccessAndFailure_MatchesEnvelopeContract` (camelCase; `warnings` always an array; success: `error: null`; failure: `ok: false`, `data: null`, `error: { code, message }`)
  IF-5  → contract  `InitDataJsonTests.Serialize_InitData_WritesRootAndEntriesWithLowercaseResults`
  IF-6  → contract  `ShadeKitCodesTests.Codes_CodeTable_MatchSpecifiedValues` (theory, one row per §6.6 code)
  IF-2  → contract  `ShadeKitConfigTests.Serialize_DefaultConfig_MatchesConfigContract` (exact text of §6.3 with the given version)
  FR-9  → unit      `ShadeKitConfigTests.CreateDefault_InformationalVersion_SetsDefaultsAndStripsBuildMetadata` (rows: `1.2.0+abc123` → `1.2.0`; `1.2.0` → `1.2.0`; `0.9.0-cli-init-repo.1+5.Branch.x.Sha.y` → `0.9.0-cli-init-repo.1`)
  NFR-4 → automated `ShadeKitJsonTests.Serialize_AnyValue_UsesTwoSpaceIndentLfAndTrailingNewline`

Todos:
- [ ] Test `EnvelopeTests.Serialize_SuccessAndFailure_MatchesEnvelopeContract` for IF-4 — failing
- [ ] Test `InitDataJsonTests.Serialize_InitData_WritesRootAndEntriesWithLowercaseResults` for IF-5 — failing
- [ ] Test `ShadeKitCodesTests.Codes_CodeTable_MatchSpecifiedValues` for IF-6 — failing
- [ ] Test `ShadeKitConfigTests.Serialize_DefaultConfig_MatchesConfigContract` for IF-2 — failing
- [ ] Test `ShadeKitConfigTests.CreateDefault_InformationalVersion_SetsDefaultsAndStripsBuildMetadata` for FR-9 — failing
- [ ] Test `ShadeKitJsonTests.Serialize_AnyValue_UsesTwoSpaceIndentLfAndTrailingNewline` for NFR-4 — failing
- [ ] Implement the records, `ShadeKitCodes`, `ShadeKitExitCodes`, `ShadeKitJson` (System.Text.Json; set `NewLine` explicitly, because the default follows `Environment.NewLine`; property order of `ShadeKitConfig` = §6.3)
- [ ] XML documentation for all public types

Done when: all Verifies tests pass, build and full test run green.

### Task #3 — Embedded template source

Goal: The ten shipped templates are embedded resources of Core and readable byte for byte under their relative names (FR-7 template set, FR-8, NFR-4).
Depends on: #1
Parallel with: #2, #4
Status: ready

Consumes:
- `UT` project — from #1

Provides (namespace `CreativeCoders.ShadeKit.Core.Templates`) — for #7, #12:
- `public sealed record ShippedTemplate(string RelativePath, ReadOnlyMemory<byte> Content)` — `RelativePath` relative to `templates/`, separator `/` (e.g. `checks/definition-of-ready.md`)
- `public interface ITemplateSource { IReadOnlyList<ShippedTemplate> GetTemplates(); }`
- `public sealed class EmbeddedTemplateSource : ITemplateSource`

Files: `.gitattributes` (new), `Core/CreativeCoders.ShadeKit.Core.csproj` (changed), `Core/Templates/ShippedTemplate.cs`, `Core/Templates/ITemplateSource.cs`, `Core/Templates/EmbeddedTemplateSource.cs` (new), `UT/Templates/EmbeddedTemplateSourceTests.cs` (new), `UT/CreativeCoders.ShadeKit.Core.UnitTests.csproj` (changed: links the template source files as test content)

Verifies:
  FR-7  → contract  `EmbeddedTemplateSourceTests.GetTemplates_Embedded_ReturnsExactlyTheTenShippedTemplates`
  FR-8  → unit      `EmbeddedTemplateSourceTests.GetTemplates_Embedded_ContentIsByteIdenticalToSourceFile` (theory per template)
  NFR-4 → automated `EmbeddedTemplateSourceTests.GetTemplates_Embedded_ContainNoCarriageReturnAndNoBom`

Todos:
- [ ] Test `EmbeddedTemplateSourceTests.GetTemplates_Embedded_ReturnsExactlyTheTenShippedTemplates` for FR-7 — failing
- [ ] Test `EmbeddedTemplateSourceTests.GetTemplates_Embedded_ContentIsByteIdenticalToSourceFile` for FR-8 — failing
  - UT links `Core/Templates/Resources/**` as `None` items with `CopyToOutputDirectory` under `ShippedTemplateSources/`
- [ ] Test `EmbeddedTemplateSourceTests.GetTemplates_Embedded_ContainNoCarriageReturnAndNoBom` for NFR-4 — failing
- [ ] `EmbeddedResource Include="Templates/Resources/**/*.md"` with a fixed `LogicalName` prefix; `EmbeddedTemplateSource` maps resource names to `RelativePath` and normalises `\` to `/` (`%(RecursiveDir)` uses `\` on Windows)
- [ ] `.gitattributes`: `src/CreativeCoders.ShadeKit.Core/Templates/Resources/** text eol=lf`
- [ ] XML documentation for the public types

Done when: all Verifies tests pass, build and full test run green.

### Task #4 — Managed section editor

Goal: Pure text logic that decides for a file's content whether the managed section is replaced, appended, unchanged, or malformed, in the file's line ending (IF-3, FR-16, FR-17, FR-18, FR-19, FR-27).
Depends on: #1
Parallel with: #2, #3
Status: ready

Consumes:
- `UT` project — from #1

Provides (namespace `CreativeCoders.ShadeKit.Core.AgentFiles`) — for #8, #9:
- `public static class ManagedSection` — `const string BeginMarker = "<!-- shade-kit:begin -->"`, `const string EndMarker = "<!-- shade-kit:end -->"`, `static string Text { get; }` (§6.4 wording, LF, from begin marker through end marker, no trailing line break)
- `public enum ManagedSectionChange { Replaced, Appended, Unchanged, Malformed }`
- `public sealed record ManagedSectionEdit(ManagedSectionChange Change, string? NewContent)` — `NewContent` is `null` for `Unchanged` and `Malformed`
- `public static class ManagedSectionEditor { static ManagedSectionEdit Apply(string existingContent); }`
- `public enum LineEnding { Lf, CrLf }`
- `public static class LineEndings { static LineEnding Detect(string content); static string Convert(string lfText, LineEnding lineEnding); }`

Files: `Core/AgentFiles/ManagedSection.cs`, `Core/AgentFiles/ManagedSectionEditor.cs`, `Core/AgentFiles/LineEndings.cs` (new); `UT/AgentFiles/ManagedSectionTests.cs`, `UT/AgentFiles/ManagedSectionEditorTests.cs`, `UT/AgentFiles/LineEndingsTests.cs` (new)

Verifies:
  IF-3  → contract  `ManagedSectionTests.Text_Always_MatchesSpecifiedWording` (exact §6.4 text)
  FR-16 → unit      `ManagedSectionTests.Text_Always_ContainsRequiredNotesAndNoCommitNote`
  FR-17 → unit      `ManagedSectionEditorTests.Apply_OneMarkerPair_ReplacesOnlyBetweenMarkersOrReportsUnchanged` (theory: different content → `Replaced`, outside text unchanged; identical → `Unchanged`)
  FR-18 → unit      `ManagedSectionEditorTests.Apply_NoMarkers_AppendsSectionAfterOneBlankLine` (rows: file ends with line break / without)
  FR-19 → unit      `ManagedSectionEditorTests.Apply_MalformedMarkers_ReturnsMalformed` (rows: begin only, end only, end before begin, two pairs)
  FR-27 → unit      `LineEndingsTests.Detect_Content_ReturnsCrLfOnlyWhenEveryBreakIsCrLf` (rows: only CRLF, only LF, mixed, no break)
  FR-27 → unit      `ManagedSectionEditorTests.Apply_CrLfContent_WritesEveryAddedBreakAsCrLf` (replace and append; `Unchanged` compares in CRLF)

Todos:
- [ ] Test `ManagedSectionTests.Text_Always_MatchesSpecifiedWording` for IF-3 — failing
- [ ] Test `ManagedSectionTests.Text_Always_ContainsRequiredNotesAndNoCommitNote` for FR-16 — failing
- [ ] Test `ManagedSectionEditorTests.Apply_OneMarkerPair_ReplacesOnlyBetweenMarkersOrReportsUnchanged` for FR-17 — failing
- [ ] Test `ManagedSectionEditorTests.Apply_NoMarkers_AppendsSectionAfterOneBlankLine` for FR-18 — failing
- [ ] Test `ManagedSectionEditorTests.Apply_MalformedMarkers_ReturnsMalformed` for FR-19 — failing
- [ ] Test `LineEndingsTests.Detect_Content_ReturnsCrLfOnlyWhenEveryBreakIsCrLf` for FR-27 — failing
- [ ] Test `ManagedSectionEditorTests.Apply_CrLfContent_WritesEveryAddedBreakAsCrLf` for FR-27 — failing
- [ ] Implement `ManagedSection`, `LineEndings`, `ManagedSectionEditor`
  - markers are found as ordinal substrings; well-formed = exactly one begin, exactly one end, begin before end
  - replace = the span from the start of the begin marker through the end of the end marker is replaced by `Convert(Text, Detect(content))`
  - append = missing final line break added, one empty line, section, final line break, all in `Detect(content)`
- [ ] XML documentation for the public types

Done when: all Verifies tests pass, build and full test run green.

### Task #5 — Core preconditions and `InitService` shell

Goal: `InitService` resolves the repository root through `IGitClient` and fails with the right code before any write (FR-1–FR-5, AC-6).
Depends on: #1, #2, #3
Parallel with: #4
Status: ready

Consumes:
- `IGitClient` — from #1
- `ShadeKitError`, `ShadeKitWarning`, `ShadeKitCodes`, `ShadeKitExitCodes`, `Envelope<TData>`, `InitData`, `InitEntry` — from #2
- `System.IO.Abstractions.IFileSystem`, `MockFileSystem` — from #1 (packages)
- `ITemplateSource` — from #3 (constructor parameter only)

Provides (namespace `CreativeCoders.ShadeKit.Core.Init`) — for #6–#11:
- `public sealed record RepositoryLocation(string? Root, ShadeKitError? Error)`
- `public sealed class RepositoryLocator(IGitClient git)` — `Task<RepositoryLocation> LocateAsync(string startDirectory, CancellationToken cancellationToken = default)`; order: available → bare → inside git dir → work-tree root
- `public sealed record InitRequest(string StartDirectory, string CliInformationalVersion)`
- `public sealed record InitOutcome(InitData? Data, IReadOnlyList<ShadeKitWarning> Warnings, ShadeKitError? Error)` with `bool Ok`, `int ExitCode` (0 / 1), `Envelope<InitData> ToEnvelope()`
- `public sealed class InitService(IGitClient git, IFileSystem fileSystem, ITemplateSource templates)` — `Task<InitOutcome> InitializeAsync(InitRequest request, CancellationToken cancellationToken = default)`; in this task: on success `Data = new InitData(root, [])`

Files: `Core/Init/RepositoryLocator.cs`, `Core/Init/InitRequest.cs`, `Core/Init/InitOutcome.cs`, `Core/Init/InitService.cs` (new); `UT/Init/RepositoryLocatorTests.cs`, `UT/Init/InitServicePreconditionTests.cs` (new)

Verifies:
  FR-1 → unit       `RepositoryLocatorTests.LocateAsync_WorkTreeSubdirectory_ReturnsRootReportedByGit`
  FR-2 → unit       `RepositoryLocatorTests.LocateAsync_NotARepository_ReturnsNotAGitRepo`
  FR-3 → unit       `RepositoryLocatorTests.LocateAsync_BareRepository_ReturnsBareRepo` (fake also reports inside-git-dir = true)
  FR-4 → unit       `RepositoryLocatorTests.LocateAsync_InsideGitDir_ReturnsInsideGitDir`
  FR-5 → unit       `RepositoryLocatorTests.LocateAsync_GitUnavailable_ReturnsGitNotFoundWithoutFurtherQueries`
  AC-6 → acceptance `InitServicePreconditionTests.InitializeAsync_GitUnavailable_FailsWithGitNotFoundAndWritesNothing` (Core boundary with fake `IGitClient` + `MockFileSystem`, per spec §7 test approach; asserts `ExitCode` 1 and an unchanged file system)

Todos:
- [ ] Test `RepositoryLocatorTests.LocateAsync_WorkTreeSubdirectory_ReturnsRootReportedByGit` for FR-1 — failing
- [ ] Test `RepositoryLocatorTests.LocateAsync_NotARepository_ReturnsNotAGitRepo` for FR-2 — failing
- [ ] Test `RepositoryLocatorTests.LocateAsync_BareRepository_ReturnsBareRepo` for FR-3 — failing
- [ ] Test `RepositoryLocatorTests.LocateAsync_InsideGitDir_ReturnsInsideGitDir` for FR-4 — failing
- [ ] Test `RepositoryLocatorTests.LocateAsync_GitUnavailable_ReturnsGitNotFoundWithoutFurtherQueries` for FR-5 — failing
- [ ] Test `InitServicePreconditionTests.InitializeAsync_GitUnavailable_FailsWithGitNotFoundAndWritesNothing` for AC-6 — failing
- [ ] Implement `RepositoryLocator`, `InitRequest`, `InitOutcome`, `InitService` (preconditions only); error messages name the start directory
- [ ] XML documentation for the public types

Done when: all Verifies tests pass, build and full test run green.

### Task #6 — CLI `init` command (end-to-end slice for preconditions)

Goal: `shade-kit init [--json]` runs end to end through the CreativeCoders host. Precondition failures produce the right envelope, exit code, and text (IF-1, FR-21, FR-22, NFR-3, NFR-8, AC-3, AC-4, AC-5, AC-23).
Depends on: #1, #2, #3, #5
Parallel with: #4
Status: ready

Consumes:
- `InitService.InitializeAsync(InitRequest, CancellationToken)`, `InitRequest`, `InitOutcome` — from #5
- `ShadeKitJson.Serialize<T>(T)` — from #2
- `GitCliClient`, `TempDirectory`, `TempGitRepository` — from #1
- `EmbeddedTemplateSource` — from #3
- framework: `CliHostBuilder.Create()`, `ICliHost.RunAsync`, `[CliCommand]`, `ICliCommand<TOptions>`, `CommandResult`, `[Options(AllArgsMustMatch = true)]`, `[OptionParameter]` (CreativeCoders 6.10.0)

Provides:
- `public sealed class InitOptions` — `[Options(AllArgsMustMatch = true)]`, `[OptionParameter("json")] public bool Json { get; set; }` — for #11
- `public sealed class InitCommand(InitService initService, IJsonOutput jsonOutput, IAnsiConsole console) : ICliCommand<InitOptions>` with `[CliCommand(["init"], Description = "...")]`; calls `InitializeAsync(new InitRequest(Environment.CurrentDirectory, ShadeKitApp.CliInformationalVersion))`, returns `new CommandResult(outcome.ExitCode)` — for #11
- `internal static class ShadeKitApp` — `static string CliInformationalVersion { get; }` (from `AssemblyInformationalVersionAttribute` of the CLI assembly), `static ICliHost CreateHost()` (explicit `ScanAssemblies(typeof(ShadeKitApp).Assembly)`, `SkipScanEntryAssembly()`, registers `IGitClient` → `GitCliClient`, `IFileSystem` → `FileSystem`, `ITemplateSource` → `EmbeddedTemplateSource`, `InitService`, `IJsonOutput` → `ConsoleJsonOutput`), `static Task<int> RunAsync(string[] args)` — for #11
- `public interface IJsonOutput { void Write(string json); }`, `internal sealed class ConsoleJsonOutput : IJsonOutput` (writes to `Console.Out` and flushes)
- `internal static class InitTextRenderer { static void Render(InitOutcome outcome, IAnsiConsole console); }` (root, one line per entry with result, warnings yellow, error red; paths escaped with `Markup.Escape`)
- `IT` helper `static class ShadeKitProcess` — `static Task<ProcessResult> RunAsync(string workingDirectory, params string[] args)`, `sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError)`; runs `dotnet <IT output>/shade-kit.dll`, stdin closed, 60 s timeout, `GIT_CEILING_DIRECTORIES` set — for #7–#11

Files: `Cli/CreativeCoders.ShadeKit.Cli.csproj` (changed), `Cli/Program.cs` (changed), `Cli/ShadeKitApp.cs`, `Cli/Init/InitOptions.cs`, `Cli/Init/InitCommand.cs`, `Cli/Output/IJsonOutput.cs`, `Cli/Output/ConsoleJsonOutput.cs`, `Cli/Output/InitTextRenderer.cs` (new); `IT/Infrastructure/ShadeKitProcess.cs`, `IT/Architecture/ArchitectureTests.cs`, `IT/Init/InitCommandTests.cs`, `IT/Init/InitPreconditionTests.cs`, `IT/Output/InitTextRendererTests.cs` (new)

Verifies:
  IF-1  → contract   `InitCommandTests.InitCommand_Attributes_DeclareInitWithJsonSwitchAndStrictOptions` (reflection: `[CliCommand(["init"])]`, `InitOptions` with `AllArgsMustMatch = true` and a `bool` `[OptionParameter("json")]`)
  FR-21 → unit       `InitTextRendererTests.Render_Outcome_PrintsRootEntriesWarningsAndErrors` (in-process, Spectre `TestConsole`; theory: success with entries and warning, failure)
  FR-22 → contract   `InitCommandTests.Init_JsonOutsideRepository_StdoutIsExactlyOneEnvelope` (stdout parses as one JSON document, nothing before or after)
  NFR-3 → automated  `InitCommandTests.Init_StdinClosed_CompletesWithoutWaitingForInput`
  NFR-8 → automated  `ArchitectureTests.CoreAssembly_TransitiveReferences_ContainNoCliFramework` (recursive walk of `GetReferencedAssemblies()` from the Core assembly: no name starting with `CreativeCoders.Cli.`)
  AC-3  → acceptance `InitPreconditionTests.Init_NotARepository_FailsWithNotAGitRepoAndLeavesDirectoryUnchanged`
  AC-4  → acceptance `InitPreconditionTests.Init_BareRepository_FailsWithBareRepoAndWritesNothing`
  AC-5  → acceptance `InitPreconditionTests.Init_InsideGitDirectory_FailsWithInsideGitDirAndWritesNothing`
  AC-23 → acceptance `ArchitectureTests.CliFramework_ReferencesAndDiscovery_OnlyCliUsesFrameworkAndHostRunsInit` (CLI assembly references `CreativeCoders.Cli.Core` and `CreativeCoders.Cli.Hosting`; Core does not; `shade-kit init --json` in a non-repository returns the `not-a-git-repo` envelope, which proves discovery)

Todos:
- [ ] Test `InitCommandTests.InitCommand_Attributes_DeclareInitWithJsonSwitchAndStrictOptions` for IF-1 — failing
- [ ] Test `InitTextRendererTests.Render_Outcome_PrintsRootEntriesWarningsAndErrors` for FR-21 — failing
- [ ] Test `InitCommandTests.Init_JsonOutsideRepository_StdoutIsExactlyOneEnvelope` for FR-22 — failing
  - add `ShadeKitProcess`; verify that `shade-kit.dll` and `shade-kit.runtimeconfig.json` land in the IT output through the project reference (fallback, recorded in the Change Log: IT locates the CLI's own `bin/<Configuration>/net10.0/` through an `AssemblyMetadata` attribute set from MSBuild)
- [ ] Test `InitCommandTests.Init_StdinClosed_CompletesWithoutWaitingForInput` for NFR-3 — failing
- [ ] Test `ArchitectureTests.CoreAssembly_TransitiveReferences_ContainNoCliFramework` for NFR-8 — failing
- [ ] Test `InitPreconditionTests.Init_NotARepository_FailsWithNotAGitRepoAndLeavesDirectoryUnchanged` for AC-3 — failing
- [ ] Test `InitPreconditionTests.Init_BareRepository_FailsWithBareRepoAndWritesNothing` for AC-4 — failing
- [ ] Test `InitPreconditionTests.Init_InsideGitDirectory_FailsWithInsideGitDirAndWritesNothing` for AC-5 — failing
- [ ] Test `ArchitectureTests.CliFramework_ReferencesAndDiscovery_OnlyCliUsesFrameworkAndHostRunsInit` for AC-23 — failing
- [ ] Implement `InitOptions`, `InitCommand`, `IJsonOutput`/`ConsoleJsonOutput`, `InitTextRenderer`, `ShadeKitApp`; `Program.Main` becomes `internal static Task<int> Main(string[] args) => ShadeKitApp.RunAsync(args)`; `InternalsVisibleTo` IT in the CLI csproj
  - with `--json` the command writes only `ShadeKitJson.Serialize(outcome.ToEnvelope())` through `IJsonOutput`, nothing through `IAnsiConsole`
- [ ] XML documentation for the public types

Done when: all Verifies tests pass, build and full test run green, `dotnet run --project src/CreativeCoders.ShadeKit.Cli -- init --json` outside a repository prints the `not-a-git-repo` envelope.

### Task #7 — `.shadekit/` structure: create and re-run

Goal: `init` creates every missing `.shadekit/` path at the repository root, copies the templates byte for byte, writes the default `config.json`, and skips existing paths without reading them (FR-7, FR-10, FR-11, NFR-1, NFR-4, NFR-7, AC-1, AC-7, AC-8).
Depends on: #1, #2, #3, #5, #6
Parallel with: —
Status: ready

Consumes:
- `ITemplateSource`, `ShippedTemplate` — from #3
- `ShadeKitConfig.CreateDefault(string)`, `ShadeKitJson.Serialize<T>(T)`, `InitEntry`, `EntryResult` — from #2
- `InitService`, `InitRequest`, `InitOutcome` — from #5
- `ShadeKitProcess`, `TempGitRepository` — from #1, #6

Provides (namespace `CreativeCoders.ShadeKit.Core.Init`) — for #8–#11:
- `internal static class ShadeKitPaths` — `const string ShadeKitDirectory = ".shadekit"`, `static IReadOnlyList<string> StructureFiles(IReadOnlyList<ShippedTemplate> templates)` (order: `config.json`, `.gitignore`, templates in FR-7 order, `features/.gitkeep`, `discussions/.gitkeep`; relative to the root, separator `/`), `static string Resolve(string root, string relativePath)` (throws `InvalidOperationException` when the full path leaves the root, or when a template path leaves `.shadekit/templates/`)
- `internal sealed class ShadeKitStructureWriter(IFileSystem fileSystem)` — `IReadOnlyList<InitEntry> Write(string root, IReadOnlyList<ShippedTemplate> templates, string cliInformationalVersion)`
- `InitService.InitializeAsync` now returns the structure entries in `Data.Entries`

Files: `Core/Init/ShadeKitPaths.cs`, `Core/Init/ShadeKitStructureWriter.cs` (new), `Core/Init/InitService.cs` (changed); `UT/Init/ShadeKitStructureWriterTests.cs`, `UT/Init/InitServiceTests.cs`, `IT/Init/InitStructureTests.cs` (new)

Verifies:
  FR-7  → unit       `ShadeKitStructureWriterTests.Write_EmptyRoot_CreatesEveryStructurePath`
  FR-10 → unit       `ShadeKitStructureWriterTests.Write_ExistingPaths_SkipsThemAndCreatesMissing`
  FR-11 → unit       `ShadeKitStructureWriterTests.Write_InvalidExistingConfig_LeavesItUnchangedWithoutDiagnostics`
  NFR-1 → automated  `InitServiceTests.InitializeAsync_FreshRoot_ReportsRootRelativeSlashPaths`
  NFR-4 → automated  `ShadeKitStructureWriterTests.Write_EmptyRoot_WritesUtf8WithoutBomAndLf`
  NFR-7 → automated  `ShadeKitStructureWriterTests.Write_TemplatePathLeavingTemplatesDirectory_IsRejectedBeforeFirstWrite` (fake `ITemplateSource` with `../evil.md`)
  AC-1  → acceptance `InitStructureTests.Init_FreshRepository_CreatesCompleteStructure` (bytes vs `EmbeddedTemplateSource`, `config.json` vs §6.3 with `ShadeKitApp.CliInformationalVersion` without build metadata, no BOM, no CR, exit 0)
  AC-7  → acceptance `InitStructureTests.Init_ChangedConfigAndDeletedPlan_SkipsChangedAndRecreatesDeleted`
  AC-8  → acceptance `InitStructureTests.Init_InvalidConfigJson_LeavesFileUnchangedWithoutDiagnostics`

Todos:
- [ ] Test `ShadeKitStructureWriterTests.Write_EmptyRoot_CreatesEveryStructurePath` for FR-7 — failing
- [ ] Test `ShadeKitStructureWriterTests.Write_ExistingPaths_SkipsThemAndCreatesMissing` for FR-10 — failing
- [ ] Test `ShadeKitStructureWriterTests.Write_InvalidExistingConfig_LeavesItUnchangedWithoutDiagnostics` for FR-11 — failing
- [ ] Test `InitServiceTests.InitializeAsync_FreshRoot_ReportsRootRelativeSlashPaths` for NFR-1 — failing
- [ ] Test `ShadeKitStructureWriterTests.Write_EmptyRoot_WritesUtf8WithoutBomAndLf` for NFR-4 — failing
- [ ] Test `ShadeKitStructureWriterTests.Write_TemplatePathLeavingTemplatesDirectory_IsRejectedBeforeFirstWrite` for NFR-7 — failing
- [ ] Test `InitStructureTests.Init_FreshRepository_CreatesCompleteStructure` for AC-1 — failing
- [ ] Test `InitStructureTests.Init_ChangedConfigAndDeletedPlan_SkipsChangedAndRecreatesDeleted` for AC-7 — failing
- [ ] Test `InitStructureTests.Init_InvalidConfigJson_LeavesFileUnchangedWithoutDiagnostics` for AC-8 — failing
- [ ] Implement `ShadeKitPaths` and `ShadeKitStructureWriter` (existence check only, never read; `.gitignore` = `features/current-feature.json\n`; `.gitkeep` empty; directories created as needed; all paths validated before the first write); wire into `InitService`
- [ ] XML documentation

Done when: all Verifies tests pass, build and full test run green.

### Task #8 — `AGENTS.md` managed section

Goal: `init` creates `AGENTS.md` with the section, or replaces / appends the section in an existing one in its line ending, or warns on malformed markers (FR-12, AC-12, AC-13, AC-20, AC-21).
Depends on: #1, #2, #4, #5, #6, #7
Parallel with: —
Status: ready

Consumes:
- `ManagedSection`, `ManagedSectionEditor.Apply(string)`, `ManagedSectionEdit`, `ManagedSectionChange` — from #4
- `InitService`, `InitEntry`, `EntryResult`, `ShadeKitWarning`, `ShadeKitCodes.ManagedSectionMalformed` — from #2, #5, #7
- `ShadeKitProcess`, `TempGitRepository` — from #1, #6

Provides (namespace `CreativeCoders.ShadeKit.Core.AgentFiles`) — for #9, #10:
- `public sealed record AgentFileResult(InitEntry Entry, ShadeKitWarning? Warning)`
- `internal sealed class AgentFilesWriter(IFileSystem fileSystem)` — `AgentFileResult WriteAgentsMd(string root)`; new file = `ManagedSection.Text + "\n"` (`created`); malformed → file untouched, entry `skipped`, warning `managed-section-malformed` naming `AGENTS.md`
- `InitService` appends the `AGENTS.md` entry after the structure entries and collects the warning

Files: `Core/AgentFiles/AgentFilesWriter.cs` (new), `Core/Init/InitService.cs` (changed), `UT/AgentFiles/AgentFilesWriterTests.cs` (new), `IT/Init/InitAgentsMdTests.cs` (new)

Verifies:
  FR-12 → unit       `AgentFilesWriterTests.WriteAgentsMd_Missing_CreatesFileWithOnlySection`
  AC-12 → acceptance `InitAgentsMdTests.Init_CrLfAgentsMdWithOutdatedSection_ReplacesInCrLfThenReportsUnchanged` (second run: `unchanged`, `LastWriteTimeUtc` unchanged)
  AC-13 → acceptance `InitAgentsMdTests.Init_MalformedMarkers_LeavesFileUntouchedAndWarns` (theory: begin marker only; two pairs)
  AC-20 → acceptance `InitAgentsMdTests.Init_CrLfAgentsMdWithoutFinalBreak_AppendsEverythingInCrLf`
  AC-21 → acceptance `InitAgentsMdTests.Init_MixedOrNoLineBreaks_AppendsInLf` (theory: mixed LF/CRLF; single line without break)

Todos:
- [ ] Test `AgentFilesWriterTests.WriteAgentsMd_Missing_CreatesFileWithOnlySection` for FR-12 — failing
- [ ] Test `InitAgentsMdTests.Init_CrLfAgentsMdWithOutdatedSection_ReplacesInCrLfThenReportsUnchanged` for AC-12 — failing
- [ ] Test `InitAgentsMdTests.Init_MalformedMarkers_LeavesFileUntouchedAndWarns` for AC-13 — failing
- [ ] Test `InitAgentsMdTests.Init_CrLfAgentsMdWithoutFinalBreak_AppendsEverythingInCrLf` for AC-20 — failing
- [ ] Test `InitAgentsMdTests.Init_MixedOrNoLineBreaks_AppendsInLf` for AC-21 — failing
- [ ] Implement `AgentFilesWriter.WriteAgentsMd`: read bytes, keep a UTF-8 BOM if present, decode, `ManagedSectionEditor.Apply`, write only for `Replaced` / `Appended` (`updated`), no write for `Unchanged`; wire into `InitService`
- [ ] XML documentation

Done when: all Verifies tests pass, build and full test run green.

### Task #9 — `CLAUDE.md` handling

Goal: `init` creates `CLAUDE.md` as `@AGENTS.md`, skips a `CLAUDE.md` that imports `AGENTS.md`, and otherwise applies the managed section. Everything lands at the repository root, also when `init` is called from a subdirectory (FR-13, FR-14, FR-15, AC-2, AC-9, AC-10, AC-11).
Depends on: #1, #4, #6, #8
Parallel with: —
Status: ready

Consumes:
- `AgentFilesWriter`, `AgentFileResult` — from #8
- `ManagedSectionEditor` — from #4
- `ShadeKitProcess`, `TempGitRepository` — from #1, #6

Provides — for #10, #11:
- `AgentFilesWriter.WriteClaudeMd(string root) : AgentFileResult`; new file = `"@AGENTS.md\n"` (`created`); a line that equals `@AGENTS.md` after `Trim()` → `skipped`; otherwise like `AGENTS.md`
- `InitService` appends the `CLAUDE.md` entry last; entry order is now final: structure (FR-7 order), `AGENTS.md`, `CLAUDE.md`

Files: `Core/AgentFiles/AgentFilesWriter.cs` (changed), `Core/Init/InitService.cs` (changed), `UT/AgentFiles/AgentFilesWriterTests.cs` (changed), `IT/Init/InitAgentFilesTests.cs` (new)

Verifies:
  FR-13 → unit       `AgentFilesWriterTests.WriteClaudeMd_ExistingWithoutImport_AppliesSection`
  FR-14 → unit       `AgentFilesWriterTests.WriteClaudeMd_ImportLine_SkipsFile` (rows: `@AGENTS.md`, `  @AGENTS.md  `, `\t@AGENTS.md` in a CRLF file; negative row `see @AGENTS.md` → not an import)
  FR-15 → unit       `AgentFilesWriterTests.WriteClaudeMd_Missing_CreatesImportLineOnly`
  AC-2  → acceptance `InitAgentFilesTests.Init_Subdirectory_CreatesEverythingAtRepositoryRoot`
  AC-9  → acceptance `InitAgentFilesTests.Init_NoAgentFiles_CreatesAgentsSectionAndClaudeImport`
  AC-10 → acceptance `InitAgentFilesTests.Init_AgentFilesWithoutMarkers_AppendsSectionToBoth`
  AC-11 → acceptance `InitAgentFilesTests.Init_ClaudeMdImportsAgents_LeavesClaudeMdUnchanged` (theory: `  @AGENTS.md  `; the file created in AC-9, second run)

Todos:
- [ ] Test `AgentFilesWriterTests.WriteClaudeMd_ExistingWithoutImport_AppliesSection` for FR-13 — failing
- [ ] Test `AgentFilesWriterTests.WriteClaudeMd_ImportLine_SkipsFile` for FR-14 — failing
- [ ] Test `AgentFilesWriterTests.WriteClaudeMd_Missing_CreatesImportLineOnly` for FR-15 — failing
- [ ] Test `InitAgentFilesTests.Init_Subdirectory_CreatesEverythingAtRepositoryRoot` for AC-2 — failing
- [ ] Test `InitAgentFilesTests.Init_NoAgentFiles_CreatesAgentsSectionAndClaudeImport` for AC-9 — failing
- [ ] Test `InitAgentFilesTests.Init_AgentFilesWithoutMarkers_AppendsSectionToBoth` for AC-10 — failing
- [ ] Test `InitAgentFilesTests.Init_ClaudeMdImportsAgents_LeavesClaudeMdUnchanged` for AC-11 — failing
- [ ] Implement `WriteClaudeMd` (split lines on LF, trim each line incl. CR, compare ordinal); wire into `InitService`
- [ ] XML documentation

Done when: all Verifies tests pass, build and full test run green.

### Task #10 — IO errors

Goal: On an IO error, `init` stops at the failing path with `io-error` naming it, keeps what was written, and a re-run completes the rest (FR-24, AC-15).
Depends on: #1, #2, #7, #8, #9
Parallel with: #11
Status: ready

Consumes:
- `InitService`, `ShadeKitStructureWriter`, `AgentFilesWriter` — from #7, #8, #9
- `ShadeKitCodes.IoError` — from #2
- `MockFileSystem` (TestingHelpers), FakeItEasy — from #1

Provides:
- `InitService` maps `IOException` and `UnauthorizedAccessException` during any file operation to `ShadeKitError(ShadeKitCodes.IoError, "<message> (<relative path>)")`; `Data` is `null` on failure
- UT test double `internal static class FaultyFileSystem { static IFileSystem FailOnWrite(MockFileSystem inner, int failingWriteNumber); }` (FakeItEasy wrapping fakes of `IFileSystem` / `IFile`)

Files: `Core/Init/InitService.cs` (changed), `UT/Init/InitServiceIoErrorTests.cs` (new), `UT/TestDoubles/FaultyFileSystem.cs` (new)

Verifies:
  FR-24 → unit       `InitServiceIoErrorTests.InitializeAsync_WriteFails_StopsAtFailingPathWithIoError`
  AC-15 → acceptance `InitServiceIoErrorTests.InitializeAsync_NthWriteFailsThenRerun_KeepsWrittenFilesAndCreatesRest` (Core boundary with `FaultyFileSystem`, per spec §7 test approach; theory over n = 1, 5, last)

Todos:
- [ ] Test `InitServiceIoErrorTests.InitializeAsync_WriteFails_StopsAtFailingPathWithIoError` for FR-24 — failing
- [ ] Test `InitServiceIoErrorTests.InitializeAsync_NthWriteFailsThenRerun_KeepsWrittenFilesAndCreatesRest` for AC-15 — failing
  - add `FaultyFileSystem`
- [ ] Implement the error mapping in `InitService` (per path; no rollback); read errors on `AGENTS.md` / `CLAUDE.md` take the same path (implementation detail, test `InitServiceIoErrorTests.InitializeAsync_AgentsMdNotReadable_FailsWithIoError` without a Requirement trait — see Spec Feedback G-9)
- [ ] XML documentation updated

Done when: all Verifies tests pass, build and full test run green.

### Task #11 — Usage errors, exit codes, run guarantees

Goal: Unknown options give exit 2 and (with `--json`) a `usage-error` envelope. Framework exit codes map to 2. A complete `init --json` returns every entry. No run changes git state (FR-23, FR-28, AC-14, AC-16, AC-19, AC-22, NFR-2, NFR-5, NFR-6).
Depends on: #1, #2, #6, #9 (AC-14 needs the final entry list)
Parallel with: #10
Status: ready

Consumes:
- `ShadeKitApp.CreateHost()`, `ShadeKitApp.RunAsync(string[])`, `InitOptions` — from #6
- `Envelope<TData>.Failure`, `ShadeKitError`, `ShadeKitCodes.UsageError`, `ShadeKitExitCodes`, `ShadeKitJson` — from #2
- `ShadeKitProcess`, `TempGitRepository`, `TempDirectory` — from #1, #6
- framework: `CliExitCodes`, `NotAllArgumentsMatchException`, `RequiredArgumentMissingException`, `OptionParserException`

Provides:
- `internal static class UsageErrorBoundary`
  - `static Task<int> RunAsync(string[] args, Func<string[], Task<int>> runHost, TextWriter standardOutput, TextWriter standardError)` — catches the three parser exceptions → exit 2; with `--json` (ordinal match in `args`) writes `ShadeKitJson.Serialize(Envelope<object>.Failure(new ShadeKitError("usage-error", ...), []))` to `standardOutput`, otherwise a one-line message to `standardError`
  - `static int MapExitCode(int hostExitCode)` — 0 → 0, 1 → 1, 2 → 2, anything else → 2
- `ShadeKitApp.RunAsync` wraps the host in `UsageErrorBoundary.RunAsync(args, CreateHost().RunMainAsync, Console.Out, Console.Error)`
- `IT` helper `sealed record GitStateSnapshot` — `static Task<GitStateSnapshot> CaptureAsync(TempGitRepository repository)` (porcelain status without `??` lines, `git symbolic-ref HEAD`, `git for-each-ref`, bytes of `.git/config`)

Files: `Cli/UsageErrorBoundary.cs` (new), `Cli/ShadeKitApp.cs` (changed), `Cli/Program.cs` (changed if needed), `IT/Boundary/UsageErrorBoundaryTests.cs`, `IT/Init/InitUsageTests.cs`, `IT/Init/InitRunGuaranteeTests.cs`, `IT/Infrastructure/GitStateSnapshot.cs` (new)

Verifies:
  FR-23 → unit       `UsageErrorBoundaryTests.MapExitCode_HostExitCode_ReturnsZeroOneOrTwo` (rows: 0, 1, 2, every `CliExitCodes` constant)
  FR-28 → unit       `UsageErrorBoundaryTests.RunAsync_ParserThrows_ReturnsTwoAndUsageEnvelopeOnlyWithJson` (rows: 3 exception types × with / without `--json`)
  AC-14 → acceptance `InitUsageTests.Init_JsonFreshRepositoryAndUnknownOption_WritesSuccessEnvelopeThenUsageError` (fresh run: one envelope, `ok: true`, `error: null`, `warnings: []`, `data.entries` = every FR-7 path + `AGENTS.md` + `CLAUDE.md`; `--bogus --json`: exit 2, `usage-error`)
  AC-22 → acceptance `InitUsageTests.Init_UnknownOptionOrCommand_ExitsWithTwo` (`init --bogus --json`: one envelope `ok: false`, `usage-error`, nothing written; `init --bogus`: exit 2, text on stderr; `inti`: exit 2)
  AC-16 → acceptance `InitRunGuaranteeTests.Init_AnyRun_LeavesGitStateUnchanged` (theory: fresh run, re-run, malformed `AGENTS.md`, `--bogus --json`, inside `.git`)
  AC-19 → acceptance `InitRunGuaranteeTests.IntegrationSuite_Environment_RunsWithoutNetworkAndStdin` (asserts that `ShadeKitProcess` closes stdin and sets no network-related configuration; runs on the developer's OS. Cross-OS part: open — see Open Questions OQ-2)
  NFR-2 → manual     run `dotnet test --project tests/CreativeCoders.ShadeKit.Cli.IntegrationTests` with network disabled; all green — developer
  NFR-5 → manual     `shade-kit init` in a fresh repository and again in an initialised one completes without noticeable wait — developer
  NFR-6 → manual     review `src/CreativeCoders.ShadeKit.Cli`: only argument parsing, host wiring, and rendering; no file-system or git access — reviewer

Todos:
- [ ] Test `UsageErrorBoundaryTests.MapExitCode_HostExitCode_ReturnsZeroOneOrTwo` for FR-23 — failing
- [ ] Test `UsageErrorBoundaryTests.RunAsync_ParserThrows_ReturnsTwoAndUsageEnvelopeOnlyWithJson` for FR-28 — failing
- [ ] Test `InitUsageTests.Init_JsonFreshRepositoryAndUnknownOption_WritesSuccessEnvelopeThenUsageError` for AC-14 — failing
- [ ] Test `InitUsageTests.Init_UnknownOptionOrCommand_ExitsWithTwo` for AC-22 — failing
- [ ] Test `InitRunGuaranteeTests.Init_AnyRun_LeavesGitStateUnchanged` for AC-16 — written first; passes from the start, because no task adds a git write; it is a regression guard
- [ ] Test `InitRunGuaranteeTests.IntegrationSuite_Environment_RunsWithoutNetworkAndStdin` for AC-19 — failing
- [ ] Implement `UsageErrorBoundary`; wire it into `ShadeKitApp.RunAsync`
- [ ] Manual checks NFR-2, NFR-5, NFR-6 performed and recorded in the implementation report
- [ ] XML documentation

Done when: all Verifies tests pass, build and full test run green, manual checks recorded.

### Task #12 — Templates and concept consistency

Goal: The shipped templates contain nothing that contradicts the concept, `plan.md` holds the tasks and coverage matrix (C-4), and the concept reflects this spec (FR-25, FR-26, AC-17, AC-18).
Depends on: #3
Parallel with: #4, #5, #6, #7, #8, #9, #10, #11
Status: ready

Consumes:
- `EmbeddedTemplateSource.GetTemplates()` — from #3

Provides:
- cleaned templates under `Core/Templates/Resources/` — for every later `init` (no code interface)
- updated `docs/shade-kit-initial-concept.md`

Files: `Core/Templates/Resources/plan.md`, `verification.md`, `report.md`, `spec.md`, `checks/definition-of-ready.md`, `checks/definition-of-done.md` (changed; others checked, changed only if a review finding needs it), `docs/shade-kit-initial-concept.md` (changed), `UT/Templates/TemplateContentTests.cs` (new)

Verifies:
  AC-17 → acceptance `TemplateContentTests.ShippedTemplates_CaseInsensitiveSearch_FindsNoForbiddenTerm` (theory: `reopen`, `engine`, `tasks.md`, `playbook`, `quick`, `finish Implement`)
  AC-17 → manual     review each template against the concept (P4, §4.1 profiles, §6.3, §6.1) and record "no further contradiction" in the review of the implementation — reviewer
  FR-25 → manual     review each template against the FR-25 list, including "no phase or step called finish" beyond the search terms (e.g. `when finish starts` in `definition-of-done.md`) — reviewer
  FR-26 → manual     check concept §3.1, §4.3, §5, §6.1, §6.5, §9 against the FR-26 list; decided points changed from **Proposed** to **Decided** — reviewer
  AC-18 → manual     concept names `definition-of-ready.md` / `definition-of-done.md`; lists `AGENTS.md` / `CLAUDE.md`, `.shadekit/.gitignore`, `discussions/`, `initializedWith`, envelope and exit codes; §9 no longer lists the managed section — reviewer

Todos:
- [ ] Test `TemplateContentTests.ShippedTemplates_CaseInsensitiveSearch_FindsNoForbiddenTerm` for AC-17 — failing (FACT 2026-11-28: matches in `plan.md`, `verification.md`, `report.md`, `spec.md`, `definition-of-ready.md`, `definition-of-done.md`)
- [ ] Clean the templates:
  - `plan.md`: remove the `tasks.md` reference, add sections "Tasks" (`T-nnn` checkbox, requirements, depends on, proving tests → `AC-` IDs) and "Coverage matrix" (AC → tests → tasks → manual) per concept §6.3 (C-4); "Quality commands" stays; manual criteria point to `verification.md`
  - `verification.md`: coverage matrix in `plan.md`; manual check items live in `verification.md`
  - `report.md`: "playbook items" → manual check items from `verification.md`
  - `spec.md`: references to `tasks.md` → `plan.md`; "go into playbook.md in verify" → manual check items in `verification.md`
  - `checks/definition-of-ready.md` / `definition-of-done.md`: actor-neutral "is copied into the feature folder" (spec §8 open question); no reopen; no "finish"; no `quick`; `DOD-04` → tasks in `plan.md` (keep the ID)
- [ ] Update `docs/shade-kit-initial-concept.md` per FR-26 (§3.1, §4.3, §5, §6.1, §6.5, §9)
- [ ] Manual reviews FR-25, AC-17 (part 2), FR-26, AC-18 performed and recorded in the review

Done when: the Verifies test passes, build and full test run green, all four manual checks recorded.

## 7. Traceability Matrix

| ID | Kind | Task | Test type | Test name / manual step | Automated |
|---|---|---|---|---|---|
| AC-1 | behaviour | #7 | acceptance | `InitStructureTests.Init_FreshRepository_CreatesCompleteStructure` | yes |
| AC-2 | behaviour | #9 | acceptance | `InitAgentFilesTests.Init_Subdirectory_CreatesEverythingAtRepositoryRoot` | yes |
| AC-3 | behaviour | #6 | acceptance | `InitPreconditionTests.Init_NotARepository_FailsWithNotAGitRepoAndLeavesDirectoryUnchanged` | yes |
| AC-4 | behaviour | #6 | acceptance | `InitPreconditionTests.Init_BareRepository_FailsWithBareRepoAndWritesNothing` | yes |
| AC-5 | behaviour | #6 | acceptance | `InitPreconditionTests.Init_InsideGitDirectory_FailsWithInsideGitDirAndWritesNothing` | yes |
| AC-6 | behaviour | #5 | acceptance (Core, fakes) | `InitServicePreconditionTests.InitializeAsync_GitUnavailable_FailsWithGitNotFoundAndWritesNothing` | yes |
| AC-7 | behaviour | #7 | acceptance | `InitStructureTests.Init_ChangedConfigAndDeletedPlan_SkipsChangedAndRecreatesDeleted` | yes |
| AC-8 | behaviour | #7 | acceptance | `InitStructureTests.Init_InvalidConfigJson_LeavesFileUnchangedWithoutDiagnostics` | yes |
| AC-9 | behaviour | #9 | acceptance | `InitAgentFilesTests.Init_NoAgentFiles_CreatesAgentsSectionAndClaudeImport` | yes |
| AC-10 | behaviour | #9 | acceptance | `InitAgentFilesTests.Init_AgentFilesWithoutMarkers_AppendsSectionToBoth` | yes |
| AC-11 | behaviour | #9 | acceptance | `InitAgentFilesTests.Init_ClaudeMdImportsAgents_LeavesClaudeMdUnchanged` | yes |
| AC-12 | behaviour | #8 | acceptance | `InitAgentsMdTests.Init_CrLfAgentsMdWithOutdatedSection_ReplacesInCrLfThenReportsUnchanged` | yes |
| AC-13 | behaviour | #8 | acceptance | `InitAgentsMdTests.Init_MalformedMarkers_LeavesFileUntouchedAndWarns` | yes |
| AC-14 | behaviour | #11 | acceptance | `InitUsageTests.Init_JsonFreshRepositoryAndUnknownOption_WritesSuccessEnvelopeThenUsageError` | yes |
| AC-15 | behaviour | #10 | acceptance (Core, fakes) | `InitServiceIoErrorTests.InitializeAsync_NthWriteFailsThenRerun_KeepsWrittenFilesAndCreatesRest` | yes |
| AC-16 | behaviour | #11 | acceptance | `InitRunGuaranteeTests.Init_AnyRun_LeavesGitStateUnchanged` | yes |
| AC-17 | behaviour | #12 | acceptance | `TemplateContentTests.ShippedTemplates_CaseInsensitiveSearch_FindsNoForbiddenTerm` | yes |
| AC-17 | behaviour | #12 | manual | review each template against the concept, record "no further contradiction" in the review — reviewer | no |
| AC-18 | behaviour | #12 | manual | concept names checklist templates, lists the new files/fields/envelope/exit codes, §9 point resolved — reviewer | no |
| AC-19 | behaviour | #11 | acceptance | `InitRunGuaranteeTests.IntegrationSuite_Environment_RunsWithoutNetworkAndStdin` (developer OS) | yes |
| AC-19 | behaviour | — | — | open — OQ-2 (cross-OS run deferred to CI, C-5) | — |
| AC-20 | behaviour | #8 | acceptance | `InitAgentsMdTests.Init_CrLfAgentsMdWithoutFinalBreak_AppendsEverythingInCrLf` | yes |
| AC-21 | behaviour | #8 | acceptance | `InitAgentsMdTests.Init_MixedOrNoLineBreaks_AppendsInLf` | yes |
| AC-22 | behaviour | #11 | acceptance | `InitUsageTests.Init_UnknownOptionOrCommand_ExitsWithTwo` (developer OS; cross-OS: OQ-2) | yes |
| AC-23 | behaviour | #6 | acceptance | `ArchitectureTests.CliFramework_ReferencesAndDiscovery_OnlyCliUsesFrameworkAndHostRunsInit` | yes |
| FR-1 | rule | #5 | unit | `RepositoryLocatorTests.LocateAsync_WorkTreeSubdirectory_ReturnsRootReportedByGit` | yes |
| FR-2 | rule | #5 | unit | `RepositoryLocatorTests.LocateAsync_NotARepository_ReturnsNotAGitRepo` | yes |
| FR-3 | rule | #5 | unit | `RepositoryLocatorTests.LocateAsync_BareRepository_ReturnsBareRepo` | yes |
| FR-4 | rule | #5 | unit | `RepositoryLocatorTests.LocateAsync_InsideGitDir_ReturnsInsideGitDir` | yes |
| FR-5 | contract | #1 | contract | `GitCliClientTests.IsAvailableAsync_ExecutableMissing_ReturnsFalse` | yes |
| FR-5 | rule | #5 | unit | `RepositoryLocatorTests.LocateAsync_GitUnavailable_ReturnsGitNotFoundWithoutFurtherQueries` | yes |
| FR-6 | contract | #1 | contract | `GitCliClientTests.AllQueries_Repository_LeaveGitStateUnchanged` | yes |
| FR-7 | contract | #3 | contract | `EmbeddedTemplateSourceTests.GetTemplates_Embedded_ReturnsExactlyTheTenShippedTemplates` | yes |
| FR-7 | rule | #7 | unit | `ShadeKitStructureWriterTests.Write_EmptyRoot_CreatesEveryStructurePath` | yes |
| FR-8 | rule | #3 | unit | `EmbeddedTemplateSourceTests.GetTemplates_Embedded_ContentIsByteIdenticalToSourceFile` | yes |
| FR-9 | rule | #2 | unit | `ShadeKitConfigTests.CreateDefault_InformationalVersion_SetsDefaultsAndStripsBuildMetadata` | yes |
| FR-10 | rule | #7 | unit | `ShadeKitStructureWriterTests.Write_ExistingPaths_SkipsThemAndCreatesMissing` | yes |
| FR-11 | rule | #7 | unit | `ShadeKitStructureWriterTests.Write_InvalidExistingConfig_LeavesItUnchangedWithoutDiagnostics` | yes |
| FR-12 | rule | #8 | unit | `AgentFilesWriterTests.WriteAgentsMd_Missing_CreatesFileWithOnlySection` | yes |
| FR-13 | rule | #9 | unit | `AgentFilesWriterTests.WriteClaudeMd_ExistingWithoutImport_AppliesSection` | yes |
| FR-14 | rule | #9 | unit | `AgentFilesWriterTests.WriteClaudeMd_ImportLine_SkipsFile` | yes |
| FR-15 | rule | #9 | unit | `AgentFilesWriterTests.WriteClaudeMd_Missing_CreatesImportLineOnly` | yes |
| FR-16 | rule | #4 | unit | `ManagedSectionTests.Text_Always_ContainsRequiredNotesAndNoCommitNote` | yes |
| FR-17 | rule | #4 | unit | `ManagedSectionEditorTests.Apply_OneMarkerPair_ReplacesOnlyBetweenMarkersOrReportsUnchanged` | yes |
| FR-18 | rule | #4 | unit | `ManagedSectionEditorTests.Apply_NoMarkers_AppendsSectionAfterOneBlankLine` | yes |
| FR-19 | rule | #4 | unit | `ManagedSectionEditorTests.Apply_MalformedMarkers_ReturnsMalformed` | yes |
| FR-20 | contract | #1 | contract | `GitCliClientTests.GetWorkingTreeRootAsync_Subdirectory_ReturnsTopLevel` | yes |
| FR-20 | contract | #1 | manual | no `Process` / `ProcessStartInfo` outside `Core/Git/GitCliClient.cs` — reviewer | no |
| FR-21 | rule | #6 | unit | `InitTextRendererTests.Render_Outcome_PrintsRootEntriesWarningsAndErrors` | yes |
| FR-22 | contract | #6 | contract | `InitCommandTests.Init_JsonOutsideRepository_StdoutIsExactlyOneEnvelope` | yes |
| FR-23 | rule | #11 | unit | `UsageErrorBoundaryTests.MapExitCode_HostExitCode_ReturnsZeroOneOrTwo` | yes |
| FR-24 | rule | #10 | unit | `InitServiceIoErrorTests.InitializeAsync_WriteFails_StopsAtFailingPathWithIoError` | yes |
| FR-25 | rule | #12 | manual | review each template against the FR-25 list incl. "no phase/step called finish" — reviewer | no |
| FR-26 | rule | #12 | manual | check concept §3.1, §4.3, §5, §6.1, §6.5, §9 against FR-26 — reviewer | no |
| FR-27 | rule | #4 | unit | `LineEndingsTests.Detect_Content_ReturnsCrLfOnlyWhenEveryBreakIsCrLf` | yes |
| FR-27 | rule | #4 | unit | `ManagedSectionEditorTests.Apply_CrLfContent_WritesEveryAddedBreakAsCrLf` | yes |
| FR-28 | rule | #11 | unit | `UsageErrorBoundaryTests.RunAsync_ParserThrows_ReturnsTwoAndUsageEnvelopeOnlyWithJson` | yes |
| IF-1 | contract | #6 | contract | `InitCommandTests.InitCommand_Attributes_DeclareInitWithJsonSwitchAndStrictOptions` | yes |
| IF-2 | contract | #2 | contract | `ShadeKitConfigTests.Serialize_DefaultConfig_MatchesConfigContract` | yes |
| IF-3 | contract | #4 | contract | `ManagedSectionTests.Text_Always_MatchesSpecifiedWording` | yes |
| IF-4 | contract | #2 | contract | `EnvelopeTests.Serialize_SuccessAndFailure_MatchesEnvelopeContract` | yes |
| IF-5 | contract | #2 | contract | `InitDataJsonTests.Serialize_InitData_WritesRootAndEntriesWithLowercaseResults` | yes |
| IF-6 | contract | #2 | contract | `ShadeKitCodesTests.Codes_CodeTable_MatchSpecifiedValues` | yes |
| IF-7 | contract | #1 | contract | `GitCliClientTests.Queries_Location_ReturnExpectedAnswers` | yes |
| NFR-1 | quality | #7 | automated | `InitServiceTests.InitializeAsync_FreshRoot_ReportsRootRelativeSlashPaths` | yes |
| NFR-2 | quality | #11 | manual | run the integration tests with network disabled; all green — developer | no |
| NFR-3 | quality | #6 | automated | `InitCommandTests.Init_StdinClosed_CompletesWithoutWaitingForInput` | yes |
| NFR-4 | quality | #2 | automated | `ShadeKitJsonTests.Serialize_AnyValue_UsesTwoSpaceIndentLfAndTrailingNewline` | yes |
| NFR-4 | quality | #3 | automated | `EmbeddedTemplateSourceTests.GetTemplates_Embedded_ContainNoCarriageReturnAndNoBom` | yes |
| NFR-4 | quality | #7 | automated | `ShadeKitStructureWriterTests.Write_EmptyRoot_WritesUtf8WithoutBomAndLf` | yes |
| NFR-5 | quality | #11 | manual | `init` on a fresh and on an initialised repository without noticeable wait (spec: no target) — developer | no |
| NFR-6 | quality | #11 | manual | review: CLI only parses, wires the host, and renders — reviewer | no |
| NFR-7 | quality | #7 | automated | `ShadeKitStructureWriterTests.Write_TemplatePathLeavingTemplatesDirectory_IsRejectedBeforeFirstWrite` | yes |
| NFR-8 | quality | #6 | automated | `ArchitectureTests.CoreAssembly_TransitiveReferences_ContainNoCliFramework` | yes |

## 8. Clarification Log

| ID | Question | Decision | Rationale | Origin |
|---|---|---|---|---|
| C-scope | One plan or several? | One plan, 12 tasks | Template/concept cleanup belongs to the command that distributes the templates; it runs as parallel Task #12 | proposal |
| C-1 | Test layout and naming convention (G-3) | Two projects `tests/CreativeCoders.ShadeKit.Core.UnitTests`, `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests`; names `Method_Condition_ExpectedResult` as in CreativeCodersTeam/Core; requirement ID only as `[Trait("Requirement", "<ID>")]` | Clean names in the team's style; the matrix links through the trait | user's own (alternative) |
| C-2 | How integration tests run the CLI (G-4) | Child process `dotnet shade-kit.dll`, working directory = temp repository, stdin closed | Checks exactly what agents see: stdout-only envelope, exit code, cwd | proposal |
| C-3 | File-system abstraction (G-5) | `System.IO.Abstractions` (`IFileSystem`) in Core; `MockFileSystem` from TestingHelpers 22.3.0 in unit tests | Same library as CreativeCodersTeam/Core; full in-memory file system for marker and line-ending tests | proposal |
| C-4 | Scope of the `plan.md` template change (G-6) | Add "Tasks" and "Coverage matrix" sections per concept §6.3; redirect every `tasks.md` / `playbook.md` reference | No dangling references after the merge | proposal |
| C-5 | Proof on macOS, Linux, Windows (G-7) | CI (GitHub Actions) comes later and is not in scope of this plan. Tests are written platform-neutral and run on the developer's OS; the cross-OS run of AC-19 / AC-22 is OQ-2 | User: "Later GitHub Actions will make the CI. In this plan its not in scope" | user's own |
| C-6 | Direct reference to `CreativeCoders.Cli.Core` (G-2) | Keep it transitive (via `CreativeCoders.Cli.Hosting` 6.10.0); AC-23 is checked against the CLI assembly's references | No csproj change needed; the CLI code uses `Cli.Core` types, so the assembly reference exists | user's own (alternative) |

## 9. Open Questions

- **OQ-1** (from spec §8) Wording in the checklist templates on who copies them. Task #12 uses the actor-neutral wording
  the spec already prescribes. *Owner:* spec of the DoR/DoD checklist step. *Trigger:* that spec. Not blocking.
- **OQ-2** Cross-OS run of the integration tests (AC-19, and the "on macOS, Linux, and Windows" part of AC-22).
  *Owner:* the team (later CI work, C-5). *Trigger:* the GitHub Actions workflow with an OS matrix. Until then
  AC-19 / AC-22 are proven on the developer's OS only. Not blocking any task.

## 10. Spec Feedback

**IDs assigned by the plan**
- `IF-1` → §6.1 command `shade-kit init [--json]`
- `IF-2` → §6.3 `config.json`
- `IF-3` → §6.4 managed section wording
- `IF-4` → §6.5 envelope (shared contract)
- `IF-5` → §6.5 `data` for `init`
- `IF-6` → §6.6 code table
- `IF-7` → §6.8 git abstraction

**Clarifications to backport**
- C-1 → §7 test approach: test projects and naming convention.
- C-2 → §7 test approach: integration tests run the CLI as a child process.
- C-3 → §7 test approach: "a file-system abstraction" = `System.IO.Abstractions`.
- C-4 → FR-25: `plan.md` gets "Tasks" and "Coverage matrix" sections per concept §6.3.
- C-5 → AC-19 / AC-22: the cross-OS proof depends on a CI workflow outside this spec.
- C-6 → NFR-8 / AC-23: "references" includes the transitive reference to `CreativeCoders.Cli.Core`.

**Gaps reported as notes**
- G-1 [constraint conflict] §3 Context is outdated: the build is green and the CLI references Core (commit `503dec8`). I-3 now only means "add the test projects".
- G-8 [happy-path-only] FR-21: AC-14 names FR-21 but checks only `--json`. The plan adds `InitTextRendererTests.Render_Outcome_PrintsRootEntriesWarningsAndErrors`. Suggest an AC for the text output.
- G-9 [missing requirement] Read errors (`AGENTS.md` / `CLAUDE.md` not readable) are not covered by FR-24 ("while writing"). The plan treats them as `io-error`. Suggested wording: "On an IO error while reading or writing …".
- G-10 [missing requirement] The order of `data.entries` and whether directories appear is not fixed. Plan: files only, in FR-7 order, then `AGENTS.md`, `CLAUDE.md`.
- G-11 [missing requirement] An unexpected exception inside the command (not IO, not usage) is not specified. Plan: no handling (process crash, no envelope).
- G-12 [no target] AC-18 and the review part of AC-17 are manual checks (owner: reviewer).
- G-13 [no target] NFR-2 has no automated check. Plan: manual run of the integration tests without network.
- G-14 [missing requirement] Entry result for a file with malformed markers (FR-19) is not fixed. Plan: `skipped` plus the warning.
- G-15 [missing requirement] FR-18 "separated by one blank line" when the file already ends with blank lines. Plan: existing content stays byte-identical, only a missing final line break and then one empty line are added. More than one blank line can result.
- G-16 [missing requirement] Where the usage-error text goes without `--json`. Plan: stderr.
- G-17 [missing requirement] NFR-7 does not say how a template path outside `.shadekit/templates/` is reported. Plan: all paths are validated before the first write; a violation is a programming error (`InvalidOperationException`), not an error code.
- FR-1 … FR-4 / FR-7 … FR-9: their error and edge scenarios are in AC-3 … AC-5 and AC-7 / AC-8, which name only the rule IDs (bookkeeping, no missing scenario).

## 11. Change Log

Frozen on 2026-11-28 (approval). Test names and interfaces above are fixed; changes during
implementation are recorded here, not applied silently.

| Date | Task | Change | Reason | Origin |
|---|---|---|---|---|
