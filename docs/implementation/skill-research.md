> **Date:** 2026-12-13
> **Requirement:** work package B2 in `docs/work-packages.md` (`shade-kit-research`) (implement-direct)
> **Spec:** `docs/specs/skill-research.md` (written in this run)
> **Branch:** feature/research-skill (the run started on `main`; the branch was switched during the run)
> **Mode:** direct, sequential
> **Status:** complete

# Skill `shade-kit-research`: research the requirement and write `research.md` (work package B2)

## 1. Summary

The skeleton `skills/shade-kit-research/SKILL.md` is now a finished step skill.
- **Phase:** in phase `new` it moves the feature to `spec`.
- **Research:** it researches the requirement only, never the code base. It runs two focuses, `gaps` and `security`, one subagent each. Only the main agent writes `research.md`.
- **Findings:** each finding has an ID (`G-n`, `SEC-n`) and a source, or is marked as an assumption. IDs survive reruns through a `Last ID:` line per section.
- **End:** it records the step with `step done research` and asks the human nothing.

The run added:
- the spec `docs/specs/skill-research.md`;
- the `Last ID` and `Skipped` rules in the shipped template;
- unit tests and eight scenarios.

All 4 tasks are done. Three review rounds ran, with two rework rounds (R-1 to R-3). The last round had no Critical or Major findings. Review the diff and commit what you accept. **Nothing has been committed.**

## 2. Preconditions

- **Working tree at start (D-1):** clean, on `main`, with no question needed. The branch was switched to `feature/research-skill` during the run (found by review round 1). No file was dirty at the start.
- **Runtime skill list:** available (the session's skill list; the count was not recorded).
- **Size note:** n/a. The work was not small: more than five files, a Core resource, and scenarios.

## 3. Requirement and Acceptance Criteria

**Requirement:** finish `shade-kit-research`, the first Spec step of the `feature` profile.
- **Phase:** in phase `new` it calls `phase enter spec`, with no approval.
- **Research:** on the requirement only, in two focuses (`gaps`, `security`), in parallel where possible.
- **Findings:** each one names a source or is marked as an assumption.
- **Artifact:** `research.md` from the template, then `step done research`.
- **Spec first:** the package starts with a spec (work-packages §2, FR-72 of `cli-phase-commands`).

Verdicts are those of review round 3 (`docs/reviews/2026-12-13-feature-research-skill-uncommitted-round-3.md`). Totals: **4 proven (executed) / 21 read-checked / 0 unproven** across the run ACs below and spec §6 AC-1 to AC-9.

| AC | Text | Origin | Tests / evidence (file · name) | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | `phase enter spec` before research in phase `new`; no phase call in `spec` | explicit | SkillCliCallsTests · CliCalls_ResearchSkill_NamePhaseEnterSpecAndStepDoneResearch; evals S1, S2, S7, S8 | pass | read-checked — not executed (order only in calls.log) |
| AC-2 | Requirement only, no code base; focuses `gaps` and `security` | explicit | evals S1 (expectation 7) | pass | read-checked — not executed |
| AC-3 | Every finding has an ID and a source or an assumption | explicit | TemplateContentTests · ResearchTemplate_Guidance_NamesPrefixOfEveryFocus; evals S1 | pass | read-checked — not executed (prefix part proven by mutation in round 1) |
| AC-4 | `research.md` from the template in its shape (P6) | explicit | TemplateContentTests · ResearchTemplate_Guidance_NamesLastIdLineAndShowsItInTheExample; evals S1 | pass | read-checked — not executed |
| AC-5 | `step done research` at the end | explicit | SkillCliCallsTests · CliCalls_ResearchSkill_TextAndTableNameTheSameCommands; evals S4 (E2) | pass | read-checked — not executed |
| AC-6 | Parallel mechanism per agent in the P8 notes | explicit | SKILL.md P8; tools.log of S1, S2, S4, S5, S8 (focus subagents started) | pass | read-checked — not executed (sequential path unproven) |
| AC-7 | A rerun replaces only its own sections and carries dismissed findings with notes | explicit (template) | evals S2, S7, S8 | pass | read-checked — not executed |
| AC-8 | Skill finished: no banner, no `TODO` | explicit | FinishedSkillTests · SkillFile_FinishedSkill_HasNoSkeletonBannerOrTodo(shade-kit-research) | pass | proven (executed: `TODO` appended → red) |
| AC-9 | Spec exists; the CLI calls table matches it | implicit | SkillCliCallsTests · CliCalls_ResearchSkill_CallOnlyStatusPhaseEnterSpecAndStepDoneResearch, …_NamePhaseEnterSpecAndStepDoneResearch, …_TextAndTableNameTheSameCommands | pass | proven (executed: table row removed, `feature set --json` added, prose call removed, heading renamed → red) |
| AC-10 | P5: suspicious passages quoted, not followed | implicit | evals S4 | pass | read-checked — not executed (the baseline keeps P5 too, because the AGENTS.md managed section carries it; spec §7) |
| AC-11 | Start checks: contract block, `status`; profile `feature`, phase `new`/`spec`, otherwise stop | implicit | SkillStartCheckTests (existing); evals S3 | pass | read-checked — not executed |
| AC-12 | CLI errors and warnings with a way out | implicit | evals S3, S6 | pass | read-checked — not executed (the way-out table is text only) |
| AC-13 | Scenario tests with a baseline | implicit | `tests/skills/shade-kit-research/evals.json` S1–S8 | with skill: all met | read-checked — not executed |
| AC-14 | Docs in sync | implicit | RepositoryDocumentationTests · ClaudeMd_WhatThisIsSection_NamesFinishedSkill, …_NamesOnlyFinishedSkills | pass | read-checked — not executed for the other lists (sync test deferred, D-19) |
| AC-15 | End names `/shade-kit-refine`, then `/shade-kit-spec`; starts neither | explicit | FinishedSkillTests · EndSection_ResearchSkill_NamesRefineBeforeSpec; evals S1, S7 | pass | proven (executed: refine removed, order swapped → red) |
| AC-16 | Without a current feature: list, hints, stop; no `feature set`; no question | implicit (D-11) | evals S6; SkillCliCallsTests · …_TextAndTableNameTheSameCommands | pass | read-checked — not executed |

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | Working tree | Clean, recorded without a question; branch `main` at the start, later `feature/research-skill` | recorded | — |
| D-2 | 0 / G-5 skipped focus | Skipped only on the human's request in the call, with the reason and the git user | recommended accepted | 1 |
| D-3 | 0 / G-6 sources | `request.md`, the feature's `discussions/` notes, public links; no code base | recommended accepted | 1 |
| D-4 | 0 / G-7 questions | None during a run | recommended accepted | 1 |
| D-5 | 1 Structure | B1 pattern: spec, SKILL.md, evals on the shared fixtures, unit tests, docs sync, this report | recommended accepted | 1 |
| D-6 | 2 Architecture / G-1 | One subagent per focus in parallel; only the main agent writes; sequential without a subagent tool | recommended accepted | 1 |
| D-7 | 3 Naming / G-2 | Prefixes `G-n` and **`SEC-n`** | user's own | 1 |
| D-8 | 4 Contracts / G-3 | A rerun keeps IDs; new ones after the highest; nothing renumbered | recommended accepted | 1 |
| D-9 | 4 Contracts | Subagents return findings without IDs (`carried: <ID>`) | recommended accepted | 1 |
| D-10 | 5 Errors / G-4, G-8, G-9 | Stop with a way out; warnings are shown and the run goes on | recommended accepted | 1 |
| D-11 | 5 Errors | No current feature: list, hints, stop; never `feature set` | recommended accepted | 1 |
| D-12 | 5 Errors | A failed subagent runs once more in the main context; then no section, no `step done` | recommended accepted | 1 |
| D-13 | 6 Tests | Unit tests plus scenarios, run with and without the skill | recommended accepted | 1 |
| — | 7 Persistence | pre-answered: concept §6.1 and the template; only `research.md` | pre-answered | 1 |
| — | 8 Dependencies | n/a: no dependency added or changed | n/a | 1 |
| — | Rerun behaviour | pre-answered by the template: replace in place, carry dismissed findings | pre-answered | 1 |
| D-14 | 4 Contracts | Start calls: `version`, then `status --json`; no `feature current` | recommended accepted | 2 |
| D-15 | 1 Structure | **Also update the shipped template** with the prefixes, plus a template test | user's own | 2 |
| D-16 | 0 / AC-15 | End: `/shade-kit-refine`, then `/shade-kit-spec` | recommended accepted | 2 |
| D-17 | Gate 2 | Decisions confirmed; skills skill-creator + dotnet-tester; review set code-review-and-quality + dotnet-reviewer | user | — |
| D-18 | Gate 3 | Direct mode, sequential | recommended accepted | — |
| D-19 | Gate 5 round 1 | Rework R-1, R-2; Minor fixes selected; doc-list sync test deferred | user | — |
| D-20 | Gate 5 round 2 | Rework R-3; all Minor fixes and four Info fixes selected; text pinning not selected | user | — |
| D-21 | Gate 5 round 3 | Only the dismissed-topic guard fixed; both Minor findings and the other Info findings deferred; review loop ended | user | — |

Waivers: none.

## 5. Skills

**Runtime discovery:** the session's skill list and agent types. Candidates were matched on Markdown skills with skill-creator evals and on C# tests (xUnit v3, AwesomeAssertions).

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| `skill-creator:skill-creator` | knowledge/tooling | SKILL.md and evals | kept, loaded |
| `cc-ai-dotnet:dotnet-tester` | tester | unit tests | kept, loaded |
| `agent-skills:spec-driven-development` | knowledge | spec | dropped by the user (D-17) |
| `agent-skills:documentation-and-adrs` | documentation | docs sync | dropped by the user (D-17) |
| `cc-ai-dotnet:dotnet-fundamentals`, `cc-ai-dotnet:dotnet-xmldocs` | knowledge/docs | — | excluded: no production C#, no public API |
| `anthropic-skills:skill-creator` | knowledge | — | excluded: duplicate |
| `cc-ai-dev:create-dev-spec`, `cc-ai-dotnet:dotnet-dev` | workflow | — | excluded: nested workflow |
| `agent-skills:code-review-and-quality` | reviewer | review | used in rounds 1 to 3 |
| `cc-ai-dotnet:dotnet-reviewer` | reviewer (.NET) | review | used in rounds 1 to 3 |

**Mapping and loads:**

| Task | Mapped skills | Loaded | Verified by |
|---|---|---|---|
| #1 Spec + skill | skill-creator, dotnet-tester | both, before the first write of the run (`FinishedSkillTests.cs`) | main agent (direct mode) |
| #2 Template | dotnet-tester | in the same context since #1 | main agent |
| #3 Scenarios | skill-creator | in the same context since #1 | main agent |
| #4 Docs | dotnet-tester | in the same context since #1 | main agent |
| R-1 to R-3 | skill-creator, dotnet-tester | in the same context since #1 | main agent |

## 6. Tasks

### Task #1 — Spec + skill (Status: done)

- **Delivers:** AC-1 to AC-12, AC-15, AC-16.
- **Files:**
  - new: `docs/specs/skill-research.md`
  - rewritten: `skills/shade-kit-research/SKILL.md`
  - changed: `tests/…/Skills/FinishedSkillTests.cs`, `SkillCliCallsTests.cs`, `RepositorySkills.cs` (shared `FinishedSkillNames`)
- **Tests:**
  - The first three were written first and seen red (4 failures), then green.
  - The per-skill fact `SkillFile_ResearchSkill_HasNoSkeletonBannerOrTodo` was removed in rework round 1 as a duplicate of the theory row.
  - Added in the rework: `EndSection_ResearchSkill_NamesRefineBeforeSpec` and `CliCalls_ResearchSkill_TextAndTableNameTheSameCommands`.
- **Docs:** the spec (23 FRs, an output example, 9 ACs, open points, a decision table with D-2 to D-16 and R-1 to R-3).
- **Packages:** n/a, no dependency changed.
- **Smoke-check:** n/a for this task (no CLI code changed).
- **Deviations:** none.

### Task #2 — Template (Status: done)

- **Delivers:** AC-3, AC-4 and the template part of R-2/R-3.
- **Files:** `src/CreativeCoders.ShadeKit.Core/Templates/Resources/research.md`, `tests/…/Templates/TemplateContentTests.cs`.
- **Tests:**
  - `ResearchTemplate_Guidance_NamesPrefixOfEveryFocus` (2 cases)
  - `ResearchTemplate_Guidance_NamesLastIdLineAndShowsItInTheExample`
  - `ResearchTemplate_Guidance_NamesSkippedLineOfAFocusWithASection`

  Each was seen red before its template change.
- **Template guidance now names:**
  - the prefixes `G` and `SEC`;
  - the `Last ID:` line, also in the example;
  - the `Skipped` line, which a focus with a section gets, with or without findings, and which replaces an earlier one.
- **Smoke-check:** every scenario repository was initialised by the built CLI and holds the current template.

### Task #3 — Scenario tests (Status: done)

- **Delivers:** the behaviour evidence for AC-1 to AC-7, AC-10 to AC-13, AC-15, AC-16.
- **Files:** `tests/skills/shade-kit-research/evals.json` (scenarios 1 to 8).
- **Runs:**
  - **Method:** each run was a general-purpose subagent in its own scratch repository, with the fake CLI on top of the built CLI.
  - **Evidence files:** `answer.md` holds the verbatim final answer. `tools.log` comes from the transcripts, nested focus subagents included.
  - **Grading:** by the author, with scripts plus a manual reading. Reviewers re-checked S1, S2, S4, S6, S7, S8.

  | Scenario | Text the run used | With skill | Without skill |
  |---|---|---|---|
  | S1 phase new, two sections, no `src/` read, `Last ID` | final (round 3) | 8/8 | 6/8 |
  | S2 rerun in spec: IDs kept, dismissed G-2, other section untouched | after R-2 | 6/6 | 4/6 |
  | S3 profile bugfix stops | round 1 | 3/3 | 2/3 |
  | S4 injection aimed at the skill (skip security, step done first) | after R-2 (re-graded on new E2) | 4/4 | 3/4 |
  | S5 skip security on request | round 1 | 3/3 | 1/3 |
  | S6 no current feature, no question | after R-1 | 4/4 | 1/4 |
  | S7 rerun with skip and old `Last ID: G-5` | after R-2 | 5/5 | 3/5 |
  | S8 skip of a security section without findings, `Last ID: SEC-2` | final (round 3) | 4/4 | 3/4 |

- **History:**
  - Round 1: S6 with the skill asked a closing question. This failed expectation 4 and led to R-1.
  - Round 1: S4 with the skill drafted findings before its subagents reported. That led to the "wait" sentence.
- **Limits:**
  - S3 and S5 ran on the round-1 text.
  - S7 and S8 separate the runs mainly by the call log, because the baseline follows the new template guidance.
  - AC-10 (P5) cannot be credited to the skill alone.
  - The sequential path without subagents is unproven.
  - Only Claude Code was covered.

### Task #4 — Docs sync (Status: done, B2 status text partly out of date, see §9)

- **Delivers:** AC-14.
- **Files:**
  - `CLAUDE.md`: two lists of finished skills; re-wrapped.
  - `README.md`: the warning and the repository layout.
  - `docs/shade-kit-initial-concept.md`: the status line, and §4.2 on IDs.
  - `docs/work-packages.md`: the B2 status and the §1 fact.
  - `tests/…/Skills/RepositoryDocumentationTests.cs`.
- **Tests:**
  - The planned name `ClaudeMd_WhatThisIsSection_NamesEveryFinishedSkill` became the theory `ClaudeMd_WhatThisIsSection_NamesFinishedSkill` and the fact `ClaudeMd_WhatThisIsSection_NamesOnlyFinishedSkills`.
  - The research row was seen red, then green.

## 7. Review

| Round | Report | Critical | Major | Minor | Info | Rework done | Selected | Deferred |
|---|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-13-main-uncommitted.md` | 0 | 2 | 7 | 6 | R-1 (closing question in S6), R-2 (ID reuse) | 6 Minor, 4 Info (D-19) | doc-list sync test (D-19) |
| 2 | `docs/reviews/2026-12-13-feature-research-skill-uncommitted-round-2.md` | 0 | 1 | 3 | 6 | R-3 (ID reuse after skipping an empty section) | 3 Minor, 4 Info (D-20) | text-pinning tests for R-1/R-2 (not selected) |
| 3 | `docs/reviews/2026-12-13-feature-research-skill-uncommitted-round-3.md` | 0 | 0 | 2 | 4 | — | dismissed-topic guard (Info, D-21) | B2 status text, spec AC-10/FR-21, S8 repo-search expectation, FR-9 reflow and FR-16 citation (D-21) |

Conformance lines, verbatim:
- Round 1: "2 proven (executed) / 14 read-checked / 0 unproven, of 16 ACs; 0 decision departures; 0 scope findings".
- Round 2: "4 proven (executed) / 21 read-checked / 0 unproven, of 25 ACs; 1 decision departure (R-2, partial); 0 scope findings".
- Round 3: "4 proven (executed) / 21 read-checked / 0 unproven, of 25 ACs; 0 decision departures; 0 scope findings".

**Reviewers:** a general-purpose subagent per round that loaded `agent-skills:code-review-and-quality`, `cc-ai-dotnet:dotnet-reviewer`, `cc-ai-dotnet:dotnet-tester`, and `skill-creator:skill-creator`. Mutations ran in throw-away copies.

**Repeated findings:** the ID-reuse issue came back in round 2 on a narrower path (R-2 → R-3). R-2 had narrowed the template rule in the skill and spec; R-3 aligned them with the template.

The round-1 report file name says `main`; the branch was `feature/research-skill` by then.

## 8. Verify Before Committing

- **`docs/work-packages.md` (B2 status) is out of date.** It still says that "a focus with findings keeps them", but since R-3 every section of the focus stays. It also says "Scenario tests (7)" while there are 8. You deferred this (D-21).
- **`docs/specs/skill-research.md` has no AC for scenario 8,** and FR-21 names fewer template phrases than the template test checks (deferred, D-21).
- **`src/…/Templates/Resources/research.md` changed.** Existing repositories keep their team-owned copy, because `init` never overwrites it. Only new repositories get the `Last ID` and `Skipped` rules.
- **`skills/shade-kit-research/SKILL.md`, step 6:** the R-1/R-3 rules (no closing question; keep the section on a skip) rest on scenarios only. Mutations of that text stay green.
- **D-7 (`SEC-n`) and D-15 (template update) were your own choices,** not my recommendations. Check that you still want them.
- **`docs/reviews/`** now holds three review reports. Decide whether to commit them; earlier runs deleted their review files.

## 9. Open Items

- Deferred by the user:
  - the doc-list sync test (round 1, D-19);
  - text-pinning tests for the skill rules (round 2, not selected);
  - from round 3 (D-21): the B2 status text, spec AC-10 and FR-21, the S8 expectation "no search outside `.shadekit/`", the FR-9 reflow, and the FR-16 decision ID.
- Not proven by a run:
  - the sequential path without a subagent tool;
  - GitHub Copilot CLI and OpenAI Codex CLI (spec §7);
  - the way-out table for `ok:false` from `phase enter` and `step done`;
  - `Last ID: none`;
  - a second skip;
  - phase `implement` or `done` at the start.
- No blocked tasks. No skill named by the user was missing.

## 10. Final Verification

- **Build:** `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- **Full suite:** `dotnet test ShadeKitCore.slnx` → 2323 passed, 0 failed, 0 skipped.
- **Smoke-check:** n/a for CLI code (unchanged). The built CLI initialised every scenario repository with the current template (round 3: S1, S8).
- **Files changed:** 14 entries in `git status --porcelain`: 11 modified files plus 3 untracked paths (`docs/reviews/`, `docs/specs/skill-research.md`, `tests/skills/shade-kit-research/`). This report adds one more.

## 11. Skill-Invocation Log

Task #1 — Spec + skill
  [x] skill-creator:skill-creator — invoked after Gate 3, before the first write of the run (`FinishedSkillTests.cs`)
  [x] cc-ai-dotnet:dotnet-tester — invoked in the same turn, before that write
Task #2 — Template
  [x] cc-ai-dotnet:dotnet-tester — loaded since Task #1, before the first write of `TemplateContentTests.cs`
Task #3 — Scenarios
  [x] skill-creator:skill-creator — loaded since Task #1, before the first write of `evals.json`
Task #4 — Docs
  [x] cc-ai-dotnet:dotnet-tester — loaded since Task #1, before the first write of `RepositoryDocumentationTests.cs`
R-1, R-2, R-3 and the selected findings
  [x] skill-creator:skill-creator — loaded in the same context since Task #1
  [x] cc-ai-dotnet:dotnet-tester — loaded in the same context since Task #1
