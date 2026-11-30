> **Date:** 2026-11-30
> **Plan:** docs/plans/cli-feature-commands.md @ f5ef2cb (plan set: 1 of 1)
> **Spec:** docs/specs/cli-feature-commands.md @ f5ef2cb
> **Branch:** feature/cli-commands-new
> **Mode:** sub-agents (sequential)
> **Status:** complete. Developer manual checks NFR-1 (Windows/Linux) and NFR-2 (network off) are open. Deferred review findings are in §9.

# `shade-kit feature …`: create features and choose the current one

## 1. Summary

This run implemented `docs/plans/cli-feature-commands.md`: the command group `shade-kit feature` with `new` (text, file, or GitHub issue source), `current`, `set`, `list`, and `show`. It also covers the initial `feature.json`, the local current-feature pointer, and the README and concept updates.
- All 18 tasks are `done`, and every planned automated test is green.
- There were 3 review rounds and 2 rework rounds (R-1 to R-4). Both round-1 Major findings are fixed.
- The user deferred the remaining Minor, Suggestion, and Nitpick findings (§9).
- The suite grew from 314 to 1212 tests, and the build has 0 warnings.

**Nothing has been committed.** Review the diff and commit what you accept.

## 2. Preconditions

- Working tree at start: clean. **FACT:** `git status --porcelain` was empty, so no D-2 question was needed. Branch `feature/cli-commands-new`.
- Plan-set dependencies: n/a, single plan.
- Partial implementation found: no. There were no ticked Todos and no Change Log rows at the start.
- Build at start: green, 0 warnings. Tests: 314 passed (**FACT**).
- Tooling note: Serena has no C# language server in this project, so its symbol tools failed. The run used the built-in read, search, and edit tools.

## 3. Consistency Check

| ID | Finding | Severity | IDs / tasks | Decision |
|---|---|---|---|---|
| K-1 | The plan header said `Spec … @ uncommitted`. Spec and plan were then committed together in `f5ef2cb`, so the spec has not drifted | note | header | recorded |
| K-2 | Codebase Findings / Constraints cite `Directory.Packages.props:24` for `Microsoft.Extensions.TimeProvider.Testing`; it is on line 25 (version 10.11.0) | note | Constraint, Findings | recorded |
| K-3 | Task #5 lists the pre-existing `ShadeKitCodes.UsageError` as consumed "from #1" | note | #5 | recorded |
| K-4 | Task #15's Todo "confirm `CliCommandGroup` / `OptionValue` / `IsRequired` against 6.10.0" was answered in Phase 1. **FACT:** all three exist in the 6.10.0 package DLLs. `FakeTimeProvider.SetLocalTimeZone` exists in 10.11.0 | note | #15, #7, #8 | recorded; #15 confirmed the constructor shapes |
| K-5 | Core has `InternalsVisibleTo` only for UnitTests. The integration tests use only public Core types, and Cli has `InternalsVisibleTo` for the integration tests | note | #7–#17 | recorded |
| K-6 | Task #16 merges the NFR-1 and NFR-5 manual checks into one Todo | note | #16 | recorded |
| K-7 | FR-41: the plan treats a folder name that does not match the ID pattern as invalid, which follows from spec §3 plus FR-6 | note | #6 | recorded |
| K-8 | Found during #2, missed in Phase 1. AC-4's ID `gh-142-login-sso` contradicts FR-16: the title "Login with SSO" gives the slug `login-with-sso` | blocking (for #11) | AC-4, FR-16 | D-7: the test follows FR-16; the spec fix is left to the user |
| K-9 | Found during #2. A `trackers["github.com"]` prefix from `config.json` is only type-checked, so `GH` or `../x` produces an ID outside the pattern (NFR-7 gap) | blocking (for #11) | NFR-7, FR-17, FR-20 | D-8: #11 checks the composed ID and fails with `config-invalid` |

Known Spec Feedback carried over (not re-checked): IF-1…IF-6 assigned by the plan; C-1 (`gh auth status` first), C-2 (`TimeProvider`), C-3 (trait prefix `cli-feature-commands:`); G-3…G-15.

## 4. Skills

**Runtime discovery:** 11 relevant skills were found in the runtime list for .NET 10, C#, xUnit v3, FakeItEasy, Spectre.Console, and CPM (D-3).

| Skill | Category | Proposed use | Outcome |
|---|---|---|---|
| cc-ai-dotnet:dotnet-fundamentals | knowledge (baseline) | implementation, all code tasks | kept |
| cc-ai-dotnet:dotnet-tester | tester | implementation, all tasks | kept |
| cc-ai-dotnet:dotnet-xmldocs | documentation | implementation, #1–#15, #17 | kept |
| cc-ai-dotnet:dotnet-nuget-manager | tooling | implementation, #7, #8 | kept |
| refactoring-code (Rider) | tooling | implementation, #4, #15 | dropped by user (D-3) |
| cc-ai-dev:code-design | knowledge (design pass) | excluded (plan fixes the file structure) | included by user (D-3) |
| cc-ai-dotnet:dotnet-inspect | tooling | excluded (K-4 already verified) | stayed excluded |
| mattpocock-skills:tdd | tester (generic) | excluded (overlaps tests-first and dotnet-tester) | stayed excluded |
| cc-ai-dotnet:dotnet-dev | workflow | excluded (nested workflow) | stayed excluded |
| cc-ai-dev:refactor | refactoring | excluded (no description, fit unverified) | stayed excluded |
| cc-ai-dotnet:dotnet-reviewer | reviewer | review (Phase 6) | used in all 3 rounds |

**Mapping (as confirmed, D-4) and as actually loaded:**

| Task | Mapped skills | Loaded (from implementer report) |
|---|---|---|
| #1–#6, #9–#15, #17 | dotnet-fundamentals, dotnet-tester, code-design, dotnet-xmldocs | all four, before the first edit (every report) |
| #7, #8 | the above + dotnet-nuget-manager | all five, before the first edit |
| #16 | dotnet-fundamentals, dotnet-tester | both, before the first edit |
| #18 | none (Markdown only) | none |
| Rework R-1…R-4 | dotnet-fundamentals, dotnet-tester, code-design, dotnet-xmldocs | all four, before the first edit |
| Review rounds 1–3 | dotnet-reviewer, dotnet-tester | both |

The sub-agents skipped the skills' interactive user gates (code-design user questions, dotnet-reviewer parameter and strategy prompts) because a sub-agent has no user. Every report records this.

## 5. Implementation

| Task | Title | Status | Planned tests | Green | Deviations (Change Log) | Attempts |
|---|---|---|---|---|---|---|
| #1 | Codes, exit codes, config reader, precondition | done | 6 | 6 | 2 | 1 |
| #2 | Naming rules: IDs, slugs, titles | done | 7 | 7 | 4 (+2 rows for #11 from D-7/D-8) | 1 |
| #3 | Git client: current branch and git user | done | 2 | 2 | 2 | 1 |
| #4 | GitHub issue reader and issue rendering | done | 5 + NFR-8 manual | 5 | 4 | 1 |
| #5 | Source detection and request content | done | 5 | 5 | 2 | 1 |
| #6 | Feature document, store, and pointer file | done | 6 | 6 | 3 | 1 |
| #7 | Current feature: resolver and `feature current` | done | 6 | 6 | 4 | 1 |
| #8 | `feature new`: text and file sources | done | 7 | 7 | 3 | 1 |
| #9 | `feature new`: profile, config, git user, collisions | done (partial until #11 added the AC-15 prefix row) | 5 | 5 | 2 | 1 |
| #10 | `feature new`: pointer, current, IO errors | done | 5 | 5 | 2 (+2 rework rows) | 1 |
| #11 | `feature new`: GitHub issue source and duplicates | done | 6 + NFR-2 manual | 6 | 3 | 1 |
| #12 | `feature set` | done | 5 | 5 | 2 | 1 |
| #13 | `feature list` | done | 5 | 5 | 2 | 1 |
| #14 | `feature show` | done | 6 | 6 | 1 | 1 |
| #15 | CLI commands and JSON contract | done | 5 | 5 | 1 (+1 rework row) | 1 |
| #16 | Run guarantees | done | 3 + NFR-1/NFR-5 manual | 3 | 0 | 1 |
| #17 | Text output | done | 2 | 2 | 1 | 1 |
| #18 | Documentation | done | 5 manual (reviewer) | n/a (all 5 conform, review round 1) | 1 | 1 |

All 86 planned automated tests exist under their planned names with the trait `cli-feature-commands:<ID>`, and all pass. Review round 1 verified all 95 matrix rows. Every sub-agent result was verified independently: build, full test run, planned names and traits, changed files against the task's `Files`, and the tests read against the spec text. No task needed a retry.

Manual checks:
- NFR-5 was measured by the main agent on macOS arm64 (Debug, `dotnet shade-kit.dll`, 20 features): `feature new` 0.19 s, `feature list --json` 0.17 s.
- NFR-8, NFR-9, FR-60, FR-61, FR-62, and AC-25 were performed in review round 1 and conform.
- NFR-1 (Windows/Linux) and NFR-2 (network off) are still open for the developer.

Final full run: `dotnet build ShadeKitCore.slnx` gave 0 warnings and 0 errors. `dotnet test ShadeKitCore.slnx` gave 1212 passed, 0 failed, 0 skipped on 2026-11-30 19:21 (macOS arm64).

## 6. Deviations from the Plan

These are the Change Log rows added to `docs/plans/cli-feature-commands.md` during this run, verbatim. No deviation changes the meaning of a spec ID. The rows that come from user decisions cite their `D-n`.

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

## 7. Review

| Round | Report | Findings (Crit/Maj/Min/Sugg/Nit) | Selected | Deferred | Rework result |
|---|---|---|---|---|---|
| 1 | docs/reviews/2026-11-30-feature-cli-commands-new-uncommitted.md | 0/2/13/8/4 | M-1, M-2 (D-9) | all Minor, Suggestion, Nitpick (D-9, none selected) | R-1, R-2 done; 1210 tests green |
| 2 | docs/reviews/2026-11-30-feature-cli-commands-new-uncommitted-r2.md | 0/0/2/3/1 | m-1 option A, s-2, s-3 (D-11) | m-2, s-1, nitpick (D-11) | R-3, R-4 done; 1212 tests green |
| 3 | docs/reviews/2026-11-30-feature-cli-commands-new-uncommitted-r3.md | 0/0/0/1/2 | none, accepted (D-13) | s-1, n-1, n-2 (D-13) | n/a |

Reviewer skills used: cc-ai-dotnet:dotnet-reviewer and cc-ai-dotnet:dotnet-tester. Plan conformance in round 1 (full) was 95/95 matrix rows verified, 0 Change Log gaps, and 0 scope findings. Rounds 2 and 3 (delta only) found correct traits, a Change Log row for every change, and no scope creep.

Rework items:
- **R-1 (M-1, FR-51):** once `FeatureStore.Create` has succeeded, `feature new` no longer fails when the resolver throws. R-3 refined this: `current` is then always `(null, none)`, still `ok:true`, and `pointer-not-set` appears only when the pointer write failed.
- **R-2 (M-2, FR-4/IF-1):** `UsageErrorBoundary.MoveFlagsToEnd` moves the bare flags `--json` and `--active` to the end before CreativeCoders.Cli 6.10.0 parses them. Without it, the parser takes the next token as the flag's value.
- **R-4 (s-2, s-3):** stronger and additional tests for these paths.

## 8. Decisions Log

| ID | Phase | Question | Decision | Origin |
|---|---|---|---|---|
| D-1 | 0 | Spec present or plan-only run? | Spec `docs/specs/cli-feature-commands.md` exists; no question needed | proposal |
| D-2 | 0 | Dirty working tree? | Clean at start; no question needed | proposal |
| D-3 | 2 | Skill set | Kept dotnet-fundamentals, dotnet-tester, dotnet-xmldocs, dotnet-nuget-manager; dropped refactoring-code; added code-design (override); review set dotnet-reviewer | user's own (selection) |
| D-4 | 3 | Task → skill mapping | Adopted as proposed | proposal |
| D-5 | 4 | Direct or sub-agents? | Sub-agents | proposal |
| D-6 | 4 | Parallel? | Sequential | proposal |
| D-7 | 5 (#2) | AC-4 (`gh-142-login-sso`) contradicts FR-16 (`login-with-sso`) | The AC-4 test follows FR-16 and expects `gh-142-login-with-sso`; the spec fix is left to the user | proposal |
| D-8 | 5 (#2) | Invalid `trackers["github.com"]` prefix (NFR-7 gap) | #11 checks the composed ID with `FeatureIds.IsValid` → `config-invalid` | proposal |
| D-9 | 7 (round 1) | Which findings to fix? | M-1 and M-2; no Minor selected, so all are deferred | user's own (selection) |
| D-10 | 7 (round 1) | Fix first or accept? | Fix first | proposal |
| D-11 | 7 (round 2) | Which findings to fix? | m-1 option A, s-2/s-3; m-2 deferred | user's own (selection) |
| D-12 | 7 (round 2) | Fix first or accept? | Fix first | user's own |
| D-13 | 7 (round 3) | Fix the nitpicks or accept? | Accept and write the report | proposal |

## 9. Open Items

**Spec decisions for the user:**
- D-7: spec AC-4, §6.2, and §6.4 still show `gh-142-login-sso` for the title "Login with SSO". Under FR-16 that is `gh-142-login-with-sso`.
- Round-3 s-1: spec FR-51 does not say that `feature new` reports `current = (null, none)` without a further warning when the current feature cannot be resolved after the write (R-3). The r3 report proposes wording.
- D-8 (`config-invalid` for a prefix that gives an invalid ID) is not reflected in spec FR-20.
- Round-1 BOM finding (O-1/O-12): `config.json`, `feature.json`, and the pointer reject a leading UTF-8 BOM. The spec is silent.

**Deferred review findings** (details in the review reports; decisions D-9, D-11, D-13):
- Round 1, Minor:
  - One unreadable `feature.json` aborts `feature list` and the issue duplicate check with `io-error` instead of a `feature-invalid` warning (FR-41).
  - The rollback in `FeatureStore.Create` can delete a folder that a concurrent run created for the same ID (FR-50).
  - A failing `gh auth status` drops gh's stderr and may report network failures as `gh-auth-required` (unverified gh behaviour).
  - A comment with a null author fails the whole issue read (O-6, unverified gh output).
  - BOM handling (above).
  - `feature set` writes the pointer and then the resolver may throw (O-21), so the run reports `ok:false` with the pointer already changed.
  - Plan Change Log B3-1: extra traced tests of #4, #5, #7, #10, #11, #12, #14 have no row.
  - Test findings T-1…T-6: the AC-23 expected exit is derived from the envelope; the IF-5 warning rows are tautological; four clauses are asserted nowhere (FR-22 link guard, IF-6 unset key, NFR-4 pointer bytes, NFR-6 package refs); conditional logic in test bodies; weak or brittle assertions; no direct `ExternalCommandRunner` tests.
- Round 1, Suggestion:
  - Split `FeatureNewService` (O-20).
  - Validate option-only usage errors before reading an issue.
  - One shared `FeatureCommand.RunAsync` / `InvalidId` helper (O-25, O-26).
  - One `StrictJsonFile` helper (O-13).
  - A `FeaturePhases` constants type.
  - An `EnvelopeOutput.Write` CLI helper (O-30).
  - Split `FeatureNewServiceTests` and deduplicate test helpers (T-7).
  - A process-level exit 0 with warnings test (T-8).
- Round 1, Nitpick:
  - `--phase` without a value runs unfiltered (O-28); option values that start with `-` are read as options (O-29).
  - Local name in `ReadStringMap`.
  - Member order in `FeatureListFilter`.
  - T-9.
- Round 2:
  - m-2 (Minor): the flag list in `UsageErrorBoundary` is hard-coded. A future bool option would bring M-2 back unless a reflection guard test is added.
  - s-1: the `MoveFlagsToEnd` remarks do not mention that a valueless option now takes the token after a moved flag.
  - Nitpick: `FaultyFileSystem` setup duplication.
- Round 3: n-1 (three copies of the `FaultyFileSystem` setup; read failures say "write failure") and n-2 (the init test has no init spec trait and no stderr check).

**Behaviour changes from R-2 to be aware of:**
- `feature show --json true <id>` is now a usage error.
- `feature new --source --json "x"` now creates feature "x".
- `init --json extra` now exits 2.

**Upstream:** the issue against `CreativeCoders.Cli` 6.10.0 (a bool option consumes the next non-boolean token) has not been filed. Filing it is a write to a remote and needs your approval.

**Developer manual checks:**
- NFR-1: run `dotnet test ShadeKitCore.slnx` on Windows and Linux. Only macOS arm64 has been verified.
- NFR-2: with the network off, `feature new --source "x" --json` succeeds and an issue source fails with `issue-read-failed` or `gh-auth-required`.

**Notes found during implementation, not acted on** (open items in the run, spec silent):
- O-3/O-5/O-18: empty titles from a hash-only line, a blank `.md` file name, or an empty issue title; the slug falls back to `feature`.
- O-4: `Limit` does not trim after the cut.
- O-8: `--source` is not trimmed.
- O-9: an unpaired surrogate in text throws.
- O-10/O-17: a symlinked feature folder gives `io-error`.
- O-11: `createdAt` without an offset is accepted.
- O-15: multi-line `--title`.
- O-16: a whitespace-only git user is accepted.
- O-19: a non-canonical stored `source.value`.
- O-22: `--phase foo` outside a repository reports the locator error first.
- O-23: `--phase` is case-sensitive and not trimmed.
- O-24: unknown stored phases.
- O-7: `ExternalCommandRunner` direct tests.

**Consistency notes not acted on:** K-1…K-7 (recorded only).

**Skills the user asked for that were not loadable:** none.

## 10. Hand-over

The changes are **uncommitted** on `feature/cli-commands-new`. In total, 115 paths changed: 19 tracked files modified (README, concept, plan, CLI/Core sources, tests, csproj) and 96 new files (sources, tests, 3 review reports, this report).

Suggested next steps:
1. Run `git diff` and inspect the new files to review the changes against this report and the plan. The plan's Change Log (§11) explains every difference from the frozen plan.
2. `git add` / `git commit` what you accept. The kit itself never commits (P7).
3. Decide the spec items in §9 (AC-4 example ID, FR-51 sentence, D-8 in FR-20, BOM). Run the manual checks NFR-1 and NFR-2. Choose which deferred findings to schedule.
