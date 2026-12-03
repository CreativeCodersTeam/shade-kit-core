> **Date:** 2026-12-03
> **Plan:** docs/plans/cli-phase-commands.md @ e55c55b (plan set: 1 of 1)
> **Spec:** docs/specs/cli-phase-commands.md @ e55c55b
> **Branch:** feature/cli-phase-commands
> **Mode:** sub-agents (sequential)
> **Status:** complete. The developer manual checks NFR-1 (Windows/Linux) and NFR-2 (network-off run) are open, so Task #17 is `partial`. Deferred review findings are in §9.

# `shade-kit step done`, `plan approve`, `phase enter`, and `status`: record and show the workflow state

## 1. Summary

This run implemented `docs/plans/cli-phase-commands.md`:
- the writing commands `step done <step>`, `plan approve`, and `phase enter <phase>`, which record the workflow state of the current feature in its `feature.json`;
- the read-only `status`, which shows the state, the steps of the profile, the files, and the skills to call next;
- the README, concept, and CLAUDE.md updates.

Results:
- 17 of 18 tasks are `done`. Task #17 is `partial`: its automated tests are green, and two manual checks are left for the developer.
- All 75 planned automated tests are green.
- There were 2 review rounds and 1 rework round (R-1 to R-4, plus two Change Log fixes). The round-1 Major finding and all five Minor findings are fixed.
- The suite grew from 1212 to 2105 tests, and the build has 0 warnings.

**Nothing has been committed.** Review the diff and commit what you accept.

## 2. Preconditions

- **Working tree at start:** clean. **FACT:** `git status --porcelain` was empty, so no D-2 question was needed. The branch was `feature/cli-phase-commands`.
- **Plan-set dependencies:** n/a, single plan.
- **Partial implementation found:** no. There were no ticked Todos and no Change Log rows at the start.
- **Build at start:** green, 0 warnings. 1212 tests passed (**FACT**).

## 3. Consistency Check

| ID | Finding | Severity | IDs / tasks | Decision |
|---|---|---|---|---|
| K-1 | The plan header says `Spec … @ uncommitted (written 2026-12-02)`. Spec and plan were then committed together in `e55c55b`, and the spec has not changed since | note | header | recorded |
| K-2 | Task #17 puts the manual checks NFR-1, NFR-2, and NFR-5 in one Todo line instead of one line per check | note | #17 | recorded |

No blocking findings. **FACT:** every spec ID is in the matrix, and every AC is in exactly one Verifies block. The Verifies blocks match the first Todos of their tasks. Every consumed type exists, and the cited `file:line` constraints still hold.

Known Spec Feedback carried over (not re-checked):
- IF-1 to IF-5, assigned by the plan
- C-1, the FR-52 order of the alternatives
- C-2, the argument check after FR-1/FR-2
- G-3 to G-12
- the spec's Review Notes about `wrong-phase`

## 4. Skills

**Runtime discovery:** the runtime skill list was matched against the plan (C#/.NET 10, xUnit v3, FakeItEasy, AwesomeAssertions, Spectre.Console CLI, XML docs, no new packages). That gave 9 candidates.

| Skill | Category | Proposed use | Outcome |
|---|---|---|---|
| cc-ai-dotnet:dotnet-fundamentals | knowledge (baseline) | implementation | kept (D-1) |
| cc-ai-dotnet:dotnet-tester | tester | implementation | kept (D-1) |
| cc-ai-dotnet:dotnet-xmldocs | documentation | implementation | kept (D-1) |
| cc-ai-dev:code-design | knowledge (design) | implementation | kept (D-1) |
| cc-ai-dotnet:dotnet-reviewer | reviewer | review (Phase 6) | used in both review rounds (D-1) |
| cc-ai-dotnet:dotnet-dev | workflow | excluded: nested workflow | stayed excluded |
| mattpocock-skills:tdd | workflow/tester | excluded: duplicates the plan's test-first Todos | stayed excluded |
| cc-ai-dotnet:dotnet-inspect | tooling | excluded: not needed | stayed excluded |
| cc-ai-dotnet:dotnet-nuget-manager | tooling | excluded: no dependency change | stayed excluded |

The "include excluded skills anyway" question got no answer, so its default (none) applied. No skills were added.

**Mapping (as confirmed, D-2) and as actually loaded.** Every implementer report listed every mapped skill as loaded before its first edit, and every report was checked (verification check 0).

| Task | Mapped skills | Loaded (from implementer report) |
|---|---|---|
| #1–#10, #13, #15, #16 | dotnet-fundamentals, dotnet-tester, dotnet-xmldocs, code-design | all four, before first edit |
| #11, #12 | dotnet-fundamentals, dotnet-tester, dotnet-xmldocs | all three, before first edit |
| #14, #17 | dotnet-fundamentals, dotnet-tester | both, before first edit |
| #18 | none (Markdown only) | none mapped |
| Rework R-1 to R-4 | dotnet-fundamentals, dotnet-tester, dotnet-xmldocs, code-design | all four, before first edit |
| Review rounds 1 and 2 | dotnet-reviewer, dotnet-tester | both |

## 5. Implementation

| Task | Title | Status | Planned tests | Green | Files | Deviations | Attempts |
|---|---|---|---|---|---|---|---|
| #1 | Workflow definition and codes | done | 5 | 5 | `Core/Workflow/WorkflowDefinition.cs`, `Core/Output/ShadeKitCodes.cs`, 2 test files | 1 (Change Log) | 1 |
| #2 | Valid workflow state | done | 1 | 1 | `FeatureState.cs`, `FeatureStateReader.cs`, 1 test file | 0 | 1 |
| #3 | History entries and `phase enter` rules | done | 5 | 5 | `HistoryEntry.cs`, `WorkflowRules.cs`, `Core/Features/FeatureDocument.cs` (not in Files), 2 test files | 1 (Change Log) | 1 |
| #4 | `step done` rules | done | 6 | 6 | `WorkflowRules.cs`, `FeaturePaths.cs`, 1 test file | 1 (Change Log, review F-1) | 1 |
| #5 | `plan approve` rules | done | 5 | 5 | `WorkflowRules.cs`, 1 test file | 0 | 1 |
| #6 | `next` rule | done | 2 | 2 | `NextSkill.cs`, `NextSkills.cs`, 1 test file | 0 | 1 |
| #7 | Feature folder IO | done | 5 | 5 | `RepositoryFiles.cs`, `FeatureStore.cs`, `FeatureStateUpdate.cs`, 3 test files | 0 | 1 |
| #8 | Current-feature context and failure mapping | done | 5 | 5 | `WorkflowContextLoader.cs`, `WorkflowFailures.cs`, `FeatureFolders.cs`, 2 test files | 1 (Change Log) | 1 |
| #9 | `WorkflowService`: `phase enter` | done | 5 | 5 | `PhaseEnterRequest.cs`, `WorkflowStateData.cs`, `WorkflowService.cs`, 2 test files | 1 (Change Log, review F-5) | 1 |
| #10 | `WorkflowService`: `step done` / `plan approve` | done | 4 | 4 | `StepDoneRequest.cs`, `WorkflowService.cs`, 2 test files | 2 (Change Log, review F-3/F-4) | 1 |
| #11 | `phase enter` acceptance | done | 6 | 6 | `InProcessWorkflow.cs`, `FeatureFixtures.cs`, `PhaseEnterTests.cs` | 0 | 1 |
| #12 | `step done` / `plan approve` acceptance | done | 7 | 7 | `InProcessWorkflow.cs`, `StepDoneTests.cs`, `PlanApproveTests.cs` | 0 | 1 |
| #13 | `StatusService` | done | 6 | 6 | `StatusData.cs`, `StatusService.cs`, `InProcessWorkflow.cs`, 3 test files | 0 | 1 |
| #14 | Common preconditions | done | 3 | 3 | `WorkflowPreconditionTests.cs` | 0 | 1 |
| #15 | CLI commands and JSON contract | done | 4 (+1 manual) | 4 | 11 files in `Cli/Step`, `Cli/Plan`, `Cli/Phase`, `Cli/Status`; `ShadeKitApp.cs`; `WorkflowTextRenderer.cs`; `WorkflowCommandTests.cs` | 1 (Change Log) | 1 |
| #16 | Text output | done | 4 | 4 | `WorkflowTextRenderer.cs`, `WorkflowTextRendererTests.cs`, `WorkflowCommandTests.cs` | 1 (Change Log) | 1 |
| #17 | Run guarantees | partial: NFR-1 and the NFR-2 network-off run are open | 2 (+4 manual) | 2 | `WorkflowRunGuaranteeTests.cs` | 0 | 1 |
| #18 | Documentation | done | 0 (+4 manual) | n/a | `README.md`, `docs/shade-kit-initial-concept.md` | 0 | 1 |

All implementers ran the planned tests first. Tasks #11, #12, #14, and #17 test production code that earlier tasks had already built, so their tests failed only at compile time, or not at all, before they turned green. No production bug was found by them.

**Manual checks**

| ID | Result |
|---|---|
| NFR-1 | Only the macOS run was performed: `dotnet test ShadeKitCore.slnx` gave 2105 passed. **Open for the developer:** the run on Windows and on Linux |
| NFR-2 | Code review done. **FACT:** `WorkflowService(IGitClient, IFileSystem, TimeProvider)` (`WorkflowService.cs:35`), `StatusService(IGitClient, IFileSystem)` (`StatusService.cs:24`), `WorkflowContextLoader(IGitClient, IFileSystem)` (`WorkflowContextLoader.cs:54`). `Core/Workflow` uses no `Http`, `System.Net`, `Process`, or `Console`. **Open for the developer:** run `phase enter spec --json` and `status --json` with the network off |
| NFR-5 | Measured once on macOS (Apple M4 Pro), Debug build, on a feature with 20 files: `status --json` took 0.13–0.15 s over 3 runs, and `step done research --json` took 0.14 s. There is no target |
| NFR-6 | **FACT**, by a grep of `src/` from the main agent and the reviewer: step IDs and skill names occur as string literals only in `Core/Workflow/WorkflowDefinition.cs`. `Cli/` only parses and renders. The history action values in `WorkflowTextRenderer` are JSON contract values (Change Log #16) |
| NFR-8 | Mapping below |
| FR-70, FR-71, AC-24 | Done by the implementer and repeated by the reviewer: pass. README has the Roadmap rows Available and the section "`shade-kit` workflow commands". The concept status line, §3.1, §4.4, and §6.6 match the spec |
| FR-72 | **FACT:** `git diff --stat -- skills/` is empty, and nothing under `skills/` is untracked |

NFR-8 mapping, by `cli-phase-commands:` traits:
- **Every precondition (unit tests with MockFileSystem/FakeItEasy):**
  - `WorkflowContextLoaderTests`: FR-1, FR-2, FR-3, FR-5
  - `FeatureStateReaderTests`: FR-5
  - `StepDoneRulesTests`: FR-21 to FR-24
  - `ApprovePlanRulesTests`: FR-30 to FR-33
  - `EnterPhaseRulesTests`: FR-41 to FR-44
  - `WorkflowServiceTests`: FR-14, FR-20, FR-40
  - `WorkflowServiceIoErrorTests`: AC-20
- **FR-26 reset:** `StepDoneRulesTests` (unit); `StepDoneTests` AC-10 and AC-11 (integration).
- **`next` table:** `NextSkillsTests` (384 + 24 rows); `WorkflowDefinitionTests` (FR-53); `StatusTests` AC-17.
- **Valid-state check:** `FeatureStateReaderTests`, `WorkflowContextLoaderTests`; `WorkflowPreconditionTests` AC-14.
- **Field preservation:** `FeatureStateUpdateTests` FR-10; `PhaseEnterTests` AC-15.
- **Git user set and not set (real git):**
  - `PhaseEnterTests` AC-1 and AC-13
  - `StatusTests` AC-19
  - `WorkflowCommandTests` (git-user-missing exit-code case)
  - `WorkflowRunGuaranteeTests` (`NoGitUser` cases)
- **Branch resolution:** `StatusTests` AC-17; `WorkflowRunGuaranteeTests` (`Branch` cases).
- **`ShadeKitProcess` (exit codes, stdout, usage errors):** `WorkflowCommandTests` (IF-1, FR-4, AC-3, AC-21, AC-22); `WorkflowRunGuaranteeTests` (AC-25, NFR-3).

Final full run: `dotnet build ShadeKitCore.slnx` gave 0 warnings and 0 errors. `dotnet test ShadeKitCore.slnx` gave 2105 passed, 0 failed, 0 skipped on 2026-12-03, after rework round 1 and confirmed by review round 2. The `--filter-trait "Requirement=cli-phase-commands:*"` filter gave 639/639 in Core.UnitTests and 134/134 in Cli.IntegrationTests.

## 6. Deviations from the Plan

The Change Log rows added to `docs/plans/cli-phase-commands.md` during this run, verbatim. None of them is a functional deviation: no spec ID changed its meaning.

| Date | Task | Change | Reason | Origin |
|---|---|---|---|---|
| 2026-12-03 | #1 | `WorkflowDefinition.NextPhase`, `ArtifactOf`, `SkillOf` also throw `ArgumentException` for an unknown or `null` input (the plan named it only for `StepsOf`); nine extra implementation-detail tests without requirement traits | `null` would read as "done" / "no artifact" and `SkillOf` is non-nullable; callers validate with `IsPhase` / `IsStepId` first; no spec ID changes | implement-dev-plan |
| 2026-12-03 | #3 | `FeatureDocument.ToWholeSeconds` (`Core/Features/FeatureDocument.cs`, not in Files) changed from `private` to `internal` with XML docs; `HistoryEntry.ToJson` reuses it for `at`. Nine extra implementation-detail tests without requirement traits | One rule for cutting `createdAt` and `at` to whole seconds (FR-12), no duplicate; no spec ID changes | implement-dev-plan |
| 2026-12-03 | #8 | `WorkflowFailures.MapAsync<TData>` carries the constraint `where TData : class` | `Envelope<TData>` requires `TData : class`; without it the method does not compile | implement-dev-plan |
| 2026-12-03 | #15 | Assembly-level `[SuppressMessage("Naming", "CA1716", Scope = "namespace", Target = "~N:CreativeCoders.ShadeKit.Cli.Step")]` in `Cli/Step/StepCommandGroup.cs`, with a justification | CA1716 fails the build because `Step` is a Visual Basic keyword; the namespace follows the planned folder `Cli/Step/` and the command group `step`; the CLI is an executable that no other language consumes (reason recorded per Global Constraint 2) | implement-dev-plan |
| 2026-12-03 | #16 | `WorkflowTextRenderer` holds private constants for the history `action` values `enter`, `approve`, `step`, `approve-plan` (duplicates of the internal `HistoryEntry.Action…` constants); status marks the recommended skill as `/<skill> (recommended)` and prints `Next skills: none` for an empty `next` | `HistoryEntry` is internal to Core and InternalsVisibleTo covers only Core.UnitTests; action values are JSON contract values (§6.3), not step IDs or skill names, so NFR-6 is unaffected; FR-54 leaves the marking wording open | implement-dev-plan |
| 2026-12-03 | #4 | Three extra test methods with requirement traits: `StepDoneRulesTests.StepDone_RefineWithoutArtifact_SucceedsWithoutAskingPredicate` (FR-23) and `StepDone_CreateDevPlanFirstRecord_AppendsOnlyStepEntryWithoutWarning` (FR-26) take the `refine` case and the "first record" case out of the planned FR-23 and FR-26 tests; `StepDone_RepeatedStepArtifactNotPresent_FailsWithArtifactMissing` (FR-23) is new; four implementation-detail tests without traits | One scenario per test method; no spec ID changes; review F-1 | implement-dev-plan |
| 2026-12-03 | #4–#16 | Extra implementation-detail tests without requirement traits: #4 4, #5 3, #7 7, #8 9, #9 6, #10 4, #13 5, #16 1; extra theory rows in the planned tests of #15 and #17 | Guard clauses, error paths, and edge cases from the dotnet-tester gap analysis; no spec ID changes; review F-2 | implement-dev-plan |
| 2026-12-03 | #10 | `WorkflowServiceTests.StepDoneAsync_ResetsApproval_WritesBothEntriesWithSameAt` (FR-12) uses an advancing `FakeTimeProvider` (`AutoAdvanceAmount = 1s`) | A frozen clock could not catch two separate clock readings; review F-3 (R-1) | implement-dev-plan |
| 2026-12-03 | #10 | Three implementation-detail tests in `WorkflowServiceTests`: `StepDoneAsync_ArtifactLinkLeadsOutsideRoot_FailsWithIoErrorAndWritesNothing`, `StepDoneAsync_GitMissingWhileReadingUser_FailsWithGitNotFoundAndWritesNothing`, `ApprovePlanAsync_GitMissingWhileReadingUser_FailsWithGitNotFoundAndWritesNothing` | Service-level coverage of the io-error and git-not-found paths; review F-4 (R-2) | implement-dev-plan |
| 2026-12-03 | #9 | The `git-user-missing` warning of the writing commands no longer contains the absolute repository root ("The git user of the repository is incomplete, …"); the FR-13 test asserts the exact text and that the root is absent | NFR-1: paths in the envelope are repository-relative; `feature new` unchanged; review F-5 (R-3) | implement-dev-plan |
| 2026-12-03 | — | `CLAUDE.md` (not in File Structure): lines 7–12 and 84–87 now list the implemented commands and state that the skills' CLI calls tables stay unchanged until the skills get their own spec (FR-72) | CLAUDE.md contradicted the code; review F-6 (R-4), user decision D-5 | implement-dev-plan |

Choices that the spec leaves open and the implementers made, all recorded in the code docs and tests:
- the error and warning message texts, such as the `feature-invalid` reasons, `phase-transition-invalid`, `step-required`, `artifact-missing`, `wrong-phase`, the `plan-approval-reset` variants, and the usage-error lists
- the `no-current-feature` hint, which has no ID option
- the `git-not-found` text, which does not name the repository root
- duplicate `completedSteps` entries, which are accepted because FR-5 does not forbid them

## 7. Review

| Round | Report | Findings (Critical/Major/Minor/Suggestion/Nitpick) | Selected | Deferred | Rework result |
|---|---|---|---|---|---|
| 1 | docs/reviews/2026-12-03-feature-cli-phase-commands-uncommitted.md | 0/1/5/8/5 | F-1, F-2, F-3, F-4, F-5, F-6 (D-5) | the 8 Suggestions and 5 Nitpicks (D-5) | F-1 and F-2 got Change Log rows from the main agent. R-1 to R-4 were done by a sub-agent and verified: 2105 passed, plus 4 Change Log rows |
| 2 | docs/reviews/2026-12-03-feature-cli-phase-commands-uncommitted-r2.md | 0/0/0/0/1 | — | N-1 (D-6: accepted) | F-1 to F-6 all confirmed resolved; no regression |

Round-1 findings, F-1 to F-6:
- F-1 (Major): Change Log gap for three extra FR-23/FR-26 tests in `StepDoneRulesTests`
- F-2: Change Log rows for the extra implementation-detail tests were inconsistent
- F-3: the FR-12 unit test used a frozen clock
- F-4: two service-level failure paths had no test
- F-5: the `git-user-missing` warning named the absolute repository root (NFR-1)
- F-6: `CLAUDE.md` was stale

**FACT:** R-1 was checked against a version that reads the clock once per entry. The test failed against it, and the change was then reverted byte-identically.

Reviewer skills used: `cc-ai-dotnet:dotnet-reviewer` and `cc-ai-dotnet:dotnet-tester`.

Plan conformance in the final round:
- **Matrix:** 84 rows. 82 pass, and 2 are open for the developer (NFR-1, and the NFR-2 network-off run). Round 1's own summary said 86 rows; the round-2 reviewer counted 84.
- **Change Log:** 0 gaps.
- **Scope:** 0 findings.

## 8. Decisions Log

| ID | Phase | Question | Decision | Origin |
|---|---|---|---|---|
| D-1 | 2 | Which skills to load for implementation, whether to include excluded skills anyway, which review set, and whether to add skills | Keep dotnet-fundamentals, dotnet-tester, dotnet-xmldocs, and code-design. The override question got no answer, so its default applied: no excluded skill included. Review set: dotnet-reviewer. No additions | user's choice (proposal); default applied for the unanswered override |
| D-2 | 3 | Adopt the task-to-skill mapping? | Adopt as proposed | user's choice (proposal) |
| D-3 | 4 | Direct or sub-agents? | Sub-agents, one per task | user's choice (proposal) |
| D-4 | 4 | Sequential or parallel? | Sequential, in plan order | user's choice (proposal) |
| D-5 | 7 | Which round-1 findings to fix? | F-1, F-2, F-3, F-4, F-5, and F-6, then fix first. The Suggestions and Nitpicks are deferred | user's choice (proposal plus all Minors) |
| D-6 | 7 | Round 2 found one Nitpick: accept or fix? | Accept and write the report | user's choice (proposal) |

There was no D-question for the working tree, because it was clean.

## 9. Open Items

**Developer manual checks (Task #17 `partial`)**
- NFR-1: run `dotnet test ShadeKitCore.slnx` on Windows and on Linux and record the result. So far only macOS has been run (2105 passed).
- NFR-2: run `phase enter spec --json` and `status --json` in a test repository with the network off.

**Deferred review findings (D-5, D-6)**

Round 1, Suggestions:
- `ReadActorAsync` repeats `FeatureNewService.ReadCreatorAsync`. A shared `GitActor` helper would remove the copy.
- The history action constants are duplicated in `WorkflowTextRenderer`. Public `HistoryActions` constants in Core would remove the copy.
- `Render<TData>`, `WriteField`, and `StringOf` are duplicated between `FeatureTextRenderer` and `WorkflowTextRenderer`.
- The field-name literals `phase`, `completedSteps`, `planApproved`, and `history` appear in both `FeatureStateReader` and `FeatureStateUpdate`.
- Phase and profile literals outside `WorkflowDefinition`, in pre-existing files: `FeatureListFilter.KnownPhases`, `FeatureNewService.KnownProfiles`, `FeatureDocument.InitialPhase`, and the `ShadeKitConfig` default profile.
- Integration-test helpers are copied between test classes: `CreateRepositoryWithCurrentFeatureAsync`, `AssertJsonEqual`, `ReadFeatureAsync`, `SnapshotWorkTree`, and the §6.4 JSON.
- No process-level test shows a domain or usage error of a workflow command in text mode, as `FeatureCommands_TextDomainOrUsageError_PrintErrorWithoutEnvelope` does for the feature commands.
- The "warning" kind rows of the IF-5 test cannot fail.

Round 1, Nitpicks:
- the CA1716 suppression (logged, acceptable)
- the renderer comment cites "spec §6.6" where it should be §6.3
- a `==` string comparison in `WorkflowRules.cs:59`
- the `git-not-found` text mentions the git user, which `status` never reads
- README `next` table column alignment, and the `artifact-missing` code missing from the concept §4.4 row `step done implement-dev-plan`

Round 2, Nitpick (N-1):
- `WorkflowServiceTests.cs:106`: `NotContain(Root)` is redundant after the exact `Be(...)` check.

**Notes not acted on**
- `FeatureNewService.cs:442-443`: the `git-user-missing` error of `feature new` still names the absolute repository root. This belongs to another spec and was out of scope.
- `GitStateSnapshot` cannot capture a detached HEAD. It is also open how AC-25 should treat a `.shadekit/` folder that git tracks, because the snapshot compares tracked status. Both come from the Task #17 gap analysis.
- A group without a subcommand, such as `shade-kit step --json`, exits 2 with framework text and no envelope. `feature --json` already behaves the same way, and these forms are not in spec §6.1.
- Consistency notes K-1 and K-2 are recorded only.

**Spec Feedback still open in the plan**
- C-1: the FR-52 table row "`implement`, `implement-dev-plan` done" in the spec still lists the alternatives in the old order. The code and the README follow profile order (`shade-kit-plan`, then `shade-kit-implement`).
- C-2, and G-3 to G-12, should be taken into the spec.
- The spec's Review Notes section can be removed.

**Not loadable:** none.

## 10. Hand-over

The changes are **uncommitted**. Suggested next steps:
1. Run `git diff` and `git status`: review the changes against this report and the plan. There are 65 code, test, and documentation files, plus the plan, the two review reports, and this report.
2. `git add` / `git commit` what you accept. The Change Log in the plan (§11) explains every difference from the frozen plan.
3. Run the open manual checks NFR-1 and NFR-2, and handle the deferred findings in §9.
