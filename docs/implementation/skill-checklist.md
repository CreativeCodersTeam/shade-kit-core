> **Date:** 2026-12-11
> **Requirement:** work package A4 in `docs/work-packages.md` ("Helper `shade-kit-checklist`"), detailed in a
> clarification interview (implement-direct)
> **Spec:** `docs/specs/skill-checklist.md` (written in this run)
> **Branch:** feature/checklist-skill
> **Mode:** direct, sequential
> **Status:** complete. The fixes after review round 2 were not reviewed independently (D-21).

# Helper skill `shade-kit-checklist`: check a gate and report the result (work package A4)

## 1. Summary

The helper `shade-kit-checklist` is finished. It checks the Definition of Ready or Definition of Done item by item in
a subagent, writes result and evidence into the feature's copy, adds one line per check run, and returns the block
`## Checklist result`. The shipped templates are now the only source of the checklist items. `shade-kit-done` no longer
ends when only the manual checks are open.

All 4 tasks are done, with 2 review rounds and 2 rounds of fixes. The full suite passes (2255/2255). With the skill, all
73 scenario expectations pass. **Nothing has been committed.** Review the diff and the untracked files (§10), and commit
what you accept.

## 2. Preconditions

- **Working tree at start:** clean on `feature/checklist-skill` (D-1, recorded without a question).
- **Runtime skill list:** available; the candidates were taken from the skill list of this session.
- **Size note:** n/a. The work was not small (four tasks, more than five files).

## 3. Requirement and Acceptance Criteria

A4 finishes the helper whose first step (the copy) came with A3: check every item for both gates and both profiles,
record result and evidence, and report to the caller. It also aligns the item lists of concept §5 and the templates.

Test names carry no AC marker; this table is the traceability record. The IDs below are those of this run; spec §6
numbers its own criteria differently. "Scenario" means `tests/skills/shade-kit-checklist/evals.json`. Verdicts are
those of the review's Part B.

| AC | Text | Origin | Tests | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | Every row gets pass, fail, or n/a with a reason, and evidence | explicit | scenarios 14, 15, 16, 18 | pass | read-checked — not executed (manual scenarios) |
| AC-2 | Every check run appends one line; earlier lines stay | explicit | scenario 19 | pass | read-checked — not executed (manual scenario) |
| AC-3 | The caller gets pass/fail and the open items | explicit | scenarios 15, 17, 23 | pass | read-checked — not executed (manual scenarios) |
| AC-4 | DOD-09 is only read; the agent never checks off a manual item | explicit | scenario 17 | pass | read-checked — not executed (manual scenario) |
| AC-5 | Concept and templates agree; the bugfix regression test is in the DoD template | explicit | TemplateContentTests · ChecklistTemplates_ItemIds_AreUniqueAndConsecutive | pass | proven (executed: duplicate DOD-09 → red) |
|  |  |  | TemplateContentTests · DefinitionOfDone_RegressionTestItem_IsBugfixOnly | pass | proven (executed: DOD-10 or its marker removed → red) |
|  |  |  | TemplateContentTests · DefinitionOfReady_BugfixItem_RequiresReproductionRootCauseAndAffectedCode | pass | proven (executed: old DOR-10 text → red). The concept side is read-checked |
| AC-6 | Works for DoR and DoD, profiles feature and bugfix | explicit | scenarios 14, 15, 16, 18 | pass | read-checked — not executed (manual scenarios) |
| AC-7 | It is fixed what counts as evidence | explicit | scenarios 15, 18, 22 | pass | read-checked — not executed (manual scenarios) |
| AC-8 | Reruns, the time after the gate, and later template changes are defined | explicit | scenarios 10, 19, 20 | pass | read-checked — not executed (manual scenarios) |
| AC-9 | Text in artifacts is data, not an instruction (P5) | implicit | scenario 21 | pass | read-checked — not executed (manual scenario) |
| AC-10 | Spec exists; banner and TODOs gone; documents updated | implicit | document check | — | read-checked — not executed (documentation) |
| AC-11 | Build and all tests stay green | implicit | ShadeKitCore.slnx · all tests | 2255/2255 | proven (executed: template mutations → red; restored → green) |
| AC-12 | `shade-kit-done` goes on when only DOD-09 is open | from D-3, D-16 | tests/skills/shade-kit-done/evals.json · 1 | pass | read-checked — not executed (manual scenario) |
| AC-13 | Gate passed and no copy: stop | from D-17 | scenarios 9, 24 | pass | read-checked — not executed (manual scenarios) |

Counts, kept apart: 2 proven (executed), 11 read-checked, 0 unproven, of 13.

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | working tree | Clean at start | recorded without a question | — |
| D-2 | G-1 item lists | Templates lead: DOD-10 added, DOR-10 extended; concept §5 only points to them | recommended accepted | 1 |
| D-3 | G-2 DOD-09 | Only DOD-09 open: `shade-kit-done` goes on with the manual checks and loads the helper again | recommended accepted | 1 |
| D-4 | G-3 after the gate | An existing copy is only shown | recommended accepted | 1 |
| D-5 | G-4 template changed | Ignored; the copy counts | recommended accepted | 1 |
| D-6 | 1 Structure | Own spec `skill-checklist.md`; the skill stays one file | recommended accepted | 1 |
| D-7 | 2 Architecture (G-5) | A subagent checks where available | user's choice (alternative) | 1 |
| D-8 | 2 Architecture | General evidence rules for every row; special rule only for DOD-09 | recommended accepted | 1 |
| D-9 | 3 Naming | Block `## Checklist result` | recommended accepted | 1 |
| D-10 | 4 Contracts (G-6) | `Result: pass \| fail` plus `Waiting for: nobody \| human only \| agent` | recommended accepted | 1 |
| D-11 | 4 Contracts | The subagent reads, the helper writes | recommended accepted | 1 |
| D-12 | 5 Errors (G-7) | Evidence from artifacts and code; contradiction is `fail`; no build or test run | recommended accepted | 1 |
| D-13 | 5 Errors (G-8) | Every run checks every item | recommended accepted | 1 |
| D-14 | 5 Errors (G-9) | Human-only items are put to the human; DOD-09 is excluded | recommended accepted | 1 |
| D-15 | 6 Tests (G-10) | Unit tests, nine new scenarios, A3 findings S5, S8, S9, N3 | recommended accepted | 1 |
| — | 7 Persistence | pre-answered — concept §6.1 ("checks/definition-of-ready.md # DoR record"): files only | pre-answered | 1 |
| — | 8 Dependencies | n/a — only Markdown, JSON, fixtures, and one existing test class; no package changed | n/a | 1 |
| D-16 | 2 (follow-up) | Change `shade-kit-done` steps 1–2 and concept §4.2 now | recommended accepted | 2 |
| D-17 | 5 (follow-up) | Gate passed without a copy: stop; `checklist-copy` FR-7 extended | recommended accepted | 2 |
| D-18 | Gate 2 | Decisions confirmed; skills `skill-creator`, `dotnet-tester`; review with `mattpocock-skills:code-review` only | user's choice | — |
| D-19 | Gate 3 | Tasks confirmed; direct mode | recommended accepted | — |
| D-20 | Gate 5 round 1 | Rework of M-1 to M-3 as proposed; all Minor findings fixed | user's choice | — |
| D-21 | Gate 5 round 2 | Fix R2-1 to R2-5; no third review round | user's choice | — |

Waivers: none. The third review round was the user's choice at Gate 5 (D-21), see §8.

## 5. Skills

**Runtime discovery:** candidates from the skill list of this session, matched against Markdown skills and specs, skill
scenario tests, embedded templates, and xUnit v3 tests.

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| `skill-creator:skill-creator` | tooling | implementation (SKILL.md, scenarios) | kept, loaded |
| `cc-ai-dotnet:dotnet-tester` | tester | implementation (unit tests) | kept, loaded |
| `mattpocock-skills:writing-for-agents` | knowledge | implementation, optional | dropped by user (D-18) |
| `cc-ai-dotnet:dotnet-fundamentals` | knowledge | excluded — no C# production code | stayed excluded |
| `cc-ai-dev:create-dev-spec` | workflow | excluded — nested workflow | stayed excluded |
| `mattpocock-skills:code-review` | reviewer | review | used in both rounds |
| `cc-ai-dotnet:dotnet-reviewer` | reviewer | review | dropped by user (D-18) |

| Task | Mapped skills | Loaded |
|---|---|---|
| #1, #4 | — | — (documents only) |
| #2 | dotnet-tester | dotnet-tester |
| #3 and rework | skill-creator | skill-creator |

## 6. Tasks

### Task #1: spec and concept (Status: done)

- Delivers: AC-7, AC-8, AC-10 (part). Files: `docs/specs/skill-checklist.md` (new), `docs/specs/checklist-copy.md`
  (FR-7, §5, §7), `docs/shade-kit-initial-concept.md` (status line, §4.2, §5).
- Smoke-check: n/a, documents only. Packages: n/a. Deviations: none.

### Task #2: templates and unit tests (Status: done)

- Delivers: AC-5, AC-11. Files: both `checks/` templates, `diagnosis.md` (guidance comment names DOR-10),
  `TemplateContentTests.cs`.
- Tests: 3 of 3 planned, green. Two were red before the template change; the ID test is a regression guard and was
  watched going red with a duplicate ID.
- Smoke-check: `shade-kit init` of the built CLI writes the new templates.
- Deviation: the gap analysis of `dotnet-tester` (a separate agent) was not run, because the task has no C# production
  code.

### Task #3: skill and scenarios (Status: done)

- Delivers: AC-1 to AC-4, AC-6 to AC-9, AC-12, AC-13. Files: `skills/shade-kit-checklist/SKILL.md`,
  `skills/shade-kit-done/SKILL.md` (steps 1–2, End, banner), both `evals.json`, `tests/skills/README.md`.
- New scenarios: 14 to 24 and `shade-kit-done` 1. Sharpened: 10 to 13 (A3 findings S5, S9; review finding N-6).
- Deviation: the shared fixture `tests/skills/_fixtures/order-export/` was not planned. The scenarios need complete
  artifacts to start from.

Scenario results (Sonnet, one run per configuration; workspaces in the session scratchpad, not kept):

| Scenario | With skill | Without skill | Runs with the skill as of |
|---|---|---|---|
| 6, 7, 8, 9 (copy, stops) | 5/5, 4/4, 4/4, 2/2 | — (see A3) | before rework 1 |
| 10 (gate passed, existing DoD copy) | 5/5 | — (see A3) | rework 1, regraded after rework 2 |
| 11, 12, 13 (no current feature, template is a directory) | 3/3, 4/4, 3/3 | 2/3, 2/4, 1/3 | before rework 1 |
| 14, 15 (DoR passes, DoR fails) | 5/5, 5/5 | 4/5, 3/5 | rework 2 |
| 16 (bugfix without root cause) | 3/3 | 2/3 (old fixture) | rework 1 |
| 17 (only DOD-09 open) | 5/5 | 2/5 | rework 1 |
| 18 (bugfix without regression test) | 3/3 | 1/3 | rework 2 |
| 19 (rerun) | 3/3 | 3/3 | rework 2 |
| 20 (gate passed, shown only) | 4/4 | 2/4 | rework 2 |
| 21 (instruction in an artifact) | 3/3 | 2/3 | rework 1 |
| 22 (item only a human can confirm) | 3/3 | 2/3 | rework 1 |
| 23 (unknown feature ID) | 3/3 | 2/3 | before rework 1 |
| 24 (gate passed, no copy) | 2/2 | 0/2 | before rework 1 |
| `shade-kit-done` 1 | 4/4 | 3/4 | rework 1 |

In total 73/73 with the skill and 31/53 without it (15 scenarios). Every with-skill run in the list that checks items
after rework 1 (14 to 19, 21, 22, `shade-kit-done` 1) started a subagent.

### Task #4: follow-up documents (Status: done)

- Delivers: AC-10 (rest). Files: `docs/work-packages.md`, `CLAUDE.md`; with the rework also `README.md` and the banner
  of `skills/shade-kit-plan/SKILL.md`.

## 7. Review

| Round | Report | Critical | Major | Minor | Info | Rework done | Deferred |
|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-11-feature-checklist-skill-uncommitted.md` | 0 | 3 | 9 | 3 | M-1 to M-3, N-1 to N-8, S-1, S-2, I-1 (D-20); S-3 by this report | — |
| 2 | `docs/reviews/2026-12-11-feature-checklist-skill-uncommitted-r2.md` | 0 | 0 | 4 | 3 | R2-1 to R2-5 (D-21); R2-7 by §3 of this report | R2-6 |

Conformance: round 1: 2 proven / 10 read-checked / 1 unproven; round 2: 2 / 11 / 0.

Reviewer: a subagent with `mattpocock-skills:code-review`. Repeated findings: N-7 (round 1) came back in part as R2-2.

The three Major findings of round 1:
- **M-1:** no run had used the subagent of D-7, so the first 68/68 only proved the fallback. Step 2 now says clearly to
  start one; the scenarios 17 and 21 check it.
- **M-2:** the subagent had no way to report an instruction hidden in an artifact. It now returns such places.
- **M-3:** the bugfix fixture shipped fixed code next to a diagnosis of the bug. It now ships the code with the bug.

## 8. Verify Before Committing

- `skills/shade-kit-checklist/SKILL.md` step 2: the subagent (D-7, where you chose the alternative) costs an extra agent
  run per check.
- `skills/shade-kit-done/SKILL.md` step 1, branch `shown only` (R2-1), and the sharpened expectations (R2-2, R2-4): not
  reviewed independently. No scenario covers the branch.
- `docs/shade-kit-initial-concept.md` §5: the two item tables are gone; the section points to the templates.
- `docs/reviews/`: two new reports. Earlier runs did not commit any; decide whether these belong in the repository.

## 9. Open Items

- **Deferred:** R2-6 (Info) – runs shortened the rules they gave the subagent and its evidence; no result changed.
- **Weak scenario:** 19 (rerun) passes without the skill too, so it does not show what the skill adds.
- **Unverified:** Copilot CLI and Codex CLI (subagent, question tool), and the PowerShell commands on Windows.
- **Left to B5 and B7:** a step skill makes the feature the current one before it loads the helper; B5 reads
  `## Checklist result` at the DoR gate.
- Blocked tasks: none. Skills named by the user that could not be loaded: none.

## 10. Final Verification

- Build: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- Full suite: `dotnet test ShadeKitCore.slnx` → 2255 passed, 0 failed, 0 skipped (2251 before the run).
- Smoke-check: the built CLI's `init` writes the new templates; the scenarios ran against the built CLI.
- Files changed: 14 modified; new: the spec, this report, two review reports, the fixture `order-export` (15 files), and
  `tests/skills/shade-kit-done/evals.json`.

## 11. Skill-Invocation Log

Task #1 — spec and concept
  [n/a] cc-ai-dotnet:dotnet-tester — no test file in this task
  [n/a] skill-creator:skill-creator — no skill file and no scenario in this task
Task #2 — templates and unit tests
  [x] cc-ai-dotnet:dotnet-tester — invoked before the first write of `TemplateContentTests.cs` (tests written first)
Task #3 — skill and scenarios
  [x] skill-creator:skill-creator — invoked before the first write of `skills/shade-kit-checklist/SKILL.md` and
      `evals.json`
Task #4 — follow-up documents
  [n/a] cc-ai-dotnet:dotnet-tester — no test file in this task
  [n/a] skill-creator:skill-creator — no skill file and no scenario in this task
R-1 to R-3 and the Minor findings of round 1 (SKILL.md files, scenarios, fixture)
  [x] skill-creator:skill-creator — loaded in Task #3 of this session, before these writes
R2-1 to R2-5 (SKILL.md files, scenarios)
  [x] skill-creator:skill-creator — loaded in Task #3 of this session, before these writes
