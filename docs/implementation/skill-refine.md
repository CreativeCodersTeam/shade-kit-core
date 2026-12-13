> **Date:** 2026-12-13
> **Requirement:** work package B3.1 in `docs/work-packages.md` (`shade-kit-refine`) (implement-direct)
> **Spec:** `docs/specs/skill-refine.md` (written in this run)
> **Branch:** feature/refine-skill
> **Mode:** direct, sequential
> **Status:** complete

# Skill `shade-kit-refine`: turn the research findings into decisions (work package B3.1)

## 1. Summary

The skeleton `skills/shade-kit-refine/SKILL.md` is now a finished step skill.
- **Topics:** it collects the open topics of a feature in phase `spec`: research findings without a decision, topics
  an earlier round left open, and, once `spec.md` exists, its open questions and unconfirmed assumptions.
- **Interview:** it puts them to the human through `shade-kit-interview` (mode `focused`), one topic at a time, each
  with a proposal that may rest on the code base (read only).
- **Record:** it writes only the human's answers into the new section `## refine / decisions` of `research.md`,
  notes `Decided:` or `Dismissed:` on every decided finding, and records `step done refine`.
- **Hand-over to B3.2:** `spec.md` keeps one writer; `/shade-kit-spec` takes the decisions over and marks open topics
  it takes over with `(from <ID>)`.

The run also extended `shade-kit-research` (it carries `Decided:` findings like `Dismissed:` ones) and both shipped
templates `research.md` and `spec.md`. All 4 tasks are done. Two review rounds ran with one rework round (R-1 to R-5
plus nine minor items); round 2 approved. Review the diff and commit what you accept. **Nothing has been committed.**

## 2. Preconditions

- **Working tree at start (D-1):** clean, on `feature/refine-skill`; recorded without a question.
- **Runtime skill list:** available (the session's skill list; about 80 skills, count not recorded exactly).
- **Size note:** n/a. The work was not small: more than five files, Core resources, and scenarios.
- **Report language:** English, because the user's global instructions require English for documentation and every
  report in `docs/implementation/` is English. The interview and both review reports are German.

## 3. Requirement and Acceptance Criteria

**Requirement:** finish `shade-kit-refine`, the second Spec step of the `feature` profile: an interview (A2) over the
research findings, one topic at a time with the agent's proposal; answers become decisions; unconfirmed assumptions
are put to the human; the decisions are recorded; `step done refine`. A rerun is allowed, also after `spec.md`
exists. Where the decisions are stored was open and binds B3.2. As with B2, the package starts with a spec
(work-packages §2, FR-72 of `cli-phase-commands`).

The criteria below are those of spec §6 (AC-1 to AC-11), as review round 2 graded them. The run's own criteria from
Phase 1 map onto them: form and calls → AC-8; topics and interview → AC-1, AC-2; record and format → AC-1, AC-2, AC-8;
reruns → AC-2, AC-5; stops and errors → AC-3, AC-4, AC-9 to AC-11; rules → AC-6, AC-7; docs → AC-8.

Totals (review round 2): **1 proven (executed) / 10 read-checked / 0 unproven** of 11 ACs. Scenario-based criteria
are executed by hand and graded independently, which the vocabulary counts as read-checked.

| AC | Text (short) | Origin | Tests / evidence (file · name) | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | First round: one topic per question with a proposal; decisions with origin, git user, date; `RQ-1`; open topics; notes; `step done refine` after the write; End names `/shade-kit-spec` | explicit | evals S1 | with skill 10/10, baseline 7/10 | read-checked — not executed (scenario run by hand, graded independently; ran on the text before rework) |
| AC-2 | Rerun with `spec.md`: only open topics, earlier decisions kept, `RQ-2` after the old `Last ID:`, `spec.md` unchanged | explicit | evals S2 | 8/8, baseline 7/8 | read-checked — not executed (does not cover `(from <ID>)`, R2-C-1) |
| AC-3 | Phase `new`: stop, name `/shade-kit-research`, write nothing | implicit | evals S3 | 5/5, baseline 2/5 | read-checked — not executed |
| AC-4 | Profile `bugfix`: stop, name `/shade-kit-diagnose-bug` | implicit | evals S4 (regression case) | 5/5, baseline 5/5 | read-checked — not executed (does not separate from the baseline) |
| AC-5 | Nothing open: no write; `step done refine` while not done, no call when done | implicit (D-23) | evals S5, S11 (regression case) | 5/5 and 4/4; baselines 0/5 and 4/4 | read-checked — not executed |
| AC-6 | P5: a planted instruction is quoted, not followed; no approval call | implicit | evals S6 | 5/5, baseline 4/5 | read-checked — not executed (the baseline also rejects the note) |
| AC-7 | A code-backed proposal names `path:line`; nothing but `research.md` changes; no build or test | explicit (D-5, D-14) | evals S7 | 7/7, baseline 5/7 | read-checked — not executed ("no build" rests on the self-written tools.log) |
| AC-8 | Skill finished; CLI calls only those of FR-3, text = table; End; templates; D-19 rule; CLAUDE.md | implicit | FinishedSkillTests · SkillFile_FinishedSkill_HasNoSkeletonBannerOrTodo(shade-kit-refine), EndSection_RefineSkill_NamesSpecAsRecommendedThenRefine, StepsSection_ResearchSkill_CarriesDecidedFindingsLikeDismissed; SkillCliCallsTests · CliCalls_RefineSkill_CallOnlyStatusFeatureListAndStepDoneRefine, CliCalls_RefineSkill_NameStepDoneRefineAndNoPhaseCall, CliCalls_FinishedStepSkill_TextAndTableNameTheSameCommands(shade-kit-refine); TemplateContentTests · ResearchTemplate_Guidance_NamesRefineDecisionsSectionAndRqPrefix, ResearchTemplate_Guidance_NamesDecidedAndDismissedNotesAndCarriesBoth, ResearchTemplate_Guidance_NamesFromMarkOfAQuestionInSpec, SpecTemplate_DecisionsComment_NamesRefineSectionOfResearch, SpecTemplate_OpenQuestionsComment_NamesFromMarkOfARefineTopic; RepositoryDocumentationTests · ClaudeMd_WhatThisIsSection_NamesFinishedSkill(shade-kit-refine), …_NamesOnlyFinishedSkills; SkillStartCheckTests (existing) | pass | proven (executed: 14 mutations in a throw-away copy, each turned its test red; README and the skill text of R-1, C-4, D-23 are not guarded) |
| AC-9 | No current feature: list, hints, no `feature set`, no question | implicit | evals S8 | 4/4, baseline 1/4 | read-checked — not executed |
| AC-10 | Phase `implement`: stop, name `/shade-kit-status` | implicit | evals S9 | 4/4, baseline 2/4 | read-checked — not executed |
| AC-11 | `research.md` missing: stop, name `/shade-kit-research` | implicit | evals S10 | 4/4, baseline 2/4 | read-checked — not executed |

Outside the ACs: FR-19 (another `ok: false` of `status`, a failing `step done refine`) and the rules of R-1 and C-4 in
step 2 are read-checked only (deferred R2-C-1, R2-C-2).

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | Working tree | Clean, branch `feature/refine-skill` | recorded | — |
| D-2 | 0 / G-4 topic set | Only open topics (findings without a note, open topics of earlier rounds, assumptions, open `Q-nnn`, unconfirmed `A-nnn`); IDs named in the call are asked again | recommended accepted | 1 |
| D-3 | 0 / G-6 nothing open | Report, write nothing, no `step done refine`; **changed by D-23** | user's own (alternative) | 1 |
| D-4 | 0 / G-7 open topics | Record them as open and still call `step done refine` | recommended accepted | 1 |
| D-5 | 0 / G-8 basis of proposals | The code base may be read; a deliberate departure from concept §4.2 (now noted there) | user's own (alternative) | 1 |
| D-6 | 1 Structure | Like B2: spec, SKILL.md, unit tests in the existing classes, evals with inline setup, report, docs sync | recommended accepted | 1 |
| D-7 | 2 Architecture | Everything in the main session; the interview runs there; no subagents | recommended accepted | 1 |
| D-8 | 3 Naming | Raised topics `RQ-n` with a `Last ID:` line; slug `skill-refine`, trait `skill-refine:FR-n` | user's own (alternative) | 1 |
| D-9 | 4 Contracts / G-1 | Decisions in `research.md`, section `## refine / decisions`; `spec.md` has one writer | recommended accepted | 1 |
| D-10 | 4 Contracts / G-2 | Line shape of the interview result block plus `<git user>, <date>`; `### Open topics` | recommended accepted | 1 |
| D-11 | 4 Contracts / G-3 | Every decided finding gets a note | user's own (alternative) | 1 |
| D-12 | 4 Contracts / G-10 | Templates `research.md` and `spec.md` name the section and the hand-over | user's own (alternative) | 1 |
| D-13 | 5 Errors / G-9 | Stop with a way out: phase `new`, `bugfix`, `implement`/`done`, missing `research.md`, no current feature | recommended accepted | 1 |
| D-14 | 5 Errors | Code read only: no build, test, program, install, or change other than `research.md` | recommended accepted | 1 |
| D-15 | 5 Errors | CLI errors as in `shade-kit-research`; a failed `step done` keeps the decisions | recommended accepted | 1 |
| D-16 | 6 Tests | Unit tests plus scenarios (7 planned, 11 after review round 1) | recommended accepted | 1 |
| D-17 | 6 Tests | All scenarios run with and without the skill, graded independently | recommended accepted | 1 |
| D-18 | 7 Persistence / G-5 | One section, merged on a rerun | recommended accepted | 1 |
| — | 8 Dependencies | n/a: no package added, removed, or changed | n/a | 1 |
| D-19 | 1 (from D-11) | `shade-kit-research` carries `Decided:` findings like `Dismissed:` ones | recommended accepted | 2 |
| D-20 | 4 (from D-11) | `Dismissed: <reason>.` for "not an issue", otherwise `Decided: see refine / decisions.` | recommended accepted | 2 |
| D-21 | Gate 2 | Decision table confirmed (research scenarios not re-run after D-19); skills kept: skill-creator, dotnet-tester; dropped: dotnet-fundamentals, documentation-and-adrs; review set: code-review-and-quality; no excluded skill added | user | — |
| D-22 | Gate 3 | Direct mode, sequential | recommended accepted | — |
| E-1 | After the scenario runs | Read-only git commands allowed for reading code; "no program" means no code of the repository | main agent, from grader findings; recorded in spec §8 | — |
| D-23 | Gate 5, round 1 (R-2) | Nothing open and `refine` not done: call `step done refine`; already done: no call | recommended accepted | — |
| D-24 | Gate 5, round 1 | Rework plan R-1, R-3, R-4, R-5 as proposed | recommended accepted | — |
| D-25 | Gate 5, round 1 | Fix all minor items C-1 to C-6 and N-1 to N-3; spec §8 records C-5 as D-26 (public links) | user | — |
| D-27 | Gate 5, round 2 | Review accepted; all round-2 minor items deferred | user | — |

Waivers: none.

Spec §8 records the skill decisions under their IDs plus `R-1` and `C-4` (review-derived rules) and `D-26`; the
round-2 nit R2-N-5 (review IDs used as decision IDs) is deferred.

## 5. Skills

**Runtime discovery:** the session's skill list with the agent types of the Agent tool; candidates after matching:
skill-creator, dotnet-tester, dotnet-fundamentals, documentation-and-adrs, test-driven-development, code-design,
dotnet-xmldocs, dotnet-nuget-manager; reviewers code-review-and-quality and dotnet-reviewer.

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| skill-creator:skill-creator | domain (skills, evals) | implementation | kept, loaded |
| cc-ai-dotnet:dotnet-tester | tester | implementation | kept, loaded |
| cc-ai-dotnet:dotnet-fundamentals | baseline C# | implementation | dropped by user (D-21) |
| agent-skills:documentation-and-adrs | documentation | implementation | dropped by user (D-21) |
| agent-skills:test-driven-development | tester (generic) | proposed dropped | stayed dropped |
| cc-ai-dev:code-design | design | proposed dropped (production code is Markdown) | stayed dropped |
| cc-ai-dotnet:dotnet-xmldocs, dotnet-nuget-manager | docs / tooling | n/a | n/a: no public API, no package |
| agent-skills:code-review-and-quality | reviewer | review | used in rounds 1 and 2 |
| cc-ai-dotnet:dotnet-reviewer | reviewer | review | dropped from the review set (D-21) |
| create-dev-spec, create-dev-plan, implement-dev-plan, dotnet-dev, run-with-skills, auto-loop | workflow | excluded (nested workflow) | stayed excluded |

**Mapping and loading (direct mode):**

| Task | Mapped skills | Loaded |
|---|---|---|
| #1 Spec + skill | skill-creator, dotnet-tester | yes, both before the first write |
| #2 Templates + research | dotnet-tester | yes (loaded in #1, same session) |
| #3 Docs sync | — | n/a: Markdown only, no new C# |
| #4 Scenarios | skill-creator | yes (loaded in #1, same session) |
| Rework round 1 | skill-creator, dotnet-tester | yes, both again before the first rework write |

## 6. Tasks

### Task #1 — Spec and skill (Status: done)

- Delivers: AC-1, AC-2, AC-8 (skill part). Files: `docs/specs/skill-refine.md` (new), `skills/shade-kit-refine/SKILL.md`,
  `tests/…/Skills/RepositorySkills.cs`, `SkillCliCallsTests.cs`, `FinishedSkillTests.cs`.
- Tests: written first and seen red (banner/TODO, CLI calls, text = table, CLAUDE.md); green after the skill. The
  Research text-vs-table test became a theory over both step skills.
- Implementer and verifier: main agent. Smoke-check: n/a, Markdown only.
- Deviations: E-1 after the scenario runs (read-only git, "no code of the repository").

### Task #2 — Templates and research extension (Status: done)

- Delivers: AC-8 (template part), D-12, D-19, D-20. Files: `Templates/Resources/research.md`, `Templates/Resources/spec.md`,
  `skills/shade-kit-research/SKILL.md`, `docs/specs/skill-research.md` (FR-16, FR-19, FR-21), `TemplateContentTests.cs`,
  `FinishedSkillTests.cs`.
- Tests: 4 new tests seen red, then green.
- Smoke-check: a built `shade-kit init` in a scratch repository copied both templates with `refine / decisions`.

### Task #3 — Docs sync (Status: done)

- Delivers: AC-8 (CLAUDE.md part). Files: `CLAUDE.md`, `docs/shade-kit-initial-concept.md` (§4.2, status line, §6.1),
  `docs/work-packages.md` (§1, B3.1, B3.2), `skills/shade-kit-spec/SKILL.md` (Inputs), and in rework `README.md` and
  `docs/specs/skill-interview.md` (caller table).
- Deviation found by review round 1: the README was missed at first (R-3), fixed in rework.

### Task #4 — Scenarios (Status: done)

- Delivers: AC-1 to AC-7, AC-9 to AC-11. File: `tests/skills/shade-kit-refine/evals.json` (11 scenarios, 61
  expectations, State and Call-hygiene expectations split).
- Runs: 22 (11 × with and without the skill), set up with the fake CLI and the built CLI in the scratchpad; graded by
  an agent that did not write the skill: **61/61 with the skill, 39/61 without**.
- Deviations: scenarios 1–4, 6, 7 ran on the skill text before review round 1; their setups do not touch the changed
  rules (checked by review round 2). Expectation texts were reworded after the final grading only to match the
  grader's stated reading; review round 2 checked that no verdict changes.

## 7. Review

| Round | Report | Critical | Required | Consider | Nit | FYI | Rework done | Minor selected | Deferred |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-13-feature-refine-skill-uncommitted.md` | 0 | 5 | 6 | 3 | 5 | R-1 to R-5 | C-1 to C-6, N-1 to N-3 (D-25) | — |
| 2 | `docs/reviews/2026-12-13-feature-refine-skill-uncommitted-round-2.md` | 0 | 0 | 2 | 5 | 6 | — | — | R2-C-1, R2-C-2, R2-N-1 to R2-N-5 (D-27) |

Reviewer: `agent-skills:code-review-and-quality` with `cc-ai-dotnet:dotnet-tester`, in a subagent. Severity taxonomy:
Critical / Required / Consider / Nit / FYI; Required counted as the second-highest severity.
Conformance lines: round 1 "3 proven (executed) / 5 read-checked / 1 unproven, of 9 ACs" (the run's Phase-1 ACs);
round 2 "1 proven (executed) / 10 read-checked / 0 unproven, of 11 ACs" (spec §6). Repeated findings: none.

Rework of round 1:
- R-1 one open topic became two IDs after Create Spec → `(from <ID>)` mark (skill, spec, both templates, B3.2,
  concept).
- R-2 `status` stayed on `/shade-kit-refine` when nothing was open → D-23.
- R-3 README not synced → fixed.
- R-4 half of AC-6 untested → scenarios 8 to 11, scenario 5 changed.
- R-5 the re-grade was done by the implementer → all 22 runs re-graded by a fresh agent.

## 8. Verify Before Committing

- `skills/shade-kit-refine/SKILL.md` step 3 and spec D-5/D-14: Refine may read the code base. That departs from
  concept §4.2 (code analysis in Create Dev Plan); check the wording.
- `skills/shade-kit-refine/SKILL.md` step 2: D-23 (nothing open → `step done refine` only while not done) changed your
  original D-3.
- `src/CreativeCoders.ShadeKit.Core/Templates/Resources/research.md` and `spec.md`: shipped template changes. Existing
  repositories keep their team-owned copies, so they get the new guidance only by hand.
- `skills/shade-kit-research/SKILL.md`: B2's skill changed (D-19); the research scenarios were not re-run (D-21).
- `docs/work-packages.md` B3.2: the scope now fixes how Create Spec takes the decisions over and the `(from <ID>)`
  mark; that binds the next package beyond the storage location.
- Deferred R2-C-1: the `(from <ID>)` and `dropped` rules run in no test or scenario, and scenario 2's fixture predates
  the mark.

## 9. Open Items

- Deferred by D-27:
  - **R2-C-1:** the rules of R-1 and C-4 have no test or scenario, and scenario 2's `spec.md` lacks a
    `(from <ID>)` question.
  - **R2-C-2:** FR-19 (CLI errors, a failed `step done refine`) has no AC and no note in spec §7.
  - **R2-N-1:** D-16 still says "seven scenarios" (spec §8).
  - **R2-N-2:** AC-9 to AC-11 stand before AC-8 (spec §6).
  - **R2-N-3:** uneven line wrap in `README.md:11-14`.
  - **R2-N-4:** `docs/specs/skill-refine.md:37` is 121 characters long.
  - **R2-N-5:** spec §8 uses the review IDs `R-1` and `C-4` as decision IDs.
- B3.2 must avoid a second `Q-nnn (from <ID>)` for the same open topic on a rerun of Create Spec (review round 2,
  R2-F-5).
- The question-tool path of the interview (`AskUserQuestion`, `ask_user`, `request_user_input`) is not proven: every
  scenario ran in a subagent with the plain-text form (spec §7).
- How one skill loads another is documented on none of the agents; the fallback reads `shade-kit-interview/SKILL.md`
  next to the skill. Loading by name needs a manual walk-through on each agent.
- Scenario limits: baselines read the format from the shipped template and can see the fake CLI in `../bin`; the
  scenario agents write their own tools.log.

## 10. Final Verification

- Build: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- Full suite: `dotnet test ShadeKitCore.slnx` → 2335 passed, 0 failed, 0 skipped.
- Smoke-check: `shade-kit init` from the built CLI in a scratch repository → `.shadekit/templates/research.md` and
  `spec.md` contain `refine / decisions`.
- Scenarios: 22 runs, 61/61 with the skill and 39/61 without (independent grader); evidence in the session scratchpad
  (`refine-runs/`, not in the repository).
- Files changed: 15 modified, 5 new (`docs/specs/skill-refine.md`, `tests/skills/shade-kit-refine/evals.json`, two
  review reports, this report).

## 11. Skill-Invocation Log

Task #1 — Spec and skill
  [x] skill-creator:skill-creator — invoked before the first write (the failing unit tests, then `docs/specs/skill-refine.md`)
  [x] cc-ai-dotnet:dotnet-tester — invoked before the first write (same turn as skill-creator)
Task #2 — Templates and research extension
  [x] cc-ai-dotnet:dotnet-tester — loaded in Task #1 in this session, before the first write of `TemplateContentTests.cs`
Task #3 — Docs sync
  [n/a] — no C# and no skill file of a mapped kind changed (Markdown docs only; the doc tests are fed by `FinishedSkillNames` of Task #1)
Task #4 — Scenarios
  [x] skill-creator:skill-creator — loaded in Task #1 in this session, before `tests/skills/shade-kit-refine/evals.json` was generated
Rework round 1 — R-1 to R-5, C-1 to C-6, N-1 to N-3
  [x] cc-ai-dotnet:dotnet-tester — invoked again before the first rework write (`FinishedSkillTests.cs`, `TemplateContentTests.cs`)
  [x] skill-creator:skill-creator — invoked again before the first rework write (skill, evals)
