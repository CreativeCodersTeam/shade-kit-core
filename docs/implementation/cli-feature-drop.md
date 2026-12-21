> **Date:** 2026-12-17
> **Requirement:** work package C1 in `docs/work-packages.md`
> **Spec:** `docs/specs/cli-feature-drop.md` (written in this run)
> **Branch:** feature/c1-feature-drop
> **Mode:** direct
> **Status:** complete. The delete of read-only files on Windows is not proven until CI has run. Deferred review findings are in §9.

# `shade-kit feature drop <id>`: delete an unwanted feature

## 1. Summary

This run added the command `shade-kit feature drop <id> [--yes] [--json]`. It deletes the folder of a feature in any
phase, and the local pointer when it names that feature. It deletes nothing without `--yes` or a "y" of the human at a
terminal, and it never changes git. Both planned tasks are done, with two review rounds and one rework round; a real
defect found in round 1 (R-2) is fixed. The suite has 2428 tests, all green on macOS.

**Nothing has been committed.** Review the diff and commit what you accept.

## 2. Preconditions

- Working tree at start: clean (D-1).
- Runtime skill list: available.
- Size note: n/a, the change touches more than five files.
- Tooling: Serena had no active language server and the tokensave server was not connected, so the run used the built-in
  read, search, and edit tools.

## 3. Requirement and Acceptance Criteria

C1 asks for a command that removes an unwanted feature, with spec and implementation in the pattern of the other
`feature` commands: `Feature/Drop/` in the CLI, a Core service returning an `Envelope<T>`, `--json`, and codes in
`ShadeKitCodes`. It left confirmation, allowed phases, the pointer, branches, and uncommitted files open.

The AC numbers here are those of the run; the spec numbers its own criteria. FDS = `FeatureDropServiceTests` (Core unit
tests), FDT = `FeatureDropTests` (integration tests). All tests pass.

| AC | Text | Origin | Tests | Verdict (review round 2) |
|---|---|---|---|---|
| AC-1 | The folder is deleted completely, other features stay | explicit | FDS `DropAsync_Confirmed_DeletesFolderAndKeepsOtherFeatures`, `DropAsync_Confirmed_ReturnsFeatureAndDeletedFiles`, `DropAsync_InvalidFeatureFolder_DeletesFolderWithoutTitleAndPhase`, `DropAsync_FolderWithoutFeatureJson_DeletesFolder`; `FeatureDataJsonTests.Serialize_FeatureDropData_MatchesSpecifiedShape`; FDT `Drop_FolderWithReadOnlyFile_DeletesFolder` | proven (executed: removed `store.Delete`) |
| AC-2 | `--json` writes exactly one envelope, otherwise text | explicit | FDT `Drop_JsonWithYes_WritesOneEnvelopeAndExitsWithZero`, `Drop_YesWithoutJson_PrintsDroppedFeatureAsText`, `Drop_UnknownOptionMissingOrInvalidId_ExitsWithUsageError`; `--yes` row of `UsageErrorBoundaryTests`; drop rows of `FeatureTextRendererTests` | proven (executed: envelope written twice; JSON printed in text mode) |
| AC-3 | No deletion without confirmation; a question only at a terminal without `--json` | explicit | FDS `DropAsync_NotConfirmedAndPromptNotAllowed_FailsWithoutAsking`, `DropAsync_PromptDeclined_FailsWithConfirmationRequired`, `DropAsync_PromptAccepted_DeletesFolder`, `DropAsync_Confirmed_NeverAsks`, `DropAsync_InvalidFeatureNotConfirmed_MessageSaysFolderHoldsNoValidFeature`, `DropAsync_ControlCharactersInTitle_AsksWithoutThem`, `DropAsync_DirectionOrSeparatorCharacterInTitle_AsksWithoutIt`; `FeatureDropCommandTests`; `ConsoleConfirmationPromptTests`; FDT `Drop_NoTerminalWithoutYes_FailsWithoutAskingAndKeepsFolder`; drop rows of `FeatureRunGuaranteeTests` | proven (executed: `AllowPrompt` always true / always false; answer ignored; `Interactive` ignored) |
| AC-4 | Every phase can be dropped | explicit | FDS `DropAsync_AnyPhase_DeletesFolder` | proven (executed: phase `done` refused) |
| AC-5 | A pointer to the feature is deleted, with a warning when it was the current feature; any other pointer stays | explicit | FDS `DropAsync_PointerNamesFeature_DeletesPointerAndWarns`, `DropAsync_PointerDoesNotNameFeature_KeepsPointerUnchanged`, `DropAsync_BranchNamesFeature_WarnsCurrentFeatureDropped`, `DropAsync_BranchNamesOtherFeature_DeletesPointerWithoutWarning`, `DropAsync_PointerCannotBeDeleted_SucceedsWithStalePointer`, `DropAsync_PointerAndFilesChangeDuringQuestion_UsesStateAfterAnswer` | proven (executed: pointer kept; any pointer deleted; no second read) |
| AC-6 | No git change; a branch naming the feature stays | explicit | FDT `Drop_FeatureOfCurrentBranch_KeepsBranchAndCommits`, `Drop_CommittedFeature_LeavesDeletionUnstaged`; drop rows of `FeatureRunGuaranteeTests` | proven (executed: deletion staged; branch deleted) |
| AC-7 | Invalid ID → `usage-error`, unknown ID → `feature-not-found` | implicit | FDS `DropAsync_InvalidId_FailsWithUsageErrorWithoutTouchingFiles`, `DropAsync_UnknownId_FailsWithFeatureNotFoundWithoutAsking`, `DropAsync_FolderDisappearsDuringQuestion_FailsWithFeatureNotFound` | proven (executed: ID check disabled; wrong code) |
| AC-8 | Repository errors as for the other `feature` commands | implicit | FDS `DropAsync_NotInitialized_FailsWithNotInitialized`, `DropAsync_GitNotFoundWhileReadingBranch_FailsWithoutDeleting` | proven (executed: locator error replaced), with a deferred gap (§9) |
| AC-9 | Failed delete → `io-error`; links never lead a delete outside the repository | implicit | FDS `DropAsync_FolderCannotBeDeleted_FailsWithIoErrorAndKeepsPointer`, `DropAsync_FolderIsLinkOutsideRoot_FailsWithIoErrorAndKeepsTarget`; `RepositoryFilesTests.DeleteFile_LinkOutsideRoot_ThrowsAndKeepsTarget`; FDT `Drop_FolderWithLink_DeletesFolderAndKeepsLinkTarget` | proven (executed: pointer deleted first; link guard off) |
| AC-10 | Spec, concept, README, `PACKAGE.md`, CLAUDE.md, and work packages match | explicit | `RepositoryDocumentationTests.Readme_FeatureSection_NamesDropCommand` | read-checked — not executed (only the README part has a test) |

Nine criteria are proven by execution, one is read-checked, none is unproven. The direction-character test was added after
round 2; it was red before the fix.

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | Working tree | Clean, no question | — | — |
| D-2 | G-1 confirmation | `--yes`, or an interactive confirmation; a documented exception to NFR-3 of `cli-feature-commands` | user's own | 1 |
| D-3 | G-2 phases | All, also `done` | user's own | 1 |
| D-4 | G-3 pointer | Deleted when it names the feature, with a warning when that was the current feature; changes concept §4.5 | user's own | 1 |
| D-5 | G-4 uncommitted files | No special case; message and docs point it out | recommended accepted | 1 |
| D-6 | When to ask | Only at a terminal without `--json`; otherwise `confirmation-required` | recommended accepted | 1 |
| D-7 | Answer "no" | `confirmation-required`, exit 1 | recommended accepted | 1 |
| D-8 | 1 Structure (G-5) | New spec file | recommended accepted | 1 |
| D-9 | 2 Architecture | Interface in Core, prompt in the CLI | user's own | 1 |
| D-10 | 3 Naming | `IConfirmationPrompt` / `ConsoleConfirmationPrompt`, otherwise `FeatureDrop…` | user's own | 1 |
| D-11 | 3 Naming (G-7) | Warning code `current-feature-dropped`, for branch and pointer | recommended accepted | 1 |
| D-12 | 4 API contracts | `data` = `id`, `title`, `phase`, `path`, `files`, `pointerRemoved` | recommended accepted | 1 |
| D-13 | 5 Error handling (G-6) | Broken feature folders can be dropped | recommended accepted | 1 |
| D-14 | 5 Error handling (G-8) | Pointer cannot be deleted: success with `stale-pointer`; folder cannot be deleted: `io-error` | recommended accepted | 1 |
| D-15 | 6 Test strategy | Unit, `TestConsole`, in-process with real git, few process tests | recommended accepted | 1 |
| — | 7 Persistence | File system, real deletion | pre-answered — concept §3.1 "Deletes an unwanted feature folder" | 1 |
| — | 8 Dependencies | n/a — `Spectre.Console` and `Spectre.Console.Testing` were already referenced | n/a | 1 |
| D-16 | Gate 2 | Four implementation skills kept; `skills/` stays unchanged | user's own (selection) | — |
| D-17 | Gate 2 | Review by `dotnet-reviewer` and `feature-dev:code-reviewer` | user's own | — |
| D-18 | Gate 3 | Two tasks as proposed | recommended accepted | — |
| D-19 | Gate 3 | Direct mode | recommended accepted | — |
| D-20 | Gate 5, round 1 | R-1 and R-2 as proposed; seven smaller findings fixed, three deferred | user's own (selection) | — |
| D-21 | Gate 5, round 2 | Three findings fixed, one deferred; no third round | user's own (selection) | — |

Waivers: none.

### Design notes

| # | Decision | Principle | Alternative rejected — why |
|---|---|---|---|
| 1 | `FeatureDropService` is its own service | SRP: deleting changes for other reasons than choosing the current feature | A method on `FeatureCurrentService` — would need the prompt there |
| 2 | `FeatureFailures` holds the errors the `feature` services share; `FeatureCurrentService`, `FeatureShowService`, and `FeatureListService` use it instead of private copies | DRY | A fourth copy in the new service |
| 3 | After a "yes" the whole state is read again | One consistent state for pointer, files, and warning | Re-reading only the pointer — file list and warning could be outdated |
| 4 | `RepositoryFiles.DeleteDirectory` clears read-only attributes on Windows only | KISS | On every platform — could fail on Unix where the delete itself succeeds |

**Characterization tests:** none needed; existing tests pin the messages of the three services.
**Left alone:** `WorkflowFailures.MapAsync` has the same body as `FeatureFailures.MapAsync` except for the git message.

## 5. Skills

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| cc-ai-dotnet:dotnet-fundamentals | knowledge | implementation | kept |
| cc-ai-dotnet:dotnet-tester | tester | implementation | kept |
| cc-ai-dotnet:dotnet-xmldocs | documentation | implementation | kept |
| cc-ai-dev:code-design | knowledge | implementation, optional | kept |
| cc-ai-dotnet:dotnet-dev | workflow | excluded — nested workflow | stayed excluded |
| cc-ai-dotnet:dotnet-nuget-manager | tooling | excluded — no package change | stayed excluded |
| cc-ai-dotnet:dotnet-reviewer | reviewer | review | used in both rounds |
| feature-dev:code-reviewer (agent) | review agent | review, fallback | used in both rounds |

Both tasks and the rework used the same four implementation skills, loaded once by the main agent.

## 6. Tasks

### Task #1 — Spec and Core service (Status: done)

- Delivers: AC-1, AC-3 to AC-5, AC-7 to AC-9.
- Files: the spec; `FeatureDropService`, its interface, request, and data; `IConfirmationPrompt`; changes in
  `ShadeKitCodes`, `CurrentFeaturePointer`, `FeatureStore`, `RepositoryFiles`. Packages: n/a, no new dependency.
- Verifier: main agent. Smoke-check: n/a, no CLI yet.
- Renamed tests: `DropAsync_InvalidPointer_KeepsPointerUnchanged` and
  `DropAsync_PointerNamesOtherFeature_KeepsPointerUnchanged` became the theory
  `DropAsync_PointerDoesNotNameFeature_KeepsPointerUnchanged`.
- Deviations: `FeatureFailures.cs` and the three services that use it were not in the task's file list (design note 2).
  The tests were written before the code but first run together with it, so in this task they were not seen failing.

### Task #2 — CLI command, prompt, and documentation (Status: done)

- Delivers: AC-2, AC-3, AC-6, AC-10.
- Files: `FeatureDropCommand`, `FeatureDropOptions`, `ConsoleConfirmationPrompt`; changes in `ShadeKitApp`,
  `UsageErrorBoundary` (`--yes`), `FeatureTextRenderer`, `FeatureCommandGroup`; README.md, `PACKAGE.md`, CLAUDE.md,
  concept, `cli-feature-commands.md`, `skill-new.md`, `work-packages.md`. Packages: n/a, no new dependency.
- Verifier: main agent. Smoke-check in a scratch repository, with a pseudo-terminal: "n" keeps the folder (exit 1), "y"
  deletes it (exit 0), `--json` never asks. Repeated after the rework of round 1.
- Deviations: `docs/specs/skill-new.md` was added, because it still called `feature drop` Proposed. The README test is one
  fact, not a check of every document.

### Rework

- **R-1** (round 1, Critical, test gap): no test proved that `--json` never asks. New `FeatureDropCommandTests`.
- **R-2** (round 1, Major, defect): the pointer was read before the question and deleted after it, so a pointer that another
  session had changed in between was lost. The state is now read again after the answer (FR-16). The regression tests were
  red before the fix.

## 7. Review

| Round | Report | Critical | Major | Minor | Suggestion | Nitpick | Rework done | Selected | Deferred |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-17-feature-c1-feature-drop-uncommitted.md` | 1 | 1 | 5 | 4 | 2 | R-1, R-2 | 7 | 3 (D-20) |
| 2 | `docs/reviews/2026-12-17-feature-c1-feature-drop-uncommitted-round2.md` | 0 | 0 | 1 | 1 | 2 | — | 3 | 1 (D-21) |

- Round 1 conformance: 8 proven (executed) / 1 read-checked / 1 unproven. Round 2: 9 / 1 / 0.
- `feature-dev:code-reviewer` wrote no file. Its two Minor findings per round are covered by the table, except that it also
  named line separators (U+2028, U+2029) for the title filter; they are included in the fix.
- The remaining round 1 finding, the missing implementation report, is solved by this file.
- The fixes after round 2 were not reviewed again (D-21). In the round 2 report the main agent replaced raw invisible
  direction characters in one code sample by `\u` escapes; nothing else in it was changed.

## 8. Verify Before Committing

- The first CI run on Windows: `Drop_FolderWithReadOnlyFile_DeletesFolder` and `Drop_FolderWithLink_…` in
  `FeatureDropTests.cs`. The Windows branch in `RepositoryFiles.DeleteDirectory` ran only with its platform check forced on,
  on macOS.
- Dropping a `done` feature is allowed (D-3). Only the confirmation protects finished evidence that was never committed.
- `FeatureCurrentService`, `FeatureShowService`, and `FeatureListService` changed without an intended change in behaviour.
- The wording of concept §4.5, which was Decided and now names `feature drop` as the one command that removes the pointer.

## 9. Open Items

Deferred by the user:

- A feature folder that is itself a link inside the repository: only the link is removed, but `files` and the question
  count the files seen through it (round 1).
- No drop test for `not-a-git-repo` (round 1).
- The text "confirm with --yes" also appears after a human's "no", and does not tell an agent to ask the human first
  (round 1).
- No test protects that clearing read-only attributes skips links (round 2).

## 10. Final Verification

- Build: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- Full suite: `dotnet test ShadeKitCore.slnx` → 2428 passed, 0 failed, 0 skipped (macOS).
- Smoke-check: see task #2; the direction-character filter came later and is covered by unit tests only.

## 11. Skill-Invocation Log

Task #1 — Spec and Core service

- [x] dotnet-fundamentals — invoked before the first write of the run (`docs/specs/cli-feature-drop.md`)
- [x] dotnet-tester — invoked before the first write of the run; its separate gap-analysis agent was not started, the
  review's test and mutation checks took that place
- [x] dotnet-xmldocs — invoked before the first write of the run
- [x] code-design — invoked before the first write of the run; design notes in §4

Task #2 — CLI command, prompt, and documentation

- [x] dotnet-fundamentals, dotnet-tester, dotnet-xmldocs, code-design — the same invocations, before the first write of
  `FeatureDropTests.cs`

R-1, R-2, and the selected findings of both rounds

- [x] dotnet-fundamentals, dotnet-tester, dotnet-xmldocs, code-design — the same invocations, before the first write of
  `FeatureDropCommandTests.cs`
