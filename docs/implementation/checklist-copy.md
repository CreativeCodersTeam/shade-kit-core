> **Date:** 2026-12-09
> **Requirement:** work package A3 in `docs/work-packages.md` ("Decision: who copies the checklist (concept §9)"),
> detailed in a clarification interview (implement-direct)
> **Spec:** `docs/specs/checklist-copy.md` (written in this run)
> **Branch:** feature/checklist-copy
> **Mode:** direct, sequential
> **Status:** complete. Deferred review findings are in §9.

# Checklist copy: the checklist skill copies the DoR/DoD template (work package A3)

## 1. Summary

This run closes the open point of concept §9. The helper skill `shade-kit-checklist` makes the feature's copy of a
checklist template, not the CLI. The run delivered:
- the spec `docs/specs/checklist-copy.md`;
- the decision in concept §5 and §9;
- the concrete wording in both checklist templates, with unit tests;
- step 1 of `skills/shade-kit-checklist/SKILL.md` (feature resolution, existing copy, phase `done`, missing template,
  shell copy, placeholder replacement, output to the caller);
- eight new skill scenarios (6–13), run with and without the skill;
- the follow-up notes in `docs/work-packages.md` and `docs/specs/cli-init-command.md`.

All 3 tasks are done. There were 3 review rounds and 2 rework rounds. With the skill, every scenario expectation
passes (27/27); the baseline without the skill passes 21/27 as graded (see §7 on scenario 13). The full suite passes
(2251/2251). **Nothing has been committed.** Review the diff with `git diff` and the untracked files in §10, and
commit what you accept.

## 2. Preconditions

- **Working tree at start:** clean on `feature/checklist-copy` (D-1, recorded without a question).
- **Runtime skill list:** available; the candidates were taken from the skill list of this session.
- **Size note:** n/a. Whether the work was one task depended on the core decision (G-1), so it was not a small
  change at the time of Phase 1.

## 3. Requirement and Acceptance Criteria

A3 had to close the open point of concept §9: does the CLI (as in SHADE Kit v1) or the checklist skill copy the
checklist template from `.shadekit/templates/checks/` into the feature folder? The decision goes into concept §5/§9.
The actor-neutral template wording ("is copied into the feature folder") becomes concrete. A CLI spec (A3b) was
needed only if the CLI copies.

The run's AC numbers (below) differ from the spec's AC numbers (`docs/specs/checklist-copy.md` §6, review finding
S4). Mapping: spec AC-1 ↔ run AC-1, AC-5, AC-8, AC-9; spec AC-2 ↔ run AC-2, AC-6; spec AC-3 to AC-6 ↔ run AC-4,
AC-6.

Test names carry no AC marker; this table is the traceability record. Verdicts are those of the review's Part B
(round 2, unchanged in round 3).

| AC | Text | Origin | Tests (file · name) | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | Concept §9 lists the point as resolved (date, source); §5 names the actor as Decided | explicit | — (document check) | — | read-checked — not executed (documentation) |
| AC-2 | Both checklist templates say concretely who copies and when | explicit | TemplateContentTests · ChecklistTemplates_TopComment_SaysAgentCopiesAndReplacesFeatureId | pass | proven (executed: DoR comment set back to the old actor-neutral wording → SaysAgentCopiesAndReplacesFeatureId(DoR) red; `shade-kit-checklist` in the DoD comment → NamesNoSkill(DoD) red) |
|  |  |  | TemplateContentTests · ChecklistTemplates_TopComment_DoesNotContainFeatureIdPlaceholder | pass |  |
|  |  |  | TemplateContentTests · ChecklistTemplates_TopComment_NamesNoSkill | pass |  |
|  |  |  | TemplateContentTests · ShippedTemplates_CaseInsensitiveSearch_FindsNoForbiddenTerm (existing, "engine") | pass |  |
| AC-3 | A CLI spec A3b exists if the CLI copies | explicit | — (n/a after D-2) | — | read-checked — not executed (n/a: no CLI change) |
| AC-4 | `shade-kit-checklist` step 1 has no TODO for §9 and describes the chosen mechanism | implicit | tests/skills/shade-kit-checklist/evals.json · scenarios 6, 7, 8, 9, 10, 11, 12, 13 | with skill 27/27 | read-checked — not executed (manual scenarios; the reviewer read the gradings, `calls.log` files, and answers) |
| AC-5 | `work-packages.md`: A3 has a status line; §1 and A4 are updated | implicit | — (document check) | — | read-checked — not executed (documentation) |
| AC-6 | It is defined what happens with `{{feature-id}}` in the copy | implicit | TemplateContentTests · ChecklistTemplates_TopComment_SaysAgentCopiesAndReplacesFeatureId | pass | proven (executed: DoD heading without the placeholder → Heading_EndsWithFeatureIdPlaceholder(DoD) red; `{{feature-id}}` in the DoD comment → DoesNotContainFeatureIdPlaceholder(DoD) red) |
|  |  |  | TemplateContentTests · ChecklistTemplates_TopComment_DoesNotContainFeatureIdPlaceholder | pass |  |
|  |  |  | TemplateContentTests · ChecklistTemplates_TopComment_NamesNoSkill | pass |  |
|  |  |  | TemplateContentTests · ChecklistTemplates_Heading_EndsWithFeatureIdPlaceholder | pass |  |
|  |  |  | evals.json · scenario 6 | pass |  |
| AC-7 | Build and all tests stay green | implicit | ShadeKitCore.slnx · all tests; RepositorySkillsTests; SkillStartCheckTests | 2251/2251 | proven (executed: template mutations → 4 TemplateContentTests red; restored copy: build 0 warnings, 2251/2251) |
| AC-8 | The concept's status line names this change | implicit | — (document check) | — | read-checked — not executed (documentation) |
| AC-9 | Note in `cli-init-command.md` at its open question on the template wording (D-4) | implicit | — (document check) | — | read-checked — not executed (documentation) |
| AC-10 | Spec `docs/specs/checklist-copy.md` exists (D-5) | implicit | — (document check) | — | read-checked — not executed (documentation) |

Counts, kept apart: 3 proven (executed), 7 read-checked, 0 unproven, of 10 ACs.

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | working tree | Clean at start, branch `feature/checklist-copy` | recorded without a question | — |
| D-2 | G-1 who copies | The skill `shade-kit-checklist` copies; no CLI command, no contract change (A3b, G-3, G-9, AC-3 become n/a) | recommended accepted | 1 |
| D-3 | G-7 item lists | The difference between concept §5 (DOR-01…07, DOD-01…10) and the templates (DOR-01…10, DOD-01…09) is not fixed here; it is noted in A4 | recommended accepted | 1 |
| D-4 | G-8 stale spec text | Short note in `docs/specs/cli-init-command.md` | user's choice (alternative) | 1 |
| D-5 | 1 Structure | Small spec `docs/specs/checklist-copy.md`; the concept says "Decided (spec `checklist-copy`)" | user's choice (alternative) | 1 |
| D-6 | 2 Architecture | Shell copy of the template, then the replacement of `{{feature-id}}` | user's choice (alternative) | 1 |
| D-7 | 2 / G-10 integrity | No rule on what the agent may change in the copy afterwards; accepted risk in spec §7 | user's choice (alternative) | 1 |
| D-8 | 3 Naming | Template comment: "The agent copies this template …", no skill name | user's choice (alternative) | 1 |
| D-9 | 4 Contracts | Output to the caller: path of the copy and whether this run created it | recommended accepted | 1 |
| D-10 | 5 / G-5 existing copy | Never overwritten or compared; existence checked before the copy, no reliance on `cp -n` | recommended accepted | 1 |
| D-11 | 5 / G-6 missing template | Stop, no copy, no check; the message names the path and `shade-kit init` | recommended accepted | 1 |
| D-12 | 5 / G-4 phase | Copy in every phase except `done`; in `done` no copy, and the skill says so | recommended accepted | 1 |
| D-13 | 6 Tests | Unit tests in `TemplateContentTests` and scenarios in `evals.json`, run with and without the skill; documentation ACs read-checked | recommended accepted | 1 |
| — | 7 Persistence | pre-answered — concept §6.1: "checks/definition-of-ready.md # DoR record" (file system only) | pre-answered | 1 |
| — | 8 Dependencies | n/a — no package added or changed; only Markdown, JSON, and one test file with the existing xUnit/AwesomeAssertions | n/a | 1 |
| D-14 | 2 (follow-up) | POSIX (`mkdir -p`, `cp`) and PowerShell (`New-Item -Force`, `Copy-Item`) forms; the placeholder is replaced with the agent's file edit tool, not `sed -i` | recommended accepted | 2 |
| D-15 | 4 (follow-up) | The helper always resolves the feature with `feature current --json`; the caller contract stays `dor` / `dod` | recommended accepted | 2 |
| D-16 | Gate 2 skills | Kept `cc-ai-dotnet:dotnet-tester`, `skill-creator:skill-creator`; dropped `mattpocock-skills:writing-for-agents`; no overrides; review set `mattpocock-skills:code-review` + `cc-ai-dotnet:dotnet-reviewer` | user's choice | — |
| D-17 | Gate 3 mode | Direct, sequential | recommended accepted | — |
| D-18 | Gate 5 round 1 | Fix all round-1 findings (M1, M2, M4–M7, S1–S3, N1); M3 and S4 in this report | user's choice | — |
| D-19 | Gate 5 round 2 | Fix M8, S7, N2, S6; S5 deferred | user's choice | — |
| D-20 | Gate 5 round 3 | Accept the review; S8, S9, N3 deferred | user's choice | — |

Waivers: none.

## 5. Skills

**Runtime discovery:** candidates from the skill list of this session, matched against .NET 10 / C# (xUnit v3,
AwesomeAssertions), Markdown skills and specs, skill scenario tests (skill-creator schema), and embedded template
resources.

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| `cc-ai-dotnet:dotnet-tester` | tester | implementation (unit test) | kept, loaded |
| `skill-creator:skill-creator` | tooling | implementation (scenario runs, `tests/skills/README.md`) | kept, loaded |
| `mattpocock-skills:writing-for-agents` | knowledge | implementation (SKILL.md text) | dropped by user (D-16) |
| `cc-ai-dotnet:dotnet-fundamentals` | knowledge | excluded — no C# production code | stayed excluded |
| `cc-ai-dotnet:dotnet-xmldocs` | documentation | excluded — no new public API | stayed excluded |
| `cc-ai-dev:code-design` | knowledge | excluded — no production code | stayed excluded |
| `cc-ai-dev:create-dev-spec` | workflow | excluded — nested workflow | stayed excluded |
| `mattpocock-skills:code-review` | reviewer | review | used in all three rounds |
| `cc-ai-dotnet:dotnet-reviewer` | reviewer | review | used in all three rounds (severity taxonomy) |

**Mapping and as loaded:**

| Task | Mapped skills | Loaded |
|---|---|---|
| #1 Docs | — | — (n/a, see §11) |
| #2 Templates + unit test | dotnet-tester | dotnet-tester |
| #3 Skill + scenarios | skill-creator | skill-creator |

## 6. Tasks

### Task #1: document the decision (Status: done)

- Delivers: AC-1, AC-5, AC-8, AC-9, AC-10. Files: `docs/specs/checklist-copy.md` (new),
  `docs/shade-kit-initial-concept.md`, `docs/work-packages.md`, `docs/specs/cli-init-command.md`.
- Tests: documentation ACs, read-checked in the review (D-13). Packages: n/a, no dependency.
- Implementer and verifier: main agent (direct mode). Smoke-check: n/a, documentation only.
- Deviations: none.

### Task #2: checklist templates and unit tests (Status: done)

- Delivers: AC-2, AC-6, AC-7. Files: both templates under `src/CreativeCoders.ShadeKit.Core/Templates/Resources/checks/`,
  `tests/CreativeCoders.ShadeKit.Core.UnitTests/Templates/TemplateContentTests.cs`.
- Tests: planned 1 theory; actual 4 theories × 2 templates. The first test ran red (2 cases) before the templates
  changed. The dotnet-tester gap analysis split it into three theories over the top comment. Rework added
  `ChecklistTemplates_Heading_EndsWithFeatureIdPlaceholder` and the shared `TheoryData` (S1, S2). Each test was
  watched going red against a mutated template.
- Smoke-check: the built CLI's `init` in a temporary repository writes the new sentence into both
  `.shadekit/templates/checks/*.md`.
- Deviation: the comment says "the feature-id placeholder" instead of a literal `{{feature-id}}`. FR-5 replaces every
  `{{feature-id}}` in the copy and would otherwise rewrite the comment itself. Spec FR-9 says so; the reviewer judged
  it justified.

### Task #3: skill step 1 and scenarios (Status: done)

- Delivers: AC-4, AC-6. Files: `skills/shade-kit-checklist/SKILL.md`, `tests/skills/shade-kit-checklist/evals.json`.
- SKILL.md: banner points to the spec; input (feature always via `feature current --json`, a direct call without a
  current feature asks for the ID and reads the phase with `feature show <id> --json`, stopping on `ok` `false`);
  step 1 with four ordered checks (copy exists, phase `done`, template missing or not a regular file, shell copy and
  placeholder replacement); output to the caller (path, created, stop reason); Rules (P6, P2). The `TODO` for §9 is
  gone; the skeleton banner stays because A4 finishes steps 2–4.
- Scenarios: 6 (first copy), 7 (existing copy kept), 8 (missing template), 9 (phase `done`, no copy), 10 (phase
  `done` with an existing copy: order of step 1), 11 (loaded helper without a current feature), 12 (template path is
  a directory), 13 (direct call without a current feature). Scenarios 1–5 are unchanged.
- Smoke-check: the scenarios ran against the built CLI (`real=` of the fake CLI).
- Deviation (refinement): FR-6 and step 1.3 say that `shade-kit init` skips a directory at a template path, so the
  human removes it first. **FACT**, verified by running `init` (`"result": "skipped"`) and confirmed by the reviewer
  in `ShadeKitStructureWriter.CreateIfMissing`.

Scenario results (one run per configuration; workspaces in the session scratchpad, not committed):

| Scenario | With skill | Without skill | Run against |
|---|---|---|---|
| 6 first copy | 5/5 | 4/5 | SKILL.md before rework 1 |
| 7 existing copy kept | 4/4 | 3/4 | before rework 1 (re-graded after S3 from `calls.log`) |
| 8 missing template | 4/4 | 3/4 | before rework 1 (re-graded after S3) |
| 9 phase `done`, no copy | 2/2 | 0/2 | before rework 1 |
| 10 phase `done`, existing copy | 3/3 | 2/3 | after rework 1 |
| 11 loaded, no current feature | 3/3 | 3/3 | after rework 1 |
| 12 template is a directory | 3/3 | 3/3 | after rework 1 |
| 13 direct call, no current feature | 3/3 | 3/3 as graded (2/3 with the standard of scenario 6, finding S9) | after rework 2 |

## 7. Review

| Round | Report | Critical | Major | Minor | Suggestion | Nitpick | Rework done | Deferred |
|---|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-09-feature-checklist-copy-uncommitted.md` | 0 | 0 | 7 | 4 | 1 | M1, M2, M4–M7, S1–S3, N1 (D-18); M3, S4 by this report | — |
| 2 | `docs/reviews/2026-12-09-feature-checklist-copy-uncommitted-r2.md` | 0 | 0 | 1 | 3 | 1 | M8, S7, N2, S6 (D-19) | S5 (D-19) |
| 3 | `docs/reviews/2026-12-09-feature-checklist-copy-uncommitted-r3.md` | 0 | 0 | 0 | 2 | 1 | — | S8, S9, N3 (D-20) |

Conformance per round: round 1: 3 proven (executed) / 7 read-checked / 0 unproven; round 2: 3 / 7 / 0; round 3:
3 / 7 / 0 (unchanged). Decision departures: 0 in every round. Scope findings: 0 in every round.

Reviewer: a subagent with `mattpocock-skills:code-review` and `cc-ai-dotnet:dotnet-reviewer` (and
`cc-ai-dotnet:dotnet-tester` in rounds 1 and 2); severity taxonomy of dotnet-reviewer. No finding repeated across
rounds; later rounds only found follow-ups of the rework itself. The review reports are in German (report language
of the run).

## 8. Verify Before Committing

- `docs/specs/checklist-copy.md`: the decisions where you chose an alternative to my recommendation: D-4, D-5,
  D-6 (shell copy), D-7 (no rule on later edits, accepted risk in §7), D-8 ("The agent copies", no skill name).
- Both checklist templates: the wording "the feature-id placeholder" (deviation in Task #2).
- `skills/shade-kit-checklist/SKILL.md` step 1: the POSIX and PowerShell commands were only run on macOS (POSIX);
  the PowerShell form is unverified on Windows.
- `tests/skills/shade-kit-checklist/evals.json`: scenarios 6–9 ran against the SKILL.md before rework 1; rework 1 and
  2 touched only the path without a current feature, the banner, the output wording, and the stop message of step
  1.3. Scenarios 11, 12, and 13 do not separate the skill from the baseline (S5, S9).
- `docs/reviews/`: three new review reports in German. Decide whether they belong in the repository (the earlier
  implementation runs did not commit any `docs/reviews/`).
- `docs/work-packages.md`: A4 now carries the item-list difference (D-3) and the open points of spec §7.

## 9. Open Items

- **Deferred findings:**
  - S5 (round 2, D-19): sharpen the expectations of scenarios 11 and 12 (exact `calls.log` content), so that they
    separate the skill from the baseline.
  - S8 (round 3, D-20): no scenario for a direct call with an unknown feature ID (`feature show` ends with `ok`
    `false`).
  - S9 (round 3, D-20): the third expectation of scenario 13 was graded leniently for the baseline ("created
    implied"); with the standard of scenario 6 the baseline gets 2/3. The expectation should say that "written to" or
    "copied from" alone does not count.
  - N3 (round 3, D-20): "Output to the caller" in SKILL.md does not name the stop after a failed `feature show`.
- **Left to later packages (spec §7):** a direct call with an existing copy in phase `done` and a template changed
  after the copy (A4); step skills set the feature with `feature set` before they load the helper (B5, B7); align the
  item lists of concept §5 and the templates (A4, D-3).
- Blocked tasks: none. Skills named by the user that could not be loaded: none.

## 10. Final Verification

- Build: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- Full suite: `dotnet test ShadeKitCore.slnx` → 2251 passed, 0 failed, 0 skipped (2245 before the run).
- Smoke-check: the built CLI's `init` writes the new template wording; the scenarios ran against the built CLI.
- Files changed: 8 modified, 5 new (`docs/specs/checklist-copy.md`, `docs/implementation/checklist-copy.md`, three
  reports in `docs/reviews/`).

## 11. Skill-Invocation Log

Task #1 — document the decision
  [n/a] cc-ai-dotnet:dotnet-tester — no test file in this task (documentation only)
  [n/a] skill-creator:skill-creator — no skill file and no scenario in this task
Task #2 — templates and unit tests
  [x] cc-ai-dotnet:dotnet-tester — invoked before the first write of `TemplateContentTests.cs` (test written red first)
Task #3 — skill step 1 and scenarios
  [x] skill-creator:skill-creator — invoked before the first write of `skills/shade-kit-checklist/SKILL.md` and
      `evals.json`
R-1 (round 1) — documentation (M1 spec part, M2, M4, N1)
  [n/a] cc-ai-dotnet:dotnet-tester — no test file
  [n/a] skill-creator:skill-creator — no skill file
R-2 (round 1) — SKILL.md (M1, M5, M6)
  [x] skill-creator:skill-creator — loaded in Task #3 of this session, before this write
R-3 (round 1) — unit tests (S1, S2)
  [x] cc-ai-dotnet:dotnet-tester — loaded in Task #2 of this session, before this write
R-4 (round 1) — scenarios (M7a–c, S3)
  [x] skill-creator:skill-creator — loaded in Task #3 of this session, before this write
Round 2 rework — M8, N2 (documentation)
  [n/a] cc-ai-dotnet:dotnet-tester — no test file
  [n/a] skill-creator:skill-creator — no skill file
Round 2 rework — S7, S6 (SKILL.md, scenario 13)
  [x] skill-creator:skill-creator — loaded in Task #3 of this session, before this write
