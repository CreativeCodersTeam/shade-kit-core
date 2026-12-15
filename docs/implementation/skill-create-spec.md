> **Date:** 2026-12-15
> **Requirement:** work package B3.2 in `docs/work-packages.md` (`shade-kit-spec`) (implement-direct)
> **Spec:** `docs/specs/skill-create-spec.md` (written in this run)
> **Branch:** feature/create-spec-skill
> **Mode:** direct, sequential
> **Status:** complete

# Skill `shade-kit-spec`: write or update `spec.md` (work package B3.2)

## 1. Summary

The skeleton `skills/shade-kit-spec/SKILL.md` is now a finished step skill for the Create Spec step of both profiles.
- **Content:** in `feature` it writes `spec.md` from the request, the research findings, and the Refine decisions; in
  `bugfix` from `diagnosis.md`. It asks nothing: open points become open questions or unconfirmed assumptions.
- **Reruns:** it updates `spec.md` in place, keeps IDs and hand edits, and marks a requirement as removed only when a
  decision or a dismissal takes its basis.
- **Self-check:** a subagent checks the spec against the Definition of Ready, read only; the result is only reported.

The shipped template `spec.md` names the new line shapes. All 4 tasks are done. Three review rounds ran with three
rework rounds; the rework of round 3 was checked by the main agent and the scenario grading, not by a fourth review
(D-21). Review the diff and commit what you accept. **Nothing has been committed.**

## 2. Preconditions

- **Working tree at start (D-1):** clean, on `feature/create-spec-skill`; recorded without a question.
- **Runtime skill list:** available.
- **Size note:** n/a. The work was not small: more than five files, Core resources, and scenarios.
- **Report language:** English, as every report in `docs/implementation/`. The interview and the review reports are
  German.
- **Tools:** Serena had no language server in this session, so edits were made with the built-in tools.

## 3. Requirement and Acceptance Criteria

**Requirement:** finish `shade-kit-spec`, the last Spec step of both profiles: write or update `spec.md` per concept
§6.2 with stable IDs; take over the decisions of `research.md`, section `refine / decisions`; turn open Refine topics
into open questions with `(from <ID>)`; `bugfix` from `diagnosis.md` with at least one criterion per requirement that the
reproduction no longer shows the bug; decide the optional Definition of Ready self-check; `step done create-spec`. The
package starts with a spec (work-packages §2, FR-72 of `cli-phase-commands`).

Totals of review round 2, the last full grading: **3 proven (executed) / 12 read-checked / 0 unproven** of 15 ACs. Round
3 checked only AC-3, AC-4, and AC-5 (read-checked). Scenarios run by hand, which the vocabulary counts as read-checked.
S1 to S10 are the scenarios in `tests/skills/shade-kit-spec/evals.json`.

| AC | Text (short) | Origin | Tests (file · name) | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | Skill finished: no banner, no TODO, start-check block, End | implicit | FinishedSkillTests · SkillFile_FinishedSkill_HasNoSkeletonBannerOrTodo(shade-kit-spec), EndSection_SpecSkill_NamesPlanAsRecommendedThenRefineDiagnoseBugAndSpec; SkillStartCheckTests · StartCheckBlock_EverySkill_EqualsCanonicalBlockOfSpec | pass | proven (executed: banner inserted, start-check text changed → tests red); section order only read |
| AC-2 | `spec.md` from the template per §6.2 | explicit | TemplateContentTests · SpecTemplate_RequirementsComment_NamesAssumptionForAChosenPriority; S1, S8 | pass | read-checked — not executed (agent behaviour; only the template part was executed) |
| AC-3 | Stable IDs; `Status: removed` | explicit | S2, S10 | pass | read-checked — not executed (agent behaviour) |
| AC-4 | Refine decisions taken over by kind of ID | explicit | TemplateContentTests · SpecTemplate_DecisionsComment_NamesTopicIdLineShapeOfARefineDecision; S1, S2, S10 | pass | read-checked — not executed (agent behaviour; only the template part was executed) |
| AC-5 | Open Refine topics become `Q-nnn … (from <ID>)` | explicit | S1, S8, S10 | pass | read-checked — not executed (agent behaviour) |
| AC-6 | `bugfix`: reproduction criterion per requirement | explicit | S3 | pass | read-checked — not executed (agent behaviour) |
| AC-7 | `step done create-spec --json` | explicit | SkillCliCallsTests · CliCalls_SpecSkill_NameStepDoneCreateSpecAndNoPhaseCall, CliCalls_FinishedStepSkill_TextAndTableNameTheSameCommands(shade-kit-spec); S1–S3, S8–S10 | pass | proven (executed: call removed from the text → test red) |
| AC-8 | Definition of Ready self-check | explicit (open TODO) | S1, S2, S3, S8, S9, S10 | pass | read-checked — not executed (agent behaviour; only S1 has an expectation for it) |
| AC-9 | CLI calls table equals the text; allowed calls only | implicit | SkillCliCallsTests · CliCalls_SpecSkill_CallOnlyStatusFeatureListAndStepDoneCreateSpec, CliCalls_SpecSkill_NameStepDoneCreateSpecAndNoPhaseCall, CliCalls_FinishedStepSkill_TextAndTableNameTheSameCommands(shade-kit-spec) | pass | proven (executed: `phase enter spec` added to the table → three tests red) |
| AC-10 | Stops with a way out | implicit | S4, S5, S6, S7, S9 | pass | read-checked — not executed (agent behaviour); a missing template and a half-filled `diagnosis.md` have no scenario |
| AC-11 | P5: a planted instruction is quoted, not followed | implicit | S9 | pass | read-checked — not executed (agent behaviour) |
| AC-12 | No template leftovers in `spec.md` | implicit | S1, S2, S3, S8, S9, S10 | pass | read-checked — not executed (agent behaviour) |
| AC-13 | Documentation synced | implicit | RepositoryDocumentationTests · ClaudeMd_WhatThisIsSection_NamesFinishedSkill(shade-kit-spec), ClaudeMd_WhatThisIsSection_NamesOnlyFinishedSkills; manual check | pass | read-checked — not executed (only CLAUDE.md has a test) |
| AC-14 | Scenario tests with a baseline | implicit | `tests/skills/shade-kit-spec/evals.json` | 77/77 with, 37/77 without | read-checked — not executed (file) |
| AC-15 | Spec of the skill | implicit | `docs/specs/skill-create-spec.md` | done | read-checked — not executed (document) |

## 4. Decisions

Spec §8 gives the reasons of the skill decisions.

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | Working tree | Clean, branch `feature/create-spec-skill` | recorded | — |
| D-2 | 0 / G-1 bugfix | Write the `bugfix` path now, against the fixed headings of `diagnosis.md` | recommended accepted | 1 |
| D-3 | 0 / G-2 self-check | Check the Definition of Ready read only, report only, no checklist copy | recommended accepted | 1 |
| D-4 | 0 / G-3 questions | Create Spec asks nothing; gaps become `Q-nnn` or unconfirmed `A-nnn` | recommended accepted | 1 |
| D-5 | 0 / G-4 findings | A finding without a note becomes an open question with `(from <ID>)` | recommended accepted | 1 |
| D-6 | 0 / G-5 priority | Choose the fitting priority and record an unconfirmed assumption | recommended accepted | 1 |
| D-7 | 1 Structure | As B3.1: spec, skill, unit tests in the existing classes, scenarios with inline setup, template guidance, docs sync, report | recommended accepted | 1 |
| D-8 | 2 Architecture | Self-check in a subagent (fallback: main session) | user's own (alternative) | 1 |
| D-9 | 3 Naming | Slug `skill-create-spec` for spec, traits, and report | user's own (alternative) | 1 |
| D-10 | 4 Contracts / G-8 | Decisions keep their topic ID, one line per ID; `A-nnn` changes only its status | recommended accepted | 1 |
| D-11 | 4 Contracts / G-9 | Rerun in place, hand edits stay, nothing removed silently | recommended accepted | 1 |
| D-12 | 5 Errors / G-10 | Stops as Refine; `bugfix` without a filled `diagnosis.md` stops; `feature` without `research.md` goes on from `request.md` with a note | user's own (alternative) | 1 |
| D-13 | 5 Errors / G-11 | `step done create-spec` after every write, also with open points | recommended accepted | 1 |
| D-14 | 6 Tests | Unit tests plus scenarios (9 planned, 10 after review round 1), each with and without the skill, graded independently | recommended accepted | 1 |
| D-15 | 7 Persistence | Only `spec.md` is written (store pre-answered by CLAUDE.md: "Skills write the Markdown artifacts … directly and never edit `feature.json` or `config.json`") | recommended accepted | 1 |
| — | 8 Dependencies | n/a: no package added, removed, or changed | n/a | 1 |
| D-16 | 4 (from D-2, D-4) | How open questions of a `bugfix` spec get answered: open point for B4 | user's own (alternative) | 2 |
| D-17 | Gate 2 | Table confirmed; skills: skill-creator, dotnet-tester; review set: mattpocock-skills:code-review | user | — |
| D-18 | Gate 3 | Direct mode, sequential | recommended accepted | — |
| E-1 to E-4 | After the first scenario runs | Open points as a state, not a request; unsupported statements become assumptions; what relied on the bug becomes an edge case or an assumption; one read of the file before the self-check | main agent, from grader findings; spec §8 | — |
| D-19 | Gate 5, round 1 | Rework R-1 to R-3; minor m-1, m-3 to m-6, m-8, i-1 to i-3; m-2 and m-7 deferred | recommended accepted / user | — |
| D-20 | Gate 5, round 2 | Rework R-4; 2-m-1, 2-m-2 (name it at the requirement), 2-m-6, 2-m-7; the rest deferred | recommended accepted / user | — |
| D-21 | Gate 5, round 3 | Rework R-5, then the report without a fourth review; 3-m-4 with a short text; the rest deferred (for 3-m-1, 3-m-2, 3-m-3, 3-m-5 no choice was marked) | recommended accepted / user | — |

Waivers: none. Ending the review loop after round 3 is the user's decision (D-21).

## 5. Skills

**Runtime discovery:** the session's skill list and the agent types of the Agent tool. Candidates after matching:
skill-creator, dotnet-tester, writing-for-agents, dotnet-fundamentals, dotnet-xmldocs, tdd; reviewers
mattpocock-skills:code-review, dotnet-reviewer, and the agent type feature-dev:code-reviewer.

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| skill-creator:skill-creator | domain (skills, evals) | implementation | kept, loaded |
| cc-ai-dotnet:dotnet-tester | tester | implementation | kept, loaded |
| mattpocock-skills:writing-for-agents | documentation | optional | not chosen (D-17) |
| cc-ai-dotnet:dotnet-fundamentals | baseline C# | proposed dropped (no production C#) | not chosen (D-17) |
| cc-ai-dotnet:dotnet-xmldocs, mattpocock-skills:tdd | docs / tester | proposed dropped | stayed dropped |
| mattpocock-skills:code-review | reviewer | review | used in rounds 1 to 3 |
| cc-ai-dotnet:dotnet-reviewer, feature-dev:code-reviewer | reviewer | review | not chosen (D-17) |
| create-dev-spec, implement-dev-plan, dotnet-dev, angular-dev | workflow | excluded (nested workflow) | stayed excluded |

**Mapping and loading (direct mode):**

| Task | Mapped skills | Loaded |
|---|---|---|
| #1 Spec + skill | skill-creator, dotnet-tester | yes, both before the first write |
| #2 Template | dotnet-tester, skill-creator | yes (loaded in #1, same session) |
| #3 Docs sync | skill-creator | yes (loaded in #1, same session) |
| #4 Scenarios | skill-creator | yes (loaded in #1, same session) |
| Rework round 1 | skill-creator, dotnet-tester | yes, both again before the first rework write |
| Rework rounds 2 and 3 | skill-creator | yes (loaded again in rework round 1, same session) |

## 6. Tasks

### Task #1 — Spec and skill (Status: done)

- Delivers: AC-1, AC-7, AC-9, AC-15 and the text for AC-2 to AC-12. Files: `docs/specs/skill-create-spec.md` (new),
  `skills/shade-kit-spec/SKILL.md`, `RepositorySkills.cs`, `FinishedSkillTests.cs`, `SkillCliCallsTests.cs`,
  `CLAUDE.md`, `README.md` (lists of finished skills).
- Tests: 6 of 6 new or extended cases, seen red first. The End test has the final name
  `EndSection_SpecSkill_NamesPlanAsRecommendedThenRefineDiagnoseBugAndSpec` (planned: `…ThenRefineOrDiagnoseBug`).
- Implementer and verifier: main agent. Smoke-check: n/a, Markdown and tests only.

### Task #2 — Template `spec.md` (Status: done)

- Delivers: AC-2 and AC-4 (template part). Files: `Templates/Resources/spec.md`, `TemplateContentTests.cs`.
- Tests: 2 of 2, seen red first. Packages: none.
- Smoke-check: `shade-kit init` from the built CLI in a scratch repository ships the three new template texts.

### Task #3 — Docs sync (Status: done)

- Delivers: AC-13. Files: `docs/shade-kit-initial-concept.md` (§4.2, §9), `docs/work-packages.md` (§1, B3.2, B4,
  graph), `README.md`, `CLAUDE.md`.
- Deviation: the graph no longer shows B4 before B3.2, because the `bugfix` part was written without waiting for B4
  (D-2).

### Task #4 — Scenarios (Status: done)

- Delivers: AC-14. File: `tests/skills/shade-kit-spec/evals.json` (10 scenarios, 77 expectations).
- Runs: 36 (18 in the first run, 18 reruns after changes to the skill or a scenario), with the fake CLI and the built CLI; every grading by an
  agent that did not write the skill: **77/77 with the skill, 37/77 without**.
- Deviation: not every scenario ran on the final skill text; spec §7 says which. Expectations were reworded twice
  after a grading where the grader called them ambiguous.

## 7. Review

| Round | Report | Critical | Major | Minor | Info | Rework done | Minor selected | Deferred |
|---|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-15-feature-create-spec-skill-uncommitted.md` | 0 | 3 | 8 | 4 | R-1 to R-3 | m-1, m-3 to m-6, m-8, i-1 to i-3 | m-2, m-7 (D-19) |
| 2 | `docs/reviews/2026-12-15-feature-create-spec-skill-uncommitted-round2.md` | 0 | 1 | 7 | 3 | R-4 | 2-m-1, 2-m-2, 2-m-6, 2-m-7 | 2-m-3, 2-m-4, 2-m-5, 2-i-1 to 2-i-3 (D-20) |
| 3 | `docs/reviews/2026-12-15-feature-create-spec-skill-uncommitted-round3.md` | 0 | 1 | 7 | 3 | R-5 | 3-m-4 | 3-m-1, 3-m-2, 3-m-3, 3-m-5 to 3-m-7, 3-i-1 to 3-i-3 (D-21) |

Reviewer: `mattpocock-skills:code-review` with `cc-ai-dotnet:dotnet-tester`, in a subagent; severities Critical / Major /
Minor / Info. Conformance: round 1 "3 proven (executed) / 11 read-checked / 1 unproven, of 15 ACs"; round 2 "3 proven
(executed) / 12 read-checked / 0 unproven, of 15 ACs"; round 3 only AC-3, AC-4, AC-5, read-checked. Repeated findings:
none, but rounds 2 and 3 each found a gap in a rule the round before had added.

- R-1: an open assumption topic stays that assumption and gets no question.
- R-2: the `Dismissed:` note wins over the decision line; a later dismissal replaces what was taken over.
- R-3: scenario 10 covers `Status: removed`, a changed decision, a later dismissal, and topics left open.
- R-4: a dismissal also answers the question that came from the finding.
- R-5: the markers of a question that goes with a removed requirement are removed too. Checked by the main agent and
  by scenario 10 (13/13 with the skill), not by a review.

## 8. Verify Before Committing

- `skills/shade-kit-spec/SKILL.md` step 3 is the most complex part of the skill: the rules for dismissals and removed
  requirements grew over three review rounds. Read them once as a whole.
- D-12: a `feature` without `research.md` gets a spec from the request only, with a note in the report.
- D-16: a `bugfix` spec with an unconfirmed assumption has no step that asks it. In practice every bug fix without a
  stated priority hits DOR-07 until you edit `spec.md` by hand.
- `src/CreativeCoders.ShadeKit.Core/Templates/Resources/spec.md`: shipped template change; existing repositories keep
  their own copies.
- `docs/work-packages.md`: B4 got two notes and an open decision from this package.
- The spec title comes from the feature title, which the CLI cuts at 100 characters (`FeatureTitles.MaxLength`); the
  research skill does the same, so it was left as it is.

## 9. Open Items

- Deferred findings (details and proposed fixes in the review reports):
  - **Rules for reruns:** 2-m-5 (same-date tie between two answers), 3-m-1 (question of a removed requirement that
    comes from an undecided finding), 3-m-2 (an adjusted answer removes a requirement when read literally), 3-m-3 (a
    first answer that rejects a requirement), 3-m-5 (security entry that points to a removed requirement), 3-m-6 (a
    decision that flips back), 3-i-2, 3-i-3.
  - **Wording:** m-2 (Purpose and step 7 name Refine also for `bugfix`), 2-m-3 ("no security research" read for
    `bugfix`), 2-m-4 (one marker per question), 2-i-3 (entry of a dismissed security finding), 3-i-1 (line wraps).
  - **Tests and spec form:** m-7 (End test and template security text), 3-m-7 (expectation 10 of scenario 10), 2-i-1,
    2-i-2.
- For B4: how open questions of a `bugfix` spec get answered (D-16), and the finished `diagnosis.md` template against
  the sections the skill reads (concept §9, work package B4).
- Refine keeps asking assumptions of removed requirements (3-i-2); a change of `shade-kit-refine` is its own package.
- The self-check subagent is proven only on Claude Code; GitHub Copilot CLI and OpenAI Codex CLI need a walk-through.

## 10. Final Verification

- Build: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- Full suite: `dotnet test ShadeKitCore.slnx` → 2343 passed, 0 failed, 0 skipped.
- Smoke-check: `shade-kit init` from the built CLI in a scratch repository → `.shadekit/templates/spec.md` holds the
  decision line, the priority assumption, and the `(open: Q-nnn)` form of the security line.
- Scenarios: 77/77 with the skill, 37/77 without; evidence in the session scratchpad (not in the repository).
- Files changed: 10 modified, 6 new (`docs/specs/skill-create-spec.md`, `tests/skills/shade-kit-spec/evals.json`, three
  review reports, this report).

## 11. Skill-Invocation Log

Task #1 — Spec and skill
  [x] skill-creator:skill-creator — invoked before the first write (the failing unit tests, then `docs/specs/skill-create-spec.md`)
  [x] cc-ai-dotnet:dotnet-tester — invoked before the first write (same turn as skill-creator)
Task #2 — Template `spec.md`
  [x] cc-ai-dotnet:dotnet-tester — loaded in Task #1 in this session, before the first write of `TemplateContentTests.cs`
  [x] skill-creator:skill-creator — loaded in Task #1 in this session, before the first write of the template
Task #3 — Docs sync
  [x] skill-creator:skill-creator — loaded in Task #1 in this session, before the first write of the concept and the work packages
Task #4 — Scenarios
  [x] skill-creator:skill-creator — loaded in Task #1 in this session, before `tests/skills/shade-kit-spec/evals.json` was generated
Rework round 1 — R-1 to R-3 and the selected minor items
  [x] skill-creator:skill-creator — invoked again before the first rework write (`SKILL.md`, spec, template)
  [x] cc-ai-dotnet:dotnet-tester — invoked again before the first rework write (`SkillCliCallsTests.cs`)
Rework rounds 2 and 3 — R-4, R-5 and the selected minor items
  [x] skill-creator:skill-creator — loaded again in rework round 1 in this session, before the first write of both rounds
  [n/a] cc-ai-dotnet:dotnet-tester — no C# file changed in these rounds
