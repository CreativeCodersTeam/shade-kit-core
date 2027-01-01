> **Date:** 2026-12-26
> **Requirement:** work package B7 in `docs/work-packages.md` (`shade-kit-done`, template `report.md`) (implement-direct)
> **Spec:** `docs/specs/skill-done.md` (written in this run)
> **Branch:** feature/done-skill
> **Mode:** one implementer subagent per task, a separate verifier, one after the other (D-20)
> **Status:** complete

# Skill `shade-kit-done` (work package B7)

## 1. Summary

The skeleton `skills/shade-kit-done/SKILL.md` is now a finished step skill, the gate into phase Done. With it, every skill in `skills/` is finished.

- **Gate:** it checks the Definition of Done through `shade-kit-checklist`. A gap ends the run with a ready call of `/shade-kit-implement`. Only the human ticks a manual check item.
- **Approval:** the skill shows the result and what the human would otherwise miss, then asks. After the "Yes" it checks that feature and state are still the ones it showed, and only then runs `phase enter done`.
- **Report:** written after the closing, as `report` in `config.json` says, and checked by a subagent. The template `report.md` is final.
- **Neighbours:** `shade-kit-implement` takes up what a call from Done names. DOD-06 accepts a finding marked `not an issue` in any review report.

All 4 tasks are done. Three review rounds ran: 5 Major findings, then 2, then none; no Critical. The last corrections were not reviewed again (D-30). Review the diff and commit what you accept. **Nothing has been committed.**

## 2. Preconditions

- **Working tree at start (D-1):** clean, on `feature/done-skill`.
- **Runtime skill list:** available.
- **Size note:** n/a. The work was not small: 4 tasks and more than five files.

## 3. Requirement and Acceptance Criteria

Finish `shade-kit-done` and the template `report.md` as B7 describes, and decide how the skill reads `config.json` and how the report shows approvals without a git user. The package starts with a spec (work-packages §2).

**S-n** are scenarios of `tests/skills/shade-kit-done/evals.json`. "Proven" means that a reviewer broke the text or code in a copy and saw a unit test turn red. What an agent does with the text is shown by the recorded scenarios only. The verdicts are those of review round 2; round 3 found that no criterion lost its proof.

| AC | Text | Origin | Tests | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | Every `fail` that does not wait for a human only ends the gate, with the way back | explicit | `StepsSection_DoneSkill_ActsOnEveryResultOfTheChecklistHelper`, `StepsSection_DoneSkill_ListsWhatOnlyAHumanCanCloseApartFromTheGaps`, `EndSection_DoneSkill_*`; S6, S7 | pass | proven (executed) |
| AC-2 | The human ticks the manual items, the agent never | explicit | `StepsSection_DoneSkill_LeavesManualCheckItemsToTheHuman`; S1, S2, S8, S9 | pass | proven (executed) |
| AC-3 | `phase enter done` only after an explicit "yes" | explicit | `StepsSection_DoneSkill_AsksForTheApprovalBeforeThePhaseCallAndWritesTheReportAfterIt`, `…_ClosesOnlyTheFeatureOfThisRun`, `…_ClosesOnlyTheStateItShowed`; S3, S13, S16, S18 | pass | proven (executed) |
| AC-4 | Report by `ask`, `always`, `never` | explicit | `StepsSection_DoneSkill_NamesEveryReportSetting`; S2, S4, S5, S15 | pass | proven (executed) |
| AC-5 | Template `report.md` is final | explicit | `ReportTemplate_*`, `ReportReference_DoneSkill_NamesTheSectionsOfTheTemplate`; S2, S5 | pass | proven (executed) |
| AC-6 | Approvals with `by` `null` are visibly marked | explicit | `ReportTemplate_ApprovalsSection_MarksEntriesWithoutGitUser`; S10 | pass | proven (executed) |
| AC-7 | The records of B6 approve nothing; the way back is named | explicit | `GapsReference_DoneSkill_*`; S7 | pass | proven (executed) |
| AC-8 | Form of a finished skill, below 24,000 bytes | implicit | `SkillFile_FinishedSkill_*`, `SkillStartCheckTests` | pass | proven (executed) |
| AC-9 | Stops with a way out | implicit | `StartChecks_DoneSkill_*`, `StepsSection_DoneSkill_ClaimsNoStateAfterAFailedPhaseCall`; S11, S12, S14 | pass | proven (executed) |
| AC-10 | Inputs are data; no commit; state files untouched | implicit | `RulesSection_DoneSkill_KeepsThePrinciplesOfTheKit`, `SkillFiles_DoneSkill_LeaveTheCommitToTheHuman`; S2, S13 | pass | proven (executed) |
| AC-11 | Spec, unit tests, scenarios with a baseline | implicit | 18 scenarios | section 6 | read-checked (a review starts no session) |
| AC-12 | The documentation agrees | implicit | `ClaudeMd_WhatThisIsSection_*` | pass | proven (executed); the other documents were read |

**11 proven / 1 read-checked / 0 unproven.**

## 4. Decisions

The reasons are in §8 of the spec.

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | Working tree | clean, no question | verified | – |
| D-2 | G-1 order | approval → `phase enter done` → report; changes concept §4.2 | recommended accepted | 1 |
| D-3 | G-2 later changes | a hint before the approval, never a block | recommended accepted | 1 |
| D-4 | 1 Structure | `SKILL.md` plus `references/report.md` | recommended accepted | 1 |
| D-5 | 2 Architecture, `config.json` | read directly, no CLI change | recommended accepted | 1 |
| D-6 | 2 Architecture, report check | a subagent checks, one correction | user's own choice | 1 |
| D-7 | 3 Naming | slug `skill-done` | recommended accepted | 1 |
| D-8 | 4 Contracts, before the approval | the result, then only what the human would miss | recommended accepted | 1 |
| D-9 | 4 Contracts, report | nine sections; "Regression test" and "Open points" are new | recommended accepted | 1 |
| D-10 | 4 Contracts, `by` `null` | marked in the row and counted below the table | recommended accepted | 1 |
| D-11 | 5 Errors, manual check fails | end with a ready `/shade-kit-implement` call | recommended accepted | 1 |
| D-12 | 5 Errors, unknown `report` | like `ask`, name the value | recommended accepted | 1 |
| D-13 | 6 Tests | unit tests; all scenarios with and without the skill | recommended accepted | 1 |
| D-14, D-15 | 7 Persistence | phase `done`: offer a missing report; existing report: ask | recommended accepted | 1 |
| D-16 | 8 Dependencies | n/a: no package added or changed | n/a | 1 |
| D-17, D-18 | Gate 2 | only `skill-creator` for the implementation; review with `code-review` | user's own choice | – |
| D-19, D-20 | Gate 3 | four tasks; subagents, sequential, scenarios before the documentation | recommended accepted | – |
| D-21 | Question after task #1 | "not run" and "not measured" are shown before the approval | recommended accepted | – |
| D-22 to D-25 | Gate 5, review 1 | rework R-1 to R-5 with `shade-kit-implement`; F-6 to F-11 and F-14; rules E-1 to E-10 confirmed; "checked off" without a claim who did it | recommended accepted; all offered minor findings | – |
| D-26 to D-29 | Gate 5, review 2 | R-6, R-7, and a short third review; G-3 to G-9; E-11 and the precedence of the human's word confirmed; "Open points" also names what users still lack | recommended accepted; all offered minor findings | – |
| D-30, D-31 | Gate 5, review 3 | H-1 to H-4, H-6, H-8; DOD-06 corrected; no fourth review | user's own choice | – |

Waivers: none.

## 5. Skills

| Skill | Category | Outcome |
|---|---|---|
| `skill-creator:skill-creator` | knowledge, tester | kept, used in every task |
| `cc-ai-dotnet:dotnet-tester`, `agent-skills:documentation-and-adrs` | tester, documentation | dropped by the user (D-17); the C# tests follow the present ones |
| `cc-ai-dotnet:dotnet-fundamentals`, `cc-ai-dotnet:dotnet-xmldocs`, `agent-skills:test-driven-development` | knowledge, documentation | stayed excluded: no C# production code but one doc comment |
| `cc-ai-dev:create-dev-spec`, `create-dev-plan`, `implement-dev-plan`, `cc-ai-dotnet:dotnet-dev`, `feature-dev:feature-dev` | workflow | stayed excluded (nested workflow) |
| `code-review` (bundled) | reviewer | used in Phase 5 |

## 6. Tasks

| Task | Result | Verifier |
|---|---|---|
| #1 Spec and template | `docs/specs/skill-done.md`, `report.md`; 5 tests red first | PASS |
| #2 Skill | `SKILL.md`, `references/report.md`, later `references/gaps.md`; 18 test cases red first | PASS, then a follow-up for two missing tests and two gaps in the text |
| #4 Scenarios | 18 for Done, 3 new ones for `shade-kit-implement`, fixtures in `order-export/done/`, `firstReplies` and commands in replies | with #3 |
| #3 Documentation | concept, README.md, CLAUDE.md, work packages, neighbouring specs | FAIL on one sentence of `tests/skills/README.md`; fixed |

**Scenarios** (own `claude -p` sessions, graded by agents that did not write the skill, last run of each scenario):

| | With skill | Without skill |
|---|---|---|
| `shade-kit-done` (18) | 137 of 137 | 117 of 137 |
| `shade-kit-implement`, new: 21 to 23 | 27 of 27 | 25 of 27 |

- **What the numbers are:** all 18 Done scenarios ran with the text after the second review; 2, 6, 16, and 18, and Implement 22 and 23, ran again after the last corrections. Implement 6, 12, and 18 ran once more after the change of that skill and passed. The other 17 of its scenarios did not.
- **Little difference:** in S2, S6, S10, S11, S14, and S17 the baseline passes everything too, because the templates explain much. The difference shows in S7 to S9, S12, and S16: ticking the box, offering to close with gaps, asking for an approval too early, closing the wrong feature.
- **What the rounds found:** the most useful finding was about a rule of this run. E-8 (where temporary files go) led agents to create empty folders and once to wait two minutes for input. E-11 (no temporary file) ended that.
- **Changed expectations:** most got stricter. Loosened, because more than one behaviour is right: S7 (a decision about the scope counts as a way back), S13 (a line after the question does not matter), and the wording for a ticked box.
- **Cost:** about 94 USD for all sessions, without the grading.

**Deviations from the mode:** the main agent made small corrections itself (after the verifiers, E-11, and D-30, D-31), with `skill-creator` loaded, except the first ones: single sentences in the README of the tests and in documents. All files were edited with the built-in tools, because Serena had no language server for C#.

## 7. Review

| Round | Report in `docs/reviews/` | Critical | Major | Minor | Info | Rework | Not acted on |
|---|---|---|---|---|---|---|---|
| 1 | `2026-12-26-feature-done-skill-uncommitted.md` | 0 | 5 | 6 | 4 | R-1 to R-5, F-6 to F-14 | F-15 |
| 2 | `…-uncommitted-round2.md` | 0 | 2 | 7 | 4 | R-6, R-7, G-3 to G-12 | G-13 (no change needed) |
| 3 | `…-uncommitted-round3.md` | 0 | 0 | 5 | 4 | H-1 to H-4, H-6 to H-8, DOD-06 | H-5, H-9 (D-30) |

- **Conformance:** round 1: 10 proven / 2 read-checked / 0 unproven. Round 2: 11 / 1 / 0. Round 3 covered only the last changes.
- **Reviewer:** a new subagent per round with the bundled skill `code-review`.
- **Most dangerous finding:** F-1. `phase enter done` takes the feature that is current at that moment, so a "Yes" could close another feature, for good. G-1 was its rest: a new review of the same feature went unnoticed. S16 and S18 show the fixed behaviour.
- **Not reviewed again (D-30):** the last corrections. Unit tests and six scenarios cover them.

## 8. Verify Before Committing

- `skills/shade-kit-done/SKILL.md`, steps 4 to 6: what you see before the approval, and what happens after your "Yes".
- `skills/shade-kit-implement/references/tasks.md`, "Work from the call" and "A call without a round": the largest change outside B7.
- `src/CreativeCoders.ShadeKit.Core/Templates/Resources/checks/definition-of-done.md`: DOD-06 is wider (D-31). Repositories that ran `init` before keep their old copy, also of `report.md`.
- `docs/shade-kit-initial-concept.md` §4.2 and §6.4: statements marked "Decided" changed (D-2, D-9, D-29).
- The question tool: run the skill once in an interactive session. The scenario sessions had none and used plain text.
- `docs/reviews/`: earlier review reports are not in the repository; decide whether to stage these three.

## 9. Open Items

- **H-5, deferred (D-30):** S17, and 22 and 23 of `shade-kit-implement`, also pass without the rule they are for, and some sentences have no unit test.
- **H-9, deferred (D-30):** a call that only marks a finding still gets the question about uncommitted changes.
- **Limits of the check before the closing:** a short time stays between check and call, and a change of content without a new file or step is not seen. An ID argument of `phase enter` would close the first gap (CLI change).
- When the feature is switched during the manual checks, the checklist writes one check run into the record of the other feature before the skill notices. Nothing is closed.
- No scenario covers an existing `report.md`, a missing template, an unreadable `config.json`, and, for `shade-kit-implement`, "not run" or a wanted change in the call, or work from the call in subagent mode.
- GitHub Copilot CLI, OpenAI Codex CLI, Google Antigravity, and Windows are untested (F-15).
- `SKILL.md` of `shade-kit-done` and `shade-kit-implement` have 23,585 and 23,694 of 24,000 bytes; further rules belong into `references/`.
- The next work package is B8 (`shade-kit-discuss`).

## 10. Final Verification

- **Build:** `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- **Tests:** 3244 passed, 0 failed, 0 skipped (2731 unit tests, 513 integration tests), run as two projects at the same time. Afterwards only `docs/` changed.
- **Smoke check:** `init` in a new repository writes `report.md` and `definition-of-done.md` byte for byte; `install --agent claude` into a temporary home delivers `shade-kit-done`, `shade-kit-implement`, and `shade-kit-checklist` byte for byte.
- **Files changed:** 59 (28 modified, 31 new, the three review reports and this report among them).

## 11. Skill-Invocation Log

Evidence: the verifiers read the transcripts of tasks #1 to #4. For the rework it is the order in the implementer's report.

- **Task #1:** [x] `skill-creator`, turn 1; first repository write in turn 7.
- **Task #2 and its follow-ups (E-1 to E-10, R-1 to R-5, F-6 to F-11, F-14):** [x] `skill-creator`, turn 1; first repository write in turn 8. The same session went on, so the skill stayed in its context.
- **Task #4 and its follow-ups:** [x] `skill-creator`, turn 3; first repository write in turn 7.
- **Task #3:** [x] `skill-creator`, turn 1; first repository write in turn 9.
- **R-6, R-7, G-3 to G-9, D-28, D-29:** [x] `skill-creator`, turn 1; first repository write in turn 11.
- **Corrections of skill texts by the main agent (after the second verifier, E-11, scenarios 18 and 23, D-30, D-31):** [x] `skill-creator`, before the first of them.
- **Corrections by the main agent before that:** [n/a] no skill text and no C# logic: one sentence in `tests/skills/README.md`, a doc comment, a test message, and numbers in documents.
- **Reviews 1 to 3:** [x] `code-review`, named in the briefs; the reports name it as their procedure.
