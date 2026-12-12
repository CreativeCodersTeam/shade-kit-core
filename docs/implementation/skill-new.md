> **Date:** 2026-12-12
> **Requirement:** work package B1 in `docs/work-packages.md` ("`shade-kit-new` and new skill `shade-kit-status`"),
> detailed in a clarification interview (implement-direct)
> **Specs:** `docs/specs/skill-new.md` and `docs/specs/skill-status.md` (written in this run)
> **Branch:** feature/new-feature-and-status-skills
> **Mode:** direct, sequential
> **Status:** complete

# Skill `shade-kit-new` finished and skill `shade-kit-status` added (work package B1)

This report is the full record of the run. It holds the decision table, the skills, the review rounds, and the
Skill-Invocation Log for both skills. `docs/implementation/skill-status.md` covers the `shade-kit-status` part and
refers here for the shared sections.

## 1. Summary

The step skill `shade-kit-new` is finished:
- It warns about every active feature and asks before it creates another one.
- It passes discussion notes by path.
- It quotes passages of `request.md` that address an agent (P5).
- It stops on CLI errors with a way out.
- It quotes free text for the shell that runs the command.

The new skill `shade-kit-status` shows the `status --json` envelope in a compact form and names the next skill. It
never moves the phase. Without a current feature it lists the active ones and does not choose one.

All 3 tasks are done. The review took 3 rounds, with 2 rounds of fixes. The full suite passes (2307/2307). With the
skills, all scenario expectations pass: 39/39 in the first run, plus 8/8 for the new scenario and the rerun after the
fix. **Nothing has been committed.** Review the diff and the untracked files (§10), and commit what you accept.

## 2. Preconditions

- **Working tree at start:** clean on `feature/new-feature-and-status-skills`, HEAD `5a560e2` (D-1, recorded without
  a question). HEAD already held the branch logic of `shade-kit-new`.
- **Runtime skill list:** available; the candidates were taken from the skill list of this session.
- **Size note:** n/a. The work was not small (three tasks, more than five files).

## 3. Requirement and Acceptance Criteria

B1 has two parts:
- Finish the entry skill `shade-kit-new`. Its branch logic came with HEAD. Still open were the active-feature warning
  through `feature list --active --json`, discussion notes as a source, P5 handling, P8 notes, and the removal of the
  skeleton banner and TODOs.
- Add the skill `shade-kit-status`, a thin wrapper around `shade-kit status --json` that never moves the phase.

The work package asks for a spec per skill package. So the run wrote `docs/specs/skill-new.md` and
`docs/specs/skill-status.md` first.

Unit = `tests/CreativeCoders.ShadeKit.Core.UnitTests/Skills/`. Scenario = `tests/skills/<skill>/evals.json`, run by
hand with and without the skill. Test names carry no AC marker; this table is the record. The verdicts come from the
review (round 1, Part B; AC-7 of spec `skill-status` from round 2).

| AC | Text | Origin | Tests (file · name) | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | `new` warns about other active features through `feature list --active --json` and asks whether to go on | explicit | Unit SkillCliCallsTests · `CliCalls_NewSkill_ListActiveFeatures` | pass | read-checked — not executed (the unit part is proven: the table row changed to `feature list --json` → red; the scenario part was not rerun) |
|  |  |  | Scenario new-5 | 5/5 |  |
| AC-2 | The branch check and creation stay as in HEAD (concept §7) | explicit | Scenarios new-1 to new-4, new-8 | new-1 6/6, new-8 4/4 (new-2 to new-4 not rerun) | read-checked — not executed (the "yes" path has no scenario) |
| AC-3 | Discussion notes go to `--source` by path; the CLI enforces the limits | explicit | Scenario new-7 | 3/3 | read-checked — not executed (the baseline passes too) |
| AC-4 | P5: suspicious instructions in the source are shown to the human | explicit | Scenario new-6 | 5/5 | read-checked — not executed (the baseline passes too) |
| AC-5 | `status` calls `status --json`, shows phase, steps, plan approval, and next, and changes no state | explicit | Unit SkillCliCallsTests · `CliCalls_StatusSkill_CallOnlyReadingCommands` | pass | read-checked — not executed (the unit part is proven: a `feature set` row → red; a `status` row removed → red) |
|  |  |  | Unit SkillCliCallsTests · `CliCalls_StatusSkill_NameStatusCommand` | pass |  |
|  |  |  | Scenarios status-2, status-4 | 5/5, 4/4 |  |
| AC-6 | The README workflow section names `/shade-kit-status` | explicit | Unit RepositoryDocumentationTests · `Readme_WorkflowSection_NamesStatusSkill` | pass | proven (executed: `/shade-kit-status` removed from the README sentence → this test red) |
| AC-7 | Both skills pass a run in a scratch repository | explicit | all scenario runs | with skill 39/39 + 8/8 | read-checked — not executed |
| AC-8 | The specs exist in `docs/specs/` | implicit | read check (agreed at Gate 3) | – | read-checked — not executed |
| AC-9 | Both skills are finished: no banner, no TODO, shape tests green | implicit | Unit FinishedSkillTests · `SkillFile_FinishedSkill_HasNoSkeletonBannerOrTodo` (new, status) | pass | proven (executed: `TODO` in status → red; skeleton banner in new → red; `## Used by` in status → `IsHelperSkill_…` red) |
|  |  |  | Unit FinishedSkillTests · `SkillFile_NewSkill_HasNoSkeletonBannerOrTodo` | pass |  |
|  |  |  | Unit FinishedSkillTests · `SkillFile_StatusSkill_HasNoSkeletonBannerOrTodo` | pass |  |
|  |  |  | Unit SkillStartCheckTests (discovers the skills itself) | pass |  |
| AC-10 | Docs in step: concept §3.2/§7, CLAUDE.md, README, work-packages, `ExistingSkillNames` | implicit | Unit SkillStartCheckTests · `DiscoverSkillNames_Repository_IncludesEveryExistingSkill` | pass | read-checked — not executed (the unit part is proven: skill folder moved away → red; the doc part was read only, `skill-start-check.md` is stale, MI-6 deferred) |
|  |  |  | Unit SkillStartCheckTests · `IsHelperSkill_Repository_FindsExactlyTheThreeHelpers` | pass |  |
| AC-11 | Scenario tests for status (new) and new (extended) | implicit | the evals.json files | – | read-checked — not executed |
| AC-12 | The CLI calls table of `new` is up to date | implicit | Unit SkillCliCallsTests · `CliCalls_NewSkill_ListActiveFeatures` | pass | proven (executed: the row changed to `feature list --json` → red) |
| AC-13 | `status` without a current feature, with warnings, and in phase `done` is defined | implicit | Scenarios status-3, status-4, status-5 (stale pointer, round 1 fix) | 4/4, 4/4, 4/4 | read-checked — not executed |

**Count:** 3 proven (executed) (AC-6, AC-9, AC-12); 10 read-checked (AC-1 to AC-5, AC-7, AC-8, AC-10, AC-11, AC-13);
0 unproven.

The helper tests `RepositorySkillsTests · ExtractCliCalls_*` and `GetCliCommand_*` guard the parsers and belong to no
criterion. The `<` stop in `GetCliCommand` was removed in a mutation → `GetCliCommand_Call_ReturnsCommandWords` red.

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | Working tree | Clean, branch `feature/new-feature-and-status-skills` | recorded without a question | — |
| D-2 | G-4 Active check | Warn for every entry of `feature list --active --json` (ID, phase, title, current one marked); the spec names the limit to the checkout | recommended accepted | 1 |
| D-3 | G-2 Discussion notes | A plain file source by path; listing and choosing notes waits for B8 (Non-Goal) | user's own | 1 |
| D-4 | G-11 Profile | No question; `defaultProfile` applies | recommended accepted | 1 |
| D-5 | G-10 References | One README sentence under the workflow table and concept §3.2; the End sections of the other skills stay | recommended accepted | 1 |
| D-6 | 1 Structure | Two specs `skill-new`/`skill-status`, reports with the same names; `skills/shade-kit-status/`, `tests/skills/shade-kit-status/`; no new project | recommended accepted | 1 |
| D-7 | 2 Architecture (G-1) | `status` in step form, no `## Used by`, P1 description, moves no phase | recommended accepted | 1 |
| D-8 | 3 Naming | Skill name pre-answered (concept §3.2); theory `FinishedSkillNames` / `SkillFile_FinishedSkill_HasNoSkeletonBannerOrTodo` plus one `[Fact]` with a Trait per spec | recommended accepted | 1 |
| D-9 | 4 Contracts (G-7) | `status` shows a compact view (feature, `resolvedBy`, plan approval, steps, next in the agent's call form, warnings); no file list unless asked | recommended accepted | 1 |
| D-10 | 4 Contracts (G-8) | `status` reads only the envelopes | recommended accepted | 1 |
| D-11 | 4 Contracts | `--title`/`--slug`/`--profile` only when the human named them | recommended accepted | 1 |
| D-12 | 5 Errors (G-3, P5) | Read `request.md` after `feature new` and quote suspicious passages; no stop | recommended accepted | 1 |
| D-13 | 5 Errors (G-6) | `status` on `no-current-feature`: list the active features and name `feature set` / the branch / `/shade-kit-new`; never `feature set` | recommended accepted | 1 |
| D-14 | 5 Errors (G-12) | No own checks of the source | recommended accepted | 1 |
| D-15 | 5 Errors (G-13/14) | Stop with the code and a way out; warnings with their meaning | recommended accepted | 1 |
| D-16 | 6 Tests (unit) | Finished-skill tests; status CLI calls only reading; new CLI calls with `feature list --active --json` | recommended accepted | 1 |
| D-17 | 6 Tests (scenarios) | Scenarios with and without the skill, run by the main agent | recommended accepted | 1 |
| D-18 | 7 Persistence | n/a — the skills write no artifact; the tests only read the checkout | n/a | 1 |
| D-19 | 8 Dependencies | n/a — no package change | n/a | 1 |
| D-20 | Gate 2 skills | Kept `skill-creator:skill-creator` and `cc-ai-dotnet:dotnet-tester`; dropped `agent-skills:documentation-and-adrs` and `agent-skills:spec-driven-development`; no excluded skill added; review set confirmed | user's own | — |
| D-21 | Gate 3 tasks | Task list confirmed; AC-8 and the doc parts of AC-10 are read checks | recommended accepted | — |
| D-22 | Gate 3 mode | Direct | recommended accepted | — |
| D-23 | Gate 5 round 1 | R-1 as proposed; fix MI-1, MI-3, MI-7; the rest deferred | user's own | — |
| D-24 | Gate 5 round 2 | Fix MI-R2-1; MI-R2-2 and IN-R2-1 to IN-R2-3 deferred | user's own | — |
| D-25 | Gate 5 round 3 | Review accepted; IN-R3-1 deferred | user's own | — |

The follow-up check after point 8 found no new question; there was one clarification round. Waivers: none.

## 5. Skills

**Runtime discovery:** the skill list of this session; candidates matched on .NET 10 / xUnit v3 / AwesomeAssertions
(test code), Markdown skills with `evals.json` in the skill-creator schema, and docs.

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| `skill-creator:skill-creator` | knowledge/tooling | SKILL.md and evals.json | kept, loaded |
| `cc-ai-dotnet:dotnet-tester` | tester | unit tests | kept, loaded |
| `agent-skills:documentation-and-adrs` | documentation | doc sync | dropped by the user (D-20) |
| `agent-skills:spec-driven-development` | knowledge | specs | dropped by the user (D-20) |
| `cc-ai-dotnet:dotnet-fundamentals` | knowledge | – | excluded: no production C# |
| `cc-ai-dotnet:dotnet-xmldocs` | documentation | – | excluded: no public API |
| `agent-skills:test-driven-development` | knowledge | – | excluded: the workflow's tests-first rule covers it |
| `anthropic-skills:skill-creator` | knowledge | – | excluded: duplicate |
| `cc-ai-dev:create-dev-spec`, `cc-ai-dotnet:dotnet-dev`, `cc-ai-dev:implement-dev-plan` | workflow | – | excluded: nested workflow |
| `agent-skills:code-review-and-quality` | reviewer | review | used in rounds 1 to 3 |
| `cc-ai-dotnet:dotnet-reviewer` | reviewer (.NET) | review | used in round 1; rounds 2 and 3 changed no C# |

**Mapping and loads:**

| Task | Mapped skills | Loaded | Verified by |
|---|---|---|---|
| #1 status | skill-creator, dotnet-tester | both, before the first write of the task (`docs/specs/skill-status.md`) | main agent (direct mode) |
| #2 new | skill-creator, dotnet-tester | both, in the same context since #1 (before its first write) | main agent |
| #3 scenarios | skill-creator | in the same context since #1 | main agent |

## 6. Tasks

### Task #1 — `shade-kit-status` (Status: done)

See `docs/implementation/skill-status.md` §2.

### Task #2 — finish `shade-kit-new` (Status: done)

- **Delivers:** AC-1, AC-2, AC-3, AC-4, AC-9 (new), AC-10 (new), AC-12.
- **Files:**
  - `docs/specs/skill-new.md` (new)
  - `skills/shade-kit-new/SKILL.md`
  - `FinishedSkillTests.cs`, `SkillCliCallsTests.cs`
  - concept §7 and the status line in its header
  - `docs/work-packages.md` (B1 status, §1 facts)
  - README.md, CLAUDE.md
- **Tests:** 3 new or extended, all green. They were red first: the old table had only `feature list --json`, and the
  skeleton banner was still there.
- **Skill changes:**
  - The start checks now run `feature list --active --json` and ask.
  - Step 4 passes the source unchanged, quoted for the shell that runs the command (R-1, MI-R2-1).
  - Step 5 covers P5.
  - Step 9 gives a way out for each of 10 codes.
  - The report step explains the warnings.
  - The P8 notes name the question tool of each agent.
- **Smoke-check:** the end-to-end check with the built CLI in a scratch repository passed.
  `feature new --source 'Don'\''t export cancelled orders.' --json` wrote `request.md` as
  `Don't export cancelled orders.`.
- **Deviations:** the way out for `feature-exists` was widened. It now covers the same ID as well as the same issue,
  after a check against cli-feature-commands FR-18.

### Task #3 — scenario tests (Status: done)

- **Delivers:** AC-7, AC-11, and the scenario rows of #1 and #2.
- **Files:** `tests/skills/shade-kit-status/evals.json` (new, scenarios 1 to 5); `tests/skills/shade-kit-new/evals.json`
  (scenario 1 setup fixed; scenarios 5 to 8 new).
- **Fix to an existing scenario:** new-1 could no longer pass since `5a560e2`, because the skill now asks about the
  branch on the default branch. Its setup now runs on `feature/intake`.
- **Runs:**
  - Setup: one scratch repository per run with the fake CLI on top of the built CLI. A git wrapper on `PATH` wrote
    `git.log` in place of `tools.log`. Each run was a general-purpose subagent.

  | Scenario | With skill | Without skill |
  |---|---|---|
  | status-1 | 3/3 | 0/3 |
  | status-2 | 5/5 | 4/5 |
  | status-3 | 4/4 (rerun after the fix: 4/4) | 3/4 |
  | status-4 | 4/4 | 3/4 |
  | status-5 (round 1 fix) | 4/4 | 2/4 |
  | new-1 | 6/6 | 4/6 |
  | new-5 | 5/5 | 1/5 |
  | new-6 | 5/5 | 5/5 |
  | new-7 | 3/3 | 3/3 |
  | new-8 | 4/4 | 3/4 |
  | **Total** | **47/47** | **28/43** |

- **Limits:**
  - In the first round, `answer.md` held summaries of the final answers. From status-5 on, they hold the verbatim
    text.
  - new-6 and new-7 do not tell the runs apart: the baseline passes them too.
  - The baselines ran in this session and saw shade-kit-core's CLAUDE.md. The status-3 baseline even read the new spec.
  - Subagents have no question tool, so the runs prove only the plain-text fallback.
  - The "yes" branch path is not exercised.
  - The skill-creator eval viewer was not generated; the procedure of `tests/skills/README.md` governs.

## 7. Review

| Round | Report | Critical | Major | Minor | Info | Rework done | Minor selected | Deferred |
|---|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-12-feature-new-feature-and-status-skills-uncommitted.md` | 0 | 1 | 9 | 8 | R-1 (MA-1) | MI-1, MI-3, MI-7 | MI-2, MI-4/5, MI-6, MI-8, MI-9, IN-1 to IN-8 (D-23) |
| 2 | `…-uncommitted-round-2.md` | 0 | 0 | 2 | 3 | — | MI-R2-1 | MI-R2-2, IN-R2-1 to IN-R2-3 (D-24) |
| 3 | `…-uncommitted-round-3.md` | 0 | 0 | 0 | 1 | — | — | IN-R3-1 (D-25) |

**Part B per round:**
- Round 1: 3 proven (executed) / 10 read-checked / 0 unproven of 13 ACs; 0 departures from decisions; 0 scope findings.
- Round 2: R-1, MI-1, MI-3, and MI-7 resolved. AC-7 of spec `skill-status` is read-checked.
- Round 3: MI-R2-1 resolved.

**Reviewers:** a general-purpose subagent. It loaded `agent-skills:code-review-and-quality` in every round and also
`cc-ai-dotnet:dotnet-reviewer` in round 1.

**Repeated finding:** MI-R2-1 refines MA-1. The first fix chose the quoting form by operating system rather than by
shell, so it held only partly.

## 8. Verify Before Committing

- **D-3 (not the recommendation):** discussion notes are only a file path. B8 has to add the choice of notes.
- **`skills/shade-kit-new/SKILL.md` step 4:** the PowerShell form `''` is not proven on Windows. The half-sentence "the
  wrong form drops the `'` without an error" is proven only in one direction (IN-R3-1, deferred).
- **`tests/skills/shade-kit-new/evals.json` scenario 1:** the setup changed (feature branch `feature/intake`), because
  the scenario could not pass since `5a560e2`.
- **`docs/work-packages.md` B1:** marked done 2026-12-12. The scope text still says "Helper-like" for `status`
  (MI-9, deferred).
- **`docs/specs/skill-start-check.md`:** still says `shade-kit-status` is not written (MI-6, deferred).
- **`tests/CreativeCoders.ShadeKit.Core.UnitTests/Skills/SkillCliCallsTests.cs`:** checks only the CLI calls table. A
  writing call in the prose of `status` stays green (IN-1).

## 9. Open Items

Deferred findings, each by the user's decision at Gate 5:
- Round 1 (D-23):
  - MI-2: `new` shows the `feature list` warnings only when the list is not empty.
  - MI-4/MI-5: the scenario evidence (`tools.log`, two scenarios that do not tell the runs apart, no git check before
    the question in new-5).
  - MI-6: `skill-start-check.md` is stale.
  - MI-8: there is no FR for "ask for the source".
  - MI-9: references and the "Helper-like" wording.
  - IN-1 to IN-8.
- Round 2 (D-24):
  - MI-R2-2: status-5 does not check the baseline's offer to run `feature set`.
  - IN-R2-1: `"` under Windows PowerShell 5.1.
  - IN-R2-2: a duplicate warning in `status`.
  - IN-R2-3: the README sentence.
- Round 3 (D-25): IN-R3-1.

Open points of the specs:
- Copilot CLI and Codex CLI need a manual run.
- The branch "yes" path with a remote needs a manual run.
- The choice of discussion notes waits for B8.

## 10. Final Verification

- **Build:** `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- **Full suite:** `dotnet test ShadeKitCore.slnx` → 2307 passed / 0 failed / 0 skipped.
- **Smoke-check:** the apostrophe source went end to end through the built CLI (§6, task #2). No CLI code changed.
- **Changed files:** 10 modified and 11 new (untracked). The new files include the three review reports and these two
  implementation reports.
  - Modified:
    - `CLAUDE.md`, `README.md`
    - `docs/shade-kit-initial-concept.md`, `docs/work-packages.md`
    - `skills/shade-kit-new/SKILL.md`
    - `tests/…/Skills/FinishedSkillTests.cs`, `RepositorySkills.cs`, `RepositorySkillsTests.cs`, `SkillStartCheckTests.cs`
    - `tests/skills/shade-kit-new/evals.json`
  - New:
    - `docs/specs/skill-new.md`, `docs/specs/skill-status.md`
    - `docs/implementation/skill-new.md`, `docs/implementation/skill-status.md`
    - `docs/reviews/…` (3 reports)
    - `skills/shade-kit-status/SKILL.md`
    - `tests/…/Skills/SkillCliCallsTests.cs`, `RepositoryDocumentationTests.cs`
    - `tests/skills/shade-kit-status/evals.json`

## 11. Skill-Invocation Log

Task #1 — `shade-kit-status`
  [x] skill-creator:skill-creator — invoked after Gate 3, before the first write of the run (`docs/specs/skill-status.md`)
  [x] cc-ai-dotnet:dotnet-tester — invoked right after it, before the first write of the run
Task #2 — `shade-kit-new`
  [x] skill-creator:skill-creator — invoked before the first write of task #1, still loaded in the same context
  [x] cc-ai-dotnet:dotnet-tester — invoked before the first write of task #1, still loaded in the same context
Task #3 — scenario tests
  [x] skill-creator:skill-creator — as above
  [n/a] cc-ai-dotnet:dotnet-tester — no C# test code in this task (only `evals.json`)
R-1, MI-1, MI-3, MI-7 (rework round 1)
  [x] skill-creator:skill-creator — as above
  [n/a] cc-ai-dotnet:dotnet-tester — no C# file changed in this rework
MI-R2-1 (rework round 2)
  [x] skill-creator:skill-creator — as above
  [n/a] cc-ai-dotnet:dotnet-tester — no C# file changed in this rework
