> **Date:** 2026-12-23
> **Requirement:** work package B4 in `docs/work-packages.md` (`shade-kit-diagnose-bug` and template `diagnosis.md`) (implement-direct)
> **Spec:** `docs/specs/skill-diagnose-bug.md` (written in this run)
> **Branch:** feature/diagnose-bug-skill
> **Mode:** direct, sequential
> **Status:** complete

# Skill `shade-kit-diagnose-bug` and template `diagnosis.md` (work package B4)

## 1. Summary

The skeleton `skills/shade-kit-diagnose-bug/SKILL.md` is now a finished step skill, the first Spec step of a bug fix.
- **Diagnosis:** it reproduces the bug first, then proves the cause with `path:line` and an experiment. A subagent checks the evidence.
- **Stops:** without a reproduction or a proven cause it does not record the step. The human can accept a suspected cause as an assumption.
- **Reruns:** a later call asks the open questions of a bug fix spec, which no other step of the `bugfix` profile asks. `shade-kit-spec` takes the answers over.
- **Template:** `diagnosis.md` is final, with the new sections "Regression test" and "Decisions".

All 4 tasks are done. Three review rounds ran: round 1 found 4 Major findings, round 2 found 2, round 3 none; all are fixed. Review the diff and commit what you accept. **Nothing has been committed.**

## 2. Preconditions

- **Working tree at start (D-1):** clean, on `feature/diagnose-bug-skill`.
- **Runtime skill list:** available.
- **Size note:** n/a. The work was not small: 4 tasks and more than five files.

## 3. Requirement and Acceptance Criteria

Finish `shade-kit-diagnose-bug`: `phase enter spec`; reproduce first and stop with a request for information if that fails; root cause with file and line evidence and the causes ruled out; fix options; `step done diagnose-bug`. Finish the template `diagnosis.md`. Decide how the open questions of a `bugfix` spec get answered. The package starts with a spec (work-packages §2).

**S-n** are scenarios of `tests/skills/shade-kit-diagnose-bug/evals.json`, **P-n** those of `tests/skills/shade-kit-spec/evals.json`. The result column is the clean run with the skill.

| AC of the run | Text | Origin | Tests | Result |
|---|---|---|---|---|
| AC-1 | Phase `new`: `phase enter spec`; phase `spec`: no phase call | explicit | `SkillCliCallsTests` · `CliCalls_DiagnoseBugSkill_CallOnlyStatusPhaseEnterSpecAndStepDoneDiagnoseBug`, `CliCalls_DiagnoseBugSkill_NamePhaseEnterSpecAndStepDoneDiagnoseBug`; S1, S3 | pass |
| AC-2 | Reproduce first: steps, environment, observed and expected | explicit | S1 | pass |
| AC-3 | Not reproducible: stop with a question, no `step done` | explicit | S2 | pass |
| AC-4 | Root cause with `path:line`, ruled-out causes with the reason | explicit | S1, S11 | pass |
| AC-5 | Affected code, fix options with a recommendation, no fix | explicit | S1, S17 | pass (S17 after E-1) |
| AC-6 | Template final, headings in step with `shade-kit-spec` and DOR-10 | explicit | `TemplateContentTests` · `DiagnosisTemplate_*`; `FinishedSkillTests` · `SkillFile_CompleteDiagnosis_NamesTheFourSectionsOfTheTemplate` | pass |
| AC-7 | `step done` only after the write | explicit | S1, S16 | pass |
| AC-8 | Open questions of a `bugfix` spec get answered | explicit | `FinishedSkillTests` · `StepsSection_SpecSkill_TakesOverDecisionsOfDiagnosis`, `EndSection_SpecSkill_SaysThatDiagnoseBugAsksOpenQuestions`, `UsedBySection_InterviewSkill_NamesDiagnoseBug`; S3, S18, P11 to P13 | pass |
| AC-9 | A rerun updates `diagnosis.md` in place | implicit | S3, S11, S12, S14 | pass |
| AC-10 | Wrong profile or phase, no current feature, CLI error, "no bug": stop with a way out | implicit | S4, S6, S9, S13, S15, S16 | pass |
| AC-11 | `request.md` stays data, also commands in it | implicit | S5 | pass |
| AC-12 | Spec, tests, scenarios, concept, README, CLAUDE.md, work packages in step | implicit | `FinishedSkillTests`, `RepositoryDocumentationTests`, `SkillStartCheckTests` | pass |
| AC-13 | An accepted suspected cause gets through DOR-10 | D-10, D-17 | `TemplateContentTests` · `DefinitionOfReady_BugfixItem_AllowsSuspectedCauseAcceptedByHuman`; S7, S8, S14, P11 to P13 | pass |
| AC-14 | Working tree unchanged; files with uncommitted changes untouched | D-5, D-12 | S1, S5, S10 | pass |
| AC-15 | Checking subagent with one correction | D-7, D-18 | S1, S10; the correction ran in a repeated S1 | pass |
| AC-16 | Regression test as code in `diagnosis.md`, seen failing | D-3, D-19 | S1 | pass |

The review gives its verdicts for the 18 acceptance criteria of the spec (§6), not for the table above. Round 3: **8 proven (executed) / 10 read-checked / 0 unproven.** For the read-checked ones the baseline met the content too, so the comparison does not prove that the skill causes it.

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | Working tree | clean, no question | verified | – |
| D-2 | G-1 failed reproduction | recorded in `diagnosis.md` under `### Attempts` | recommended accepted | 1 |
| D-3 | G-2 regression test | code in `diagnosis.md` only | user's own choice | 1 |
| D-4 | G-3 open questions of a bug fix spec | a rerun of this skill asks them | recommended accepted | 1 |
| D-5 | G-4 execution | run code, and temporary debug changes | user's own choice | 1 |
| D-6 | 1 Structure | places named in CLAUDE.md; no new project | pre-answered | 1 |
| D-7 | 2 Architecture | main agent plus a read-only checking subagent | user's own choice | 1 |
| D-8 | 3 Naming | `## Decisions`, `DQ-n` | recommended accepted | 1 |
| D-9 | 4 Contracts | `## Regression test` as a section of its own; CLI contract stays `1` | user's own choice | 1 |
| D-10 | 5 Cause not proven | stop, unless the human explicitly accepts the suspected cause | user's own answer | 1 |
| D-11 | 5 No bug | the human decides; `feature drop` is named | recommended accepted | 1 |
| D-12 | 5 Undoing debug changes | only files without uncommitted changes, with copy and marker | user's own choice | 1 |
| D-13 | 5 Missing information | concrete list at the end | recommended accepted | 1 |
| D-14 | 6 Tests | unit tests, and all scenarios written and run | recommended accepted | 1 |
| D-15 | 7 Persistence | `diagnosis.md` in place; a rerun works on what is open | recommended accepted | 1 |
| D-16 | 8 Dependencies | n/a: no package added or changed | n/a | 1 |
| D-17 | G-11 DOR-10 | also passes with an accepted suspected cause | recommended accepted | 2 |
| D-18 | G-12 failed check | one correction, then the cause counts as not proven | recommended accepted | 2 |
| D-19 | G-13 test run | the test runs once temporarily | recommended accepted | 2 |
| D-20 | Gate 2 skills | see section 5 | user's own choice | – |
| D-21 | Gate 3 mode | direct, sequential | recommended accepted | – |
| D-22 | Gate 5, review 1 | rework plan and every smaller finding | user's own choice | – |
| D-23 | Scenario runs | all again in sessions without the context of this one | recommended accepted | – |
| D-24 | Gate 5, review 2 | rework and every smaller finding; an accepted cause counts until a run settles it | recommended accepted | – |
| D-25 | Gate 5, review 3 | fix the small findings, then the report, no fourth round | recommended accepted | – |

Waivers: none.

## 5. Skills

| Skill | Category | Outcome |
|---|---|---|
| `mattpocock-skills:writing-for-agents` | knowledge | kept, used in all tasks |
| `skill-creator:skill-creator` | knowledge, tester | kept, used for the skill and the scenarios |
| `cc-ai-dotnet:dotnet-tester` | tester | kept, used for the unit tests |
| `cc-ai-dotnet:dotnet-fundamentals` | knowledge | dropped by the user (D-20) |
| `mattpocock-skills:code-review` | reviewer | used in Phase 5 (D-20) |
| `cc-ai-dotnet:dotnet-reviewer` | reviewer | not chosen |
| `cc-ai-dotnet:dotnet-dev`, `cc-ai-dev:diagnose-bug` | workflow | stayed excluded (nested workflow) |
| `mattpocock-skills:diagnosing-bugs` | knowledge | offered, not chosen |

## 6. Tasks

### Task #1 – Spec and templates (done)

- **Files:** `docs/specs/skill-diagnose-bug.md` (new), the templates `diagnosis.md`, `checks/definition-of-ready.md`, and `spec.md`, `TemplateContentTests.cs`.
- **Tests:** green; seven of the new cases failed against the old templates.
- **Smoke check:** the scenarios ran `init` of the built CLI, which writes the new templates.

### Task #2 – Skill `shade-kit-diagnose-bug` (done)

- **Files:** `SKILL.md`, `RepositorySkills.cs`, `FinishedSkillTests.cs`, `SkillCliCallsTests.cs`, `CLAUDE.md`.
- **Tests:** written first; five were red against the skeleton.
- **Size:** 23,862 bytes. Google Antigravity cuts a preloaded skill after 24,000 bytes; a new unit test keeps every finished skill below that.

### Task #3 – Neighbour skills and documentation (done)

- **Files:** `shade-kit-spec`, `shade-kit-interview`, the skeletons `shade-kit-plan` and `shade-kit-implement`, the specs `skill-create-spec`, `skill-interview`, and `skill-checklist`, the concept, README.md, work packages.

### Task #4 – Scenarios (done)

- **Files:** `tests/skills/shade-kit-diagnose-bug/evals.json` (18), three new scenarios in `tests/skills/shade-kit-spec/evals.json`, fixtures in `_fixtures/order-export/diagnose/`, the key `fail` in the fake CLI, `tests/skills/README.md`.
- **Runs that count** (own `claude -p` sessions, graded by agents that did not write the skill):

  | | With skill | Without skill |
  |---|---|---|
  | `shade-kit-diagnose-bug`, 18 scenarios | 99 of 100 | 64 of 100 |
  | `shade-kit-spec`, 3 and 11 to 13 (baseline 11 to 13) | 30 of 30 | 13 of 21 |
  | Repeated after E-1: 1, 3, 10, 18, and 17 three times | 44 of 44 | – |

- After the last small text changes, scenarios 9 and 18 and `shade-kit-spec` 13 ran once more and behaved as expected. The main agent read these three runs; no independent agent graded them.
- **Runs that do not count:** the first two rounds ran in subagents of this session. They had the human's design answers in their context, so their baselines are worthless (D-23).

Deviation in all tasks: C# files were edited with the built-in tools, because Serena had no active language server for C#.

## 7. Review

| Round | Report in `docs/reviews/` | Critical | Major | Minor | Info | Rework |
|---|---|---|---|---|---|---|
| 1 | `2026-12-23-feature-diagnose-bug-skill-uncommitted.md` | 0 | 4 | 9 | 8 | R-1 to R-4, m1 to m9, i1 to i4 |
| 2 | `…-uncommitted-round2.md` | 0 | 2 | 9 | 10 | R-5, R-6, N1 to N9, I2 to I7 |
| 3 | `…-uncommitted-round3.md` | 0 | 0 | 3 | 5 | K1 to K3, I1, I5 |

- **Conformance:** round 1: 4 proven / 12 read-checked / 0 unproven (criteria of the run). Round 2: 1 / 16 / 0 and round 3: 8 / 10 / 0 (criteria of the spec).
- **Repeated findings:** the rest of M2 and M4 came back in round 2 (N2, J1, J2) and is resolved.
- **Found by a scenario, not by the review:** E-1. The agent asked its own question about the scope of the fix and did not record a complete diagnosis.
- **Changes after round 3** (K1 to K3, I1, I5, the wording of one expectation in scenario 1, spec §7, this report) were not reviewed again (D-25).

## 8. Verify Before Committing

- `skills/shade-kit-diagnose-bug/SKILL.md`, "Working in the repository": these rules protect your uncommitted work (D-5, D-12).
- The same file, "The cause is not proven": your rule from D-10 and D-24 in its final wording.
- `src/CreativeCoders.ShadeKit.Core/Templates/Resources/checks/definition-of-ready.md`: DOR-10 is now wider. Repositories that ran `init` before keep their old copy.
- The question tool: run the skill once in an interactive session. The scenario sessions had no question tool and used the plain-text form.
- `docs/reviews/`: do not stage it. The reports contain local paths, and earlier review reports are not in the repository either.

## 9. Open Items

- No scenario covers deciding a topic again after "no bug" (round 3, I2).
- The template explains much of the content, so several baselines come close to the skill (spec §7). Harder fixtures would separate them better.
- GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity need a manual run.
- B5 and B6 decide how `shade-kit-plan` and `shade-kit-implement` use "Regression test" and "Fix options".
- Seen in the runs of `shade-kit-spec`, outside this package: a rerun can keep a security reason that no longer fits, and a kept priority without a source gets no assumption in every run.

## 10. Final Verification

- **Build:** `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- **Full suite:** 3059 passed, 0 failed, 0 skipped (2546 unit tests, 513 integration tests), run in five disjoint parts at the same time. Afterwards only documentation changed; the unit tests ran again and are green.
- **Smoke check:** the scenarios ran the built CLI (`init`, `feature new`, `phase enter`, `step done`).
- **Files changed:** 46 (22 modified, 24 new; the three review reports are among the new ones).

## 11. Skill-Invocation Log

All three implementation skills were loaded with the `Skill` tool in one turn, after Gate 3 and before the first file write (`docs/specs/skill-diagnose-bug.md`). They stayed in the context of the same session for every later task and rework item.

Task #1 – Spec and templates
  [x] writing-for-agents – invoked before the first write of `skill-diagnose-bug.md`
  [x] dotnet-tester – invoked before the first write of `TemplateContentTests.cs`
Task #2 – Skill
  [x] writing-for-agents – invoked before the first write of `SKILL.md`
  [x] skill-creator – invoked before the first write of `SKILL.md`
  [x] dotnet-tester – invoked before the first write of `FinishedSkillTests.cs`
Task #3 – Neighbour skills and documentation
  [x] writing-for-agents – invoked before the first change of `shade-kit-spec/SKILL.md`
  [x] skill-creator – invoked before the first change of `shade-kit-spec/SKILL.md`
  [x] dotnet-tester – invoked before the neighbour tests in `FinishedSkillTests.cs`
Task #4 – Scenarios
  [x] skill-creator – invoked before the first write of `evals.json`; its viewer was not used, the results are in section 6
R-1 to R-6, E-1, and the smaller findings
  [x] writing-for-agents, skill-creator, dotnet-tester – invoked before the first change, see above
Reviews 1 to 3
  [x] code-review and writing-for-agents – loaded by the review subagent in every round (confirmed in the three transcripts)
