> **Date:** 2026-11-28
> **Plan:** docs/plans/cli-init-command.md @ 5287944
> **Spec:** docs/specs/cli-init-command.md @ c3cda39
> **Branch:** feature/cli-init-repo
> **Mode:** sub-agents (sequential)
> **Status:** partial — Task #11 NFR-2 manual check open (developer); NFR-7 link bypass (review r2 F-1) deferred by the user

# `shade-kit init` — set up a repository for SHADE Kit Core

## 1. Summary

This run built the first CLI command, `shade-kit init [--json]`, from `docs/plans/cli-init-command.md`. The work includes:
- the git abstraction (`IGitClient` / `GitCliClient`);
- the shared JSON envelope, codes and exit codes;
- the embedded templates and the `.shadekit/` structure writer;
- the managed section in `AGENTS.md` / `CLAUDE.md`;
- IO-error and usage-error handling;
- the template and concept cleanup.

All 12 tasks are implemented and verified: 11 are `done`, and #11 is `partial` because the NFR-2 manual check (network off) is the developer's. There were three review rounds and one rework round (R-1…R-6). The user deferred the remaining findings. Most importantly, the `..`-through-a-link bypass of the NFR-7 link guard (r2 F-1) is still open.
**Nothing has been committed.**

## 2. Preconditions

- Working tree at start: clean (no D-2 question needed).
- Plan-set dependencies: n/a — single plan.
- Partial implementation found: no — no ticked Todos and no Change Log rows at start.
- Build at start: green, 0 warnings (**FACT**). Test projects: none (created in #1).

## 3. Consistency Check

| ID | Finding | Severity | IDs / tasks | Decision |
|---|---|---|---|---|
| K-1 | IF-2 test required the exact text of spec §6.3, but `"trackers": { "github.com": "gh" }` is inline there, and System.Text.Json with 2-space indentation spreads it over three lines | blocking | IF-2, AC-1; #2, #7 | D-3: standard indentation; the test expects §6.3 in that form (Change Log) |
| K-2 | Workflow rule "requirement ID in the test name" vs plan C-1 (ID only in `[Trait("Requirement", …)]`) | blocking | all tests | D-4: keep the C-1 names; the ID lives in the trait |
| K-3 | Plan header has no `Spec: … @ commit`. The spec's last commit c3cda39 predates the plan commit 5287944, so the spec has not drifted | note | — | recorded |
| K-4 | Global Constraint 4 cites `Directory.Packages.props:16-18`; the packages are on lines 17-19 (versions unchanged) | note | Constraint 4 | recorded; corrected in the briefs |
| K-5 | The local `Core` clone is on `main` at v6.9.1, not at tag v6.10.0. The framework facts were re-verified at `v6.10.0` with `git show` | note | Codebase Findings | recorded |
| K-6 | Manual Verifies entries are not mirrored one-to-one in the first Todos (they have their own later Todo) | note | #1, #11, #12 | recorded |
| K-7 | Cross-OS part of AC-19 / AC-22 is open (OQ-2, C-5) | note | AC-19, AC-22 | recorded |
| K-8 | FR-28 names `Program.cs`; the plan places the boundary in `UsageErrorBoundary`, which `Program.Main` reaches | note | FR-28 | recorded |

Known Spec Feedback carried over (not re-checked): IF-1…IF-7 assigned by the plan; C-1…C-6 to backport; G-1, G-8…G-17.

## 4. Skills

**Runtime discovery:** about 90 skills in the runtime list. 10 candidates matched the plan (.NET 10 / C#, xUnit v3, FakeItEasy, AwesomeAssertions, CPM, CLI).

| Skill | Category | Proposed use | Outcome |
|---|---|---|---|
| cc-ai-dotnet:dotnet-fundamentals | knowledge (baseline) | implementation, all code tasks | kept |
| cc-ai-dev:code-design | knowledge | implementation, all code tasks | kept |
| cc-ai-dotnet:dotnet-xmldocs | documentation | implementation, #1–#11 | kept |
| cc-ai-dotnet:dotnet-tester | tester | implementation, all tasks | kept |
| cc-ai-dotnet:dotnet-nuget-manager | tooling | implementation, #1 | kept |
| cc-ai-dotnet:dotnet-inspect | tooling | implementation, #6, #10, #11 | kept |
| cc-ai-dotnet:dotnet-reviewer | reviewer | review (Phase 6) | kept (D-6) |
| cc-ai-dotnet:dotnet-dev | workflow | excluded — nested workflow | stayed excluded |
| mattpocock-skills:tdd | process | excluded — plan already sets tests first | stayed excluded |
| mattpocock-skills:code-review | reviewer | excluded — covered by dotnet-reviewer and plan conformance | stayed excluded |

**Mapping (as confirmed, D-8) and as actually loaded:**

| Task | Mapped skills | Loaded (from implementer report) |
|---|---|---|
| All (#1–#11) | dotnet-fundamentals, code-design, dotnet-tester, dotnet-xmldocs | all four, before the first edit, in every task |
| #1 | + dotnet-nuget-manager | yes, before the first edit |
| #6 | + dotnet-inspect | yes (Spectre / TestConsole API) |
| #10 | + dotnet-inspect | yes (IFile overloads, FakeItEasy API) |
| #11 | + dotnet-inspect | yes (parser exception types) |
| #12 | dotnet-fundamentals, dotnet-tester | both, before the first edit |
| Rework R-1…R-6 | baseline four + dotnet-inspect | all five, before the first edit |
| Review rounds 1–3 | dotnet-reviewer (+ dotnet-tester in rounds 1–2) | yes |

## 5. Implementation

| Task | Title | Status | Planned tests | Green | Main files | Deviations (Change Log) | Attempts |
|---|---|---|---|---|---|---|---|
| #1 | Test projects and git abstraction | done | 4 (+1 manual) | 4 | `Core/Git/*`, both test projects, CPM | 5 | 1 |
| #2 | Core JSON contracts | done | 6 | 6 | `Core/Output/*`, `Core/Config/*`, `Core/Init/InitData.cs` | 3 | 1 |
| #3 | Embedded template source | done | 3 | 3 | `Core/Templates/*`, `.gitattributes` | 2 | 1 |
| #4 | Managed section editor | done | 7 | 7 | `Core/AgentFiles/ManagedSection*.cs`, `LineEndings.cs` | 3 (incl. D-10) | 1 |
| #5 | Preconditions and `InitService` shell | done | 6 | 6 | `Core/Init/RepositoryLocator.cs`, `InitService.cs`, … | 1 | 1 |
| #6 | CLI `init` command | done | 9 | 9 | `Cli/*`, `IT/Infrastructure/ShadeKitProcess.cs` | 4 | 1 |
| #7 | `.shadekit/` structure | done | 9 | 9 | `Core/Init/ShadeKitPaths.cs`, `ShadeKitStructureWriter.cs` | 3 | 1 |
| #8 | `AGENTS.md` managed section | done | 5 | 5 | `Core/AgentFiles/AgentFilesWriter.cs` | 1 | 1 |
| #9 | `CLAUDE.md` handling | done | 7 | 7 | `AgentFilesWriter.cs`, `InitService.cs` | 1 | 1 |
| #10 | IO errors | done | 2 (+1 G-9) | 3 | `InitService.cs`, `FileOperationException.cs`, `UT/TestDoubles/FaultyFileSystem.cs` | 3 (incl. D-11) | 1 |
| #11 | Usage errors, exit codes, run guarantees | partial — NFR-2 open (developer) | 6 (+3 manual) | 6 | `Cli/UsageErrorBoundary.cs`, `IT/Infrastructure/GitStateSnapshot.cs` | 2 | 1 |
| #12 | Templates and concept consistency | done | 1 (+4 manual) | 1 | 8 templates, `docs/shade-kit-initial-concept.md` | 3 | 1 |
| Rework | R-1…R-6 (review round 1) | done (R-1 partly, see §9) | — | — | `Core/Init/RepositoryLinkGuard.cs`, `NewFile.cs`, `GitCliClient.cs`, templates, `Program.cs` | 6 + 4 | 1 |

All 65 planned automated tests exist under their planned names with the `Requirement` trait and pass. The implementers added further tests from the tester skill's gap analysis; each is logged in the Change Log.

**Manual checks:**
- FR-20, NFR-6, FR-25, FR-26, AC-18: done by the reviewer in round 1, all pass.
- AC-17 part 2: one contradiction (r1 F-17), fixed in R-5; "no further contradiction" confirmed in round 2.
- NFR-5: measured by the Task #11 implementer, 0.14–0.18 s per `init` on a fresh and on an initialised repository.
- NFR-2: **open, for the developer**. Run `dotnet test --project tests/CreativeCoders.ShadeKit.Cli.IntegrationTests` with the network disabled.

Final full run: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors; `dotnet test ShadeKitCore.slnx` → **330 total, 330 passed, 0 failed, 0 skipped**, on 2026-11-28 22:02. No `shade-kit-it-*` temporary directories were left behind.

## 6. Deviations from the Plan

These are the Change Log rows added to `docs/plans/cli-init-command.md` during this run, verbatim. They are all technical deviations, apart from the user readings D-3, D-10, D-11 and the review fixes per D-12 / D-13 / D-14, which are marked in the rows.

| Date | Task | Change | Reason | Origin |
|---|---|---|---|---|
| 2026-11-28 | #1 | Both test csprojs add `<NoWarn>$(NoWarn);CA1707</NoWarn>` | CA1707 (no underscores) breaks the build under latest-recommended + TreatWarningsAsErrors with the C-1 names | implement-dev-plan |
| 2026-11-28 | #1 | Test csprojs reference `xunit.v3` only (no `Microsoft.NET.Test.Sdk` / `xunit.runner.visualstudio`) and add `<Using Include="Xunit" />` | not needed under Microsoft.Testing.Platform; verified green run + failing-test probe (exit 2) | implement-dev-plan |
| 2026-11-28 | #1 | `GitCliClient` runs `git -C <directory> rev-parse …` instead of setting the process working directory; `#pragma warning disable S4036` around the PATH lookup | a missing working directory would make `Process.Start` throw instead of rc 128 → `null`/`false`; Sonar S4036 breaks the build for the planned default `"git"` | implement-dev-plan |
| 2026-11-28 | #1 | `GetWorkingTreeRootAsync` / `IsBareRepositoryAsync` / `IsInsideGitDirAsync` let `Win32Exception` propagate when git is missing (only `IsAvailableAsync` returns `false`) | plan specifies only `IsAvailableAsync`; `RepositoryLocator` (#5) queries availability first | implement-dev-plan |
| 2026-11-28 | #1 | `TempDirectory` is `internal` and additionally exposes `static string BasePath` and `const string GitCeilingDirectoriesVariable`; its static constructor sets `GIT_CEILING_DIRECTORIES` for the test process | `ShadeKitProcess` (#6) needs the temp base; every child process inherits the ceiling | implement-dev-plan |
| 2026-11-28 | #2 | IF-2 test `ShadeKitConfigTests.Serialize_DefaultConfig_MatchesConfigContract` expects §6.3 with `trackers` spread over three lines (standard STJ 2-space indentation) instead of the inline object | §6.3 inline form cannot be produced by the planned STJ serializer; fields, order and values unchanged — per D-3 | implement-dev-plan |
| 2026-11-28 | #2 | `Envelope<TData>.Success` / `Failure` carry `[SuppressMessage("Design", "CA1000")]`; `Success`, `Failure`, `CreateDefault` throw `ArgumentNullException` for null arguments | CA1000 breaks the build for the planned static members on a generic type; the guards only reject inputs the nullable annotations already forbid | implement-dev-plan |
| 2026-11-28 | #2 | `ShadeKitJson` uses `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` | plan left the encoder open; keeps non-ASCII, `/`, `<`, `>`, `'` readable in paths and messages; output is never embedded in HTML | implement-dev-plan |
| 2026-11-28 | #3 | `EmbeddedTemplateSource.GetTemplates()` returns the templates in FR-7 order (unknown ones last, ordinal); internal helpers `ToRelativePath(string)` and `OrderByShippedSet(...)` added as test seams; extra test `GetTemplates_Embedded_MatchTheTemplateSourceFiles` (FR-7 trait) checks source set = embedded set | order needed by #7 `StructureFiles`; the `\` → `/` mapping cannot be reached through the public API on macOS/Linux | implement-dev-plan |
| 2026-11-28 | #3 | Embedded resource `LogicalName` prefix is `ShadeKit.Templates/` | plan fixed only "a fixed prefix" | implement-dev-plan |
| 2026-11-28 | #4 | `ManagedSectionChange` and `ManagedSectionEdit` live in `ManagedSectionEditor.cs`, `LineEnding` in `LineEndings.cs`; `Apply`, `Detect`, `Convert` throw `ArgumentNullException` for null, `Convert` throws `ArgumentOutOfRangeException` for an undefined `LineEnding` | stays inside the planned Files; guards reject only inputs the annotations forbid | implement-dev-plan |
| 2026-11-28 | #4 | A lone CR (not followed by LF) is not counted as a line break by `LineEndings.Detect` | FR-27 names only LF and CRLF; pinned by tests | implement-dev-plan |
| 2026-11-28 | #4 | `ManagedSectionEditor.Apply("")` (empty file, no markers) returns `Appended` with `Text + "\n"` — no leading blank line; content of only a line break follows the general append rule | FR-18 is silent on an empty file; reading confirmed by the user — per D-10 | implement-dev-plan |
| 2026-11-28 | #5 | `RepositoryLocation` is declared in `RepositoryLocator.cs`; `InitService` carries `#pragma warning disable CS9113` for the not-yet-read `fileSystem` / `templates` parameters (to be removed in #7); `InitOutcome.ToEnvelope()` throws `InvalidOperationException` when neither `Data` nor `Error` is set; extra service-level tests carry FR-1…FR-4 traits | no planned file for the record; CS9113 breaks the build under TreatWarningsAsErrors; guard against an impossible state | implement-dev-plan |
| 2026-11-28 | #6 | IT csproj adds `<PackageReference Include="Spectre.Console.Testing" />` | `InitTextRendererTests` needs `TestConsole`; IT csproj was not in Files | implement-dev-plan |
| 2026-11-28 | #6 | `ShadeKitApp.CreateHost()` also registers `IAnsiConsole` (`AnsiConsole.Create(...)`, `Profile.Width = int.MaxValue` when stdout is redirected) | Spectre hard-wraps redirected output at 80 columns and split the root path over several lines, breaking FR-21 "one line per entry" (seen in the NFR-3 test) | implement-dev-plan |
| 2026-11-28 | #6 | `ShadeKitProcess` / `ProcessResult` are `internal`; `ShadeKitProcess` runs `$DOTNET_HOST_PATH ?? dotnet`; `Program.cs` rewritten without its former BOM; text format `Repository root: <root>`, `  <result padded 9>  <path>`, `Warning <code>: <message>`, `Error <code>: <message>` | same convention as the #1 helpers; `.editorconfig` charset utf-8; FR-21 fixes no exact format | implement-dev-plan |
| 2026-11-28 | #6 | `shade-kit.dll` / `runtimeconfig.json` land in the IT output through the project reference; the planned `AssemblyMetadata` fallback was not needed | verified in the IT output folder | implement-dev-plan |
| 2026-11-28 | #7 | `InitServicePreconditionTests.InitializeAsync_WorkTreeSubdirectory_SucceedsWithRootReportedByGit` (Task #5 extra test, outside #7 Files) no longer asserts "writes nothing"; asserts `.shadekit` at the git root instead | the test pinned the #5 placeholder behaviour that #7 replaces by definition | implement-dev-plan |
| 2026-11-28 | #7 | NFR-7 writer test passes the template list directly (writer takes `IReadOnlyList<ShippedTemplate>`); the fake-`ITemplateSource` variant is the extra test `InitServiceTests.InitializeAsync_TemplateLeavingTemplatesDirectory_ThrowsBeforeFirstWrite` (NFR-7 trait) | the planned writer signature has no `ITemplateSource` parameter | implement-dev-plan |
| 2026-11-28 | #7 | `ShadeKitStructureWriter` writes with `FileMode.CreateNew` after the existence check; an existing directory at a structure file path counts as existing (`skipped`); `ShadeKitPaths` additionally exposes `ConfigFile`, `GitIgnoreFile`, `FeaturesKeepFile`, `DiscussionsKeepFile`, `TemplateFile(ShippedTemplate)` | a file appearing between check and write must not be overwritten (FR-10); FR-10 "a path that already exists"; one home per path string | implement-dev-plan |
| 2026-11-28 | #8 | `AgentFilesWriter` adds `internal const string AgentsMdFile = "AGENTS.md"`, creates with `FileMode.CreateNew`, and decodes existing files as strict UTF-8 (invalid bytes throw `DecoderFallbackException` before any write) | `ShadeKitPaths.cs` not in #8 Files; same race guard as #7; a replacing decoder would rewrite invalid bytes as U+FFFD and break FR-17 byte identity — unexpected exceptions stay unhandled per G-11 | implement-dev-plan |
| 2026-11-28 | #9 | FR-14 test `WriteClaudeMd_ImportLine_SkipsFile` is a `MemberData` theory with extra negative rows (`@AGENTS.md.`, `@agents.md`); `AgentFilesWriter` adds `ClaudeMdFile`, `AgentsMdImport` constants and splits `ApplySectionToExistingFile` into `ReadExistingFile` + `ApplySection`; import check runs on BOM-stripped text before the marker logic | negative rows need expected content built from `ManagedSection.Text`; one decode for import check and section logic | implement-dev-plan |
| 2026-11-28 | #10 | New `Core/Init/FileOperationException.cs` (`internal sealed class FileOperationException : IOException`, carries `RelativePath`, `IsIoFailure(Exception)`); `ShadeKitStructureWriter.cs` (outside #10 Files) wraps IO failures per path; `InitService` wraps the two agent-file calls | only the writer knows which structure path failed; one catch site, one message format | implement-dev-plan |
| 2026-11-28 | #10 | On an IO error the failure envelope keeps the warnings collected before it (`ok:false`, `data:null`, `warnings:[...]`, `error: io-error`) | FR-24 is silent; reading confirmed by the user — per D-11 | implement-dev-plan |
| 2026-11-28 | #10 | `FaultyFileSystem` cannot intercept `IFile.WriteAllBytes(string, ReadOnlySpan<byte>)` (Castle proxy limitation); failed updates of existing agent files are tested with read-only `MockFileData` instead; six extra tests without Requirement trait | FakeItEasy 9.0.1 / Castle.Core generate an invalid proxy for `ReadOnlySpan` parameters; no planned test reaches that overload | implement-dev-plan |
| 2026-11-28 | #11 | `ShadeKitProcess` (outside #11 Files) gets `internal static ProcessStartInfo CreateStartInfo(...)` and `internal static Task<ProcessResult> RunAsync(ProcessStartInfo)`; new `IT/Infrastructure/GitStateSnapshotTests.cs` (5 sanity tests); `GitStateSnapshot` is `internal sealed record (TrackedStatus, Head, References, IReadOnlyList<byte> Config)` with byte-wise `Equals` | AC-19 must assert the start configuration and prove stdin is closed; a broken snapshot comparer would let AC-16 pass falsely | implement-dev-plan |
| 2026-11-28 | #11 | AC-16 rows start from a repository with one commit, one modified and one staged file; usage-error text without `--json` is `Usage error: <message>` on stderr (G-16); with `--json` stderr stays empty; extra FR-28 tests and one G-11 propagation test | an empty repo would make the guard trivial; FR-28 fixes no wording | implement-dev-plan |
| 2026-11-28 | #12 | `research.md` (`map`/`refine`/`diagnose` section examples → `research`) and `review.md` ("so verify runs the same ones" → quality commands from `plan.md`) changed | FR-25 contradictions found while checking (Files allowed "changed only if a review finding needs it") | implement-dev-plan |
| 2026-11-28 | #12 | `verification.md` gets a `## Manual check items` section; checklist item texts changed with IDs kept: DOR-10 (no `map` step), DOD-01 (quality commands approved in `plan.md`), DOD-02 (`config.json` instead of `shade-kit gate info`), DOD-04 (`plan.md`) | concept §4.2/§5: manual items live in `verification.md`; the old item texts contradicted the concept (FR-25 allows changing contradicting items) | implement-dev-plan |
| 2026-11-28 | #12 | Concept: `checks/dod.md` also renamed in §4.2; header Status/Decided label updated; §9 Tech-stack point left unchanged | AC-18 "no dod.md left"; FR-26 does not list the tech-stack point | implement-dev-plan |
| 2026-11-28 | #7, #8 | New `Core/Init/RepositoryLinkGuard.cs` (`EnsureInsideRoot(root, fullPath)`); both writers refuse a path whose file or parent-directory link leaves the repository root with `io-error` (`'<path>' is a link to a path outside the repository root.`); in-repo links keep working; `ShadeKitPaths.IsBelow` internal; new tests in `RepositoryLinkGuardTests`, `AgentFilesWriterTests`, `ShadeKitStructureWriterTests`, IT `InitRepositoryLinkTests` (NFR-7 trait) | review F-3 (NFR-7 violated through symlinks) — per D-12 | implement-dev-plan |
| 2026-11-28 | #8, #10 | Invalid UTF-8 in `AGENTS.md` / `CLAUDE.md` → `IOException` → `io-error` naming the file (file untouched) instead of an unhandled crash; test `InitializeAsync_AgentsMdInvalidUtf8_ThrowsUnmapped` removed and replaced by `InitializeAsync_AgentsMdInvalidUtf8_FailsWithIoErrorAndLeavesFileUntouched`; `WriteAgentsMd_InvalidUtf8_ThrowsAndLeavesFileUntouched` now expects `IOException`; new `WriteClaudeMd_InvalidUtf8_…` and IT `Init_AgentsMdInvalidUtf8_PrintsOneIoErrorEnvelopeAndLeavesFileUntouched` | review F-4 (FR-22/FR-23 broken: exit 134, empty stdout); supersedes the #8 row's G-11 reading — per D-12 | implement-dev-plan |
| 2026-11-28 | #7, #8, #10 | New `Core/Init/NewFile.cs` (`Create(fileSystem, fullPath, content)`): a file created by this run whose content write fails is deleted (best effort) before the error is rethrown; UT doubles `FailingWriteStream`, `FaultyFileSystem.FailOnContentWrite`; tests `InitializeAsync_ContentWriteFailsAfterCreate_RemovesIncompleteFileAndRerunCreatesIt`, `InitializeAsync_ContentWriteAndCleanupFail_ReportsWriteError` | review F-9 (incomplete file skipped forever by FR-10) — per D-12 | implement-dev-plan |
| 2026-11-28 | #1 | `GitCliClient` has an explicit constructor; constructor and the three queries throw `ArgumentException` for null / empty / whitespace `gitExecutable` / `directory`; 4 new guard theories | review F-6 (`git -C ""` queries the process cwd) — per D-12 | implement-dev-plan |
| 2026-11-28 | #12 | Template wording: `spec.md` Q-answers "before the spec was finished (Refine in feature, Reproduce/Root Cause in bugfix)", DOD-09 "Every manual check item in `verification.md`", `research.md` "<step> / <focus> skipped" | review F-17 (AC-17 manual: contradiction with the bugfix profile) — per D-12 | implement-dev-plan |
| 2026-11-28 | #6 | `Program.cs` BOM actually removed (the earlier #6 row claimed it already) | review F-2 — per D-12 | implement-dev-plan |
| 2026-11-28 | #10 | `FaultyFileSystem.DeleteFailureMessage` const and `deleteFails` parameter of `FailOnContentWrite` | lets `InitializeAsync_ContentWriteAndCleanupFail_ReportsWriteError` prove the write error is not hidden — review r2 F-2, per D-13 | implement-dev-plan |
| 2026-11-28 | #7, #8, #10 | Trait additions of the rework tests: IT link tests carry NFR-7 + FR-24; invalid-UTF-8 tests carry FR-24 (IT test also FR-22, FR-23); `InitializeAsync_ContentWriteFailsAfterCreate_…` carries FR-24 + FR-10; `RepositoryLinkGuardTests._PathNotBelowRoot_…` and `._NullArguments_…` have no trait | matrix rows NFR-7, FR-22, FR-23, FR-24, FR-10 gain these tests — review r2 F-2, per D-13 | implement-dev-plan |
| 2026-11-28 | #7, #8 | `RepositoryLinkGuard` follows at most 40 links (`'<path>' has too many levels of links.` → io-error) and refuses an absolute link target that names the root through a different (symlinked) prefix, e.g. `/tmp/…` for `/private/tmp/…`; `..` after a link is resolved lexically (known bypass, review r2 F-1, deferred) | conservative, no physical canonicalisation of link targets; F-1/F-3 deferred by the user — review r2 F-2, per D-13 | implement-dev-plan |
| 2026-11-28 | #7, #10 | Correction to the trait row above: of the IT link tests only `Init_AgentsMdLinkToOutsideRoot_…` and `Init_ShadeKitDirectoryLinkToOutsideRoot_…` carry FR-24 (`Init_ClaudeMdLinkToAgentsMdInsideRoot_…` carries NFR-7 only); `InitializeAsync_ContentWriteAndCleanupFail_ReportsWriteError` carries FR-24 | trait statement made exact — review r3 F-1, per D-14 | implement-dev-plan |

## 7. Review

| Round | Report | Findings (C/M/m/S/N) | Selected | Deferred | Rework result |
|---|---|---|---|---|---|
| 1 | docs/reviews/2026-11-28-feature-cli-init-repo-uncommitted.md | 0/4/7/5/3 | F-3, F-4, F-9, F-6, F-17, F-2 (D-12) | F-5, F-1, F-7, F-8, F-10, F-11, F-12, F-13, F-14, F-15, F-16, F-18, F-19 (D-12) | R-1…R-6 implemented; 330 tests green |
| 2 | docs/reviews/2026-11-28-feature-cli-init-repo-uncommitted-r2.md | 0/2/2/1/0 | F-2 (D-13) | F-1, F-3, F-5 (D-13); F-4 open (plan §10 is not editable by this workflow) | 3 Change Log rows added |
| 3 | docs/reviews/2026-11-28-feature-cli-init-repo-uncommitted-r3.md | 0/0/1/0/0 | F-1 (D-14) | — | 1 corrective Change Log row added; no 4th round (D-14) |

Reviewer skills used: cc-ai-dotnet:dotnet-reviewer, cc-ai-dotnet:dotnet-tester.

Plan conformance in the last code review (round 2):
- All 64 planned test names exist and pass; 0 traceability regressions; 0 scope findings.
- NFR-7 is still *partial*: a direct link to outside the root is refused, but the `..` bypass (r2 F-1) remains. AC-19 is *partial*: the network part is only covered by the open NFR-2 check.
- Repeated finding: r2 F-1 is r1 F-3 in a new form. The first fix checked link targets as text, not against the real file system.

## 8. Decisions Log

| ID | Phase | Question | Decision | Origin |
|---|---|---|---|---|
| D-1 | 0 | Spec missing — continue plan-only? | n/a: the spec exists (docs/specs/cli-init-command.md) | — |
| D-2 | 0 | Dirty working tree | n/a: working tree clean at start | — |
| D-3 | 1 | K-1: §6.3 inline `trackers` vs STJ indentation | Standard 2-space indentation; IF-2 test expects §6.3 in that form | proposal |
| D-4 | 1 | K-2: requirement ID in the test name vs C-1 | Keep C-1 names; the ID lives only in the Trait | proposal |
| D-5 | 2 | Which implementation skills to keep | All six proposed kept (fundamentals, code-design, xmldocs, tester, nuget-manager, inspect); no excluded skill brought back; none added | proposal |
| D-6 | 2 | Review set | dotnet-reviewer plus plan conformance | proposal |
| D-7 | 4 | Direct or sub-agents | Sub-agents | proposal |
| D-8 | 3 | Task → skill mapping | Adopted as proposed | proposal |
| D-9 | 4 | Parallel tasks | Sequential | proposal |
| D-10 | 5 | FR-18 on an empty existing AGENTS.md/CLAUDE.md | Section + LF only, no leading blank line | proposal |
| D-11 | 5 | IO error after an earlier warning | Keep the earlier warnings in the failure envelope | proposal |
| D-12 | 7 | Review round 1: which findings to fix | Fix F-3, F-4, F-9, F-6, F-17, F-2; defer the rest; fix before report | user's own (selection) |
| D-13 | 7 | Review round 2: which findings to fix | Fix F-2 only; defer F-1, F-3, F-5; F-4 left to the user | user's own (selection; F-1 recommended but not chosen) |
| D-14 | 7 | Review round 3: how to finish | Add the corrective row, then write the report without a 4th round | proposal |

## 9. Open Items

- **NFR-7 link bypass (r2 F-1, Major, deferred — D-13):** `RepositoryLinkGuard` resolves `..` in a link target as plain text. With `self -> .` and `AGENTS.md -> self/../outside.txt` (or `a/up -> ..` and `.shadekit -> a/up/../outdir`), `init` still writes outside the repository root (reproduced). Fix proposal: a segment-by-segment walk against the real file system, in the round-2 report. The doc remarks in `RepositoryLinkGuard.cs` and `AgentFilesWriter.cs` claim more than the code does.
- **r2 F-3 (Minor, deferred):** an absolute in-repo link that names the root through a symlinked prefix (`/tmp/…` vs `/private/tmp/…`) is refused with `io-error` (logged in the Change Log).
- **r2 F-5 (Suggestion, deferred):** tests for the `..` cases, for creating `.shadekit` through an in-repo directory link, and for asserting that the delete was attempted.
- **r2 F-4 (Minor, open for the user):** plan §10 Spec Feedback needs a G-18 note. A link that leaves the root and invalid UTF-8 in an agent file are now `io-error`, but FR-24 only says "while writing" and NFR-7 does not say how a violation is reported. Proposed wording is in the round-2 report. Update it through `create-dev-plan` or in the spec.
- **Deferred in round 1 (D-12):**
  - r1 F-5: non-atomic rewrite of an existing AGENTS.md/CLAUDE.md.
  - r1 F-1: Change Log gap for extra traited tests. This round-1 gap still has no row.
  - r1 F-7: git stderr is discarded (`safe.directory` refusals show up as `not-a-git-repo`).
  - r1 F-8: inherited `GIT_DIR`/`GIT_WORK_TREE`.
  - r1 F-10: Windows path comparisons in integration tests; the new link tests also need symlink rights.
  - r1 F-11: if/else inside two planned tests.
  - r1 F-12: the AC-19 test cannot detect network use.
  - r1 F-13: concept §9 tech-stack point.
  - r1 F-14: no CLI help.
  - r1 F-15: `plan.md` template has no "Code-base analysis" section.
  - r1 F-16: further missing test cases (worktrees/submodules, cancellation).
  - r1 F-18: unused FakeItEasy in the IT project.
  - r1 F-19: test name `WriteClaudeMd_ImportLine_SkipsFile` also covers negative rows.
- **Blocked or partial tasks:** #11 — NFR-2 manual check (network off) open for the developer.
- **Open by plan decision:** OQ-1 (checklist copy actor, wording made actor-neutral); OQ-2 / C-5 (cross-OS run of AC-19 / AC-22, later CI).
- **Consistency notes not acted on:** K-3 (no spec commit in the plan header), K-4 (line numbers in Constraint 4), K-5 (Core clone not at v6.10.0), K-6 (manual Verifies Todos), K-8.
- **Skills requested but not loadable:** none.
- **Spec Feedback still open in the plan:** C-1…C-6 backports; G-1, G-8…G-17; plus r2 F-4 above.
- **Template content not changed by design:** concept DOR-07 / DOD-10 (bugfix items) are missing from the checklist templates; adding items is out of scope (spec §9, Q-26).

## 10. Hand-over

The changes are **uncommitted**. Suggested next steps:
1. `git diff` and `git status --untracked-files=all`: review the changes (92 files, including the three review reports and this report) against this report and the plan.
2. `git add` / `git commit` what you accept. Stage files by name. The Change Log in the plan explains every difference from the frozen plan.
3. Run the NFR-2 check with the network disabled, and decide on the open items in §9, above all the NFR-7 link bypass (r2 F-1).
