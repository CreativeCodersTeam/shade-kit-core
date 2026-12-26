> **Date:** 2026-12-26
> **Requirement:** work package B6 in `docs/work-packages.md` (`shade-kit-implement`, template `verification.md`) (implement-direct)
> **Specs:** `docs/specs/skill-implement.md`, `docs/specs/skill-simplify.md` (written in this run)
> **Branch:** feature/implement-skill
> **Mode:** one implementer subagent per task, one after the other; the main agent verified every task (D-38)
> **Status:** complete

# Skill `shade-kit-implement` (work package B6)

## 1. Summary

The skeleton `skills/shade-kit-implement/SKILL.md` is now a finished step skill. It turns an approved plan into reviewed code with evidence.

- **Tasks:** one after the other, proving tests first and seen red. The human chooses per call whether the main agent or one subagent per task writes the code. A task that stays red goes to the human, who can accept "Not done"; its code and tests then go back to the state before the task.
- **Loop:** implement → simplify (new helper `shade-kit-simplify`) → one independent review per round. After three blocking rounds, and for the findings that do not block, the human decides.
- **Verification:** quality commands against the baseline, coverage and threshold, every acceptance criterion, manual check items the agent never ticks. The template `verification.md` is final.
- **CLI:** `config.json` has the new key `simplifySkill`.

All 7 tasks are done. Three review rounds ran: 5 Major findings, then 1, then none; no Critical. Review the diff and commit what you accept. **Nothing has been committed.** The helper has its own report: `docs/implementation/skill-simplify.md`.

## 2. Preconditions

- **Working tree at start (D-1):** clean, on `feature/implement-skill`.
- **Runtime skill list:** available.
- **Size note:** n/a. The work was not small: 7 tasks, one new skill, a CLI change.

## 3. Requirement and Acceptance Criteria

Finish `shade-kit-implement` and the template `verification.md` as B6 describes, and decide how simplify runs, how coverage is read, where the threshold is checked, and how a red baseline is judged. During the clarification the human added a helper skill `shade-kit-simplify` and a `config.json` key for it.

**S-n** are scenarios of `tests/skills/shade-kit-implement/evals.json`, **P-n** those of `tests/skills/shade-kit-simplify/evals.json`. "Proven" means that a reviewer broke the text or code in a copy and saw a unit test turn red; what an agent does with the text is shown by the recorded scenarios only.

| AC | Text | Origin | Tests | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | Task by task with proving tests, ticked in `plan.md`; "Not done" is skipped | explicit | S1, S2, S12, S18, S20 | pass | read-checked |
| AC-2 | `bugfix`: regression test first, seen red, recorded; a manual `T-001` has both results | explicit | `VerificationTemplate_Guidance_NamesRegressionTestBeforeAndAfter`; S3, S4 | pass | proven (executed) |
| AC-3 | Loop implement → simplify → review; three blocking rounds lead to a question | explicit | `StepsSection_ImplementSkill_LoadsSimplifyBeforeReview`; S5, S6, S16, S17 | pass | proven (executed) |
| AC-4 | Rounds and commands stand in `verification.md` | explicit | `VerificationTemplate_Guidance_NamesModeReportAndBlockingOfARound`, `VerificationTemplate_CommandsTable_HasBaselineColumn`; S1, S5 | pass | proven (executed) |
| AC-5 | Verification: commands, criteria, coverage, manual items | explicit | `VerificationTemplate_Guidance_*`; S1, S7, S8, S18 | pass | proven (executed) |
| AC-6 | A spec change is decided by the human and recorded as a deviation | explicit | `UsedBySection_InterviewSkill_NamesImplement`; S9 | pass | proven (executed) |
| AC-7 | Template `verification.md` is final | explicit | `VerificationTemplate_TopComment_HasNoSkeletonBanner`, `VerificationTemplate_Headings_AreTheFixedSectionsInOrder` | pass | proven (executed) |
| AC-8 | `step done implement-dev-plan` at the end | explicit | `CliCalls_ImplementSkill_*`; S1, S10 | pass | proven (executed) |
| AC-9 | The four open decisions of B6 are made | explicit | spec §8 (D-2, D-3, D-4, D-12) | – | read-checked |
| AC-10 | Specs exist | implicit | `SkillStartCheckTests` | pass | read-checked |
| AC-11 | Form of a finished skill, below 24,000 bytes | implicit | `FinishedSkillTests`, `SkillStartCheckTests`, `SkillCliCallsTests` | pass | proven (executed) |
| AC-12 | Scenario tests with a baseline | implicit | 20 + 7 scenarios | section 6 | read-checked |
| AC-13 | Documentation agrees | implicit | `RepositoryDocumentationTests` | pass | proven (executed) |
| AC-14 | Quality bar not lowered, no commit | implicit | S1, S12, S20 | pass | read-checked |
| AC-15 | Helper `shade-kit-simplify` | decision D-12 | `CliCalls_SimplifyHelper_MakesNoStateChangingCall`, `UsedBySection_SimplifyHelper_NamesImplement`; P1 to P7 | pass | proven (executed) |
| AC-16 | `simplifySkill` in `config.json` | decision D-28 | `ShadeKitConfigTests`, `ShadeKitConfigReaderTests`, `ShadeKitStructureWriterTests`, `InitStructureTests` | pass | proven (executed) |
| AC-17 | Simplify skill of each agent with an official source | decision D-28 | `docs/agent-capabilities.md`, row 12 | – | read-checked |

Conformance of review rounds 1 and 2: 11 proven / 6 read-checked / 0 unproven. Round 3 covered only the last changes.

## 4. Decisions

The reasons are in §8 of the specs.

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | Working tree | clean, no question | verified | – |
| D-2 | G-2 coverage | from the output, else the report file, else "not measured: <reason>" | recommended accepted | 1 |
| D-3 | G-3 threshold | below it the skill asks | user's own choice | 1 |
| D-4 | G-4 red baseline | recorded; the human decides about old failures | recommended accepted | 1 |
| D-5 | G-9 findings | Critical is fixed; the human chooses among the rest | recommended accepted | 1 |
| D-6 | G-11 spec change | the human decides; never `step done create-dev-plan` | recommended accepted | 1 |
| D-7 | G-14 uncommitted changes | a hint without a file list, then a question | user's own answer | 1 |
| D-8 | G-15 packages | only what the plan names | recommended accepted | 1 |
| D-9 | 1 Structure, split | one pull request | recommended accepted | 1 |
| D-10 | 1 Structure, size | `SKILL.md` plus `references/` | user's own choice | 1 |
| D-11 | 2 Architecture, who builds | the human chooses: main agent, or one subagent per task, always one after the other | user's own answer | 1 |
| D-12 | 2 Architecture, simplify | new helper `shade-kit-simplify` | user's own answer | 1 |
| D-13 | 3 Naming, slugs | `skill-implement`, `skill-simplify`; two specs, two reports | recommended accepted | 1 |
| D-14 | 3 Naming, references | one file per topic, kebab-case | recommended accepted | 1 |
| D-15 | 4 Contracts, CLI calls | like `shade-kit-plan` | recommended accepted | 1 |
| D-16 | 4 Contracts, `verification.md` | shape of the fixtures plus the column "Baseline" | recommended accepted | 1 |
| D-17, D-18 | 4 Contracts, simplify | the four scopes of the review; block `## Simplify result` | recommended accepted | 1 |
| D-19 | 5 Errors, red task | one second attempt, then the human | recommended accepted | 1 |
| D-20 | 5 Errors, three rounds | go on, mark, or stop | recommended accepted | 1 |
| D-21 | 5 Errors, simplify | undo only its own change | recommended accepted | 1 |
| D-22 | 5 Errors, CLI | table with ways out | recommended accepted | 1 |
| D-23 | 6 Tests, unit | as proposed, without a test for the `references/` files | user's own choice | 1 |
| D-24 | 6 Tests, scenarios | all written and run | user's own choice | 1 |
| D-25 to D-27 | 7 Persistence | artifacts are the state; a finished step leads to a question; the mode is asked per call | recommended accepted | 1 |
| D-28 | 2 Architecture, chain | skill of the call → `simplifySkill` → the agent's own → own rules | user's own choice | 2 |
| D-29 | 2 Architecture, session | simplify runs in the caller's session | recommended accepted | 2 |
| D-30, D-31 | Round 3 | go on; `simplifySkill` behaves like `reviewSkill` | recommended accepted | 3 |
| D-32 to D-34 | Places, test names, `plan.md` | as CLAUDE.md and the plan template say | pre-answered | – |
| D-35 | 8 Dependencies | n/a: no package added or changed | n/a | – |
| D-36 | Gate 2, skills | section 5 | user's own choice | – |
| D-37, D-38 | Gate 3 | tasks confirmed; a subagent per task, the main agent verifies | user's own answer | – |
| D-39 | "Not done" and its red test | test stays; replaced by D-41 | recommended accepted | – |
| D-40 | Gate 5, review 1 | rework R-1 to R-4 | recommended accepted | – |
| D-41 | Gate 5, review 1 | "Not done": code and tests go back | user's own choice | – |
| D-42, D-43 | Gate 5, review 1 | all offered minor findings; the rules E-n confirmed | user's own choice | – |
| D-44 to D-46 | Gate 5, review 2 | R-5; groups A to D; only affected scenarios run again | recommended accepted | – |
| D-47 | Gate 5, review 3 | fix the last four points, no fourth review | recommended accepted | – |

Waivers: none.

## 5. Skills

| Skill | Category | Outcome |
|---|---|---|
| `skill-creator:skill-creator` | knowledge, tester | kept |
| `cc-ai-dotnet:dotnet-tester` | tester | kept |
| `cc-ai-dotnet:dotnet-xmldocs` | documentation | kept |
| `cc-ai-dotnet:dotnet-fundamentals`, `agent-skills:source-driven-development`, `agent-skills:test-driven-development` | knowledge | not chosen by the user (D-36) |
| `cc-ai-dev:code-design` | knowledge | stayed excluded: one additive field |
| `cc-ai-dev:create-dev-*`, `implement-dev-plan`, `cc-ai-dotnet:dotnet-dev`, `feature-dev:feature-dev` | workflow | stayed excluded (nested workflow) |
| `code-review` (bundled) | reviewer | used in Phase 5 |

## 6. Tasks

| Task | Result |
|---|---|
| #1 Config key `simplifySkill` | `ShadeKitConfig`, `ShadeKitConfigReader`, spec `cli-init-command`. Two reader theories were merged and renamed (`Read_SkillField_*`, `Read_SkillFieldWrongType_*`), because the analyzer rejects identical test methods (S4144). |
| #2 Specs | `skill-implement`, `skill-simplify`, name list in `skill-start-check`. |
| #3 Template `verification.md` | final; 6 of 7 new tests were red on the skeleton, the one for the headings was already green. |
| #4 Helper `shade-kit-simplify` | see its report. |
| #5 Skill `shade-kit-implement` | `SKILL.md` and `references/tasks.md`, `subagent-brief.md`, `review-loop.md`, `verification-run.md`. |
| #6 Scenarios | below. |
| #7 Documentation | concept, README.md, CLAUDE.md, work packages, neighbouring specs. |

**Scenarios** (own `claude -p` sessions, graded by agents that did not write the skill, one run per scenario and configuration):

| | With skill | Without skill |
|---|---|---|
| `shade-kit-implement` (20) | 189 of 189 | 111 of 189 |
| `shade-kit-simplify` (7) | 44 of 44 | 21 of 44 |

- **What these numbers are:** the last run of each scenario. All ran on the state before the second rework; S4, S9, S12, S14, S15, S18 to S20, P6, and P7 ran again after it (S18 to S20 also without the skill). Nothing ran after the four last fixes (D-47).
- **Earlier rounds** led to the rules E-1 to E-13. The most serious finding was untrue evidence in `verification.md`: an example of the template entered as a run (S4), and a wrong statement about the reviewer (S1). The graders of the later rounds found no untrue statement in that file.
- **Changed expectations:** most got stricter. Loosened, each because it contradicted the fixture or a decision: S6 (an early question about a finding no change can clear), S12 (place of the host name; later adapted to D-41), S15 (`pip --version` is no installation), P1 (option list after the question), P3 (a harmful change that is not applied at all).
- **Little difference:** S5, S8, S10, S13, S14, and S17 hardly separate the two configurations in substance; the template and the CLI output explain much, and many baselines fail an expectation only because of the form of the CLI calls.

**Deviations from the mode:** the main agent made small text fixes itself (D-39, after scenario round 2, after the first rework, D-47). All files were edited with the built-in tools, because Serena had no language server for C#.

## 7. Review

| Round | Report in `docs/reviews/` | Critical | Major | Minor | Info | Rework | Not acted on |
|---|---|---|---|---|---|---|---|
| 1 | `2026-12-26-feature-implement-skill-uncommitted.md` | 0 | 5 | 12 | 6 | MA1 to MA5, MI1 to MI12, I4 to I6 | I1, I3 (no change needed); I2 is covered by section 6 |
| 2 | `…-uncommitted-round2.md` | 0 | 1 | 9 | 3 | MA6, MI13 to MI21, I7 to I9 | – |
| 3 | `…-uncommitted-round3.md` | 0 | 0 | 2 | 1 | MI22, MI23, I10, and a remark about ignored files | – |

- **Reviewer:** a new subagent per round with the bundled skill `code-review`. Repeated findings: none.
- **MA6** was the most dangerous one: from a subfolder the saved state was incomplete, and "Not done" could have deleted uncommitted work of earlier tasks. S20 shows the fixed behaviour.
- **Not reviewed again (D-47):** the last four fixes. The main agent read them, and all tests pass.

## 8. Verify Before Committing

- `skills/shade-kit-implement/references/tasks.md`: the restore after "Not done" deletes and overwrites files. It ran in S12, S18, and S20, on macOS only.
- The rules added during the run (§8 of both specs, E-n and R-n), above all E-4 (early question about a Critical finding) and E-7 (who left a failure).
- `docs/specs/skill-start-check.md` also corrects an older statement about `shade-kit-status` that has nothing to do with B6.
- One walk-through with the real question tool: the scenario sessions have none.

## 9. Open Items

- GitHub Copilot CLI, OpenAI Codex CLI, Google Antigravity, Windows, PowerShell, and Git LFS are untested.
- No scenario covers: only `.shadekit/` changed, an empty change set, a bug fix whose fix is "Not done", a baseline that was not run, two uncleared regression rounds, or the four last fixes.
- Agents bundle `version --json` with the next call, so a wrong contract would not stop that call. This concerns the start-check block of all skills.
- `SKILL.md` has 22,891 of 24,000 bytes; further rules belong into `references/`.
- A repository that ran `init` before keeps its own `verification.md` template.

## 10. Final Verification

- **Build:** `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- **Tests:** 2637 unit tests and 513 integration tests passed, 0 failed, 0 skipped.
- **Smoke-check:** `init` in a new repository writes `simplifySkill` as the last field and the template byte for byte; `install --agent claude` into a temporary home delivers all skills with their `references/` byte for byte.

## 11. Skill-Invocation Log

Evidence: the implementer's report names each load before its first file write. The main agent did not check the transcripts themselves.

- **Task #1:** [x] `dotnet-tester`, [x] `dotnet-xmldocs`: turn 1, first write in turn 7.
- **Task #2:** [x] `skill-creator`: before the first write of `skill-implement.md`.
- **Task #3:** [x] `dotnet-tester`: before the first edit.
- **Task #4:** [x] `skill-creator`, [x] `dotnet-tester`: before the first write.
- **Task #5:** [x] `skill-creator`, [x] `dotnet-tester`: before the first write (`RepositorySkills.cs`).
- **Task #6:** [x] `skill-creator`: before the first write; the fixes after round 1: [x] `skill-creator`, [x] `dotnet-tester`.
- **Task #7:** [x] `skill-creator`: before the first write.
- **R-1 to R-4, R-5 and groups A to D:** [x] `skill-creator`, [x] `dotnet-tester`: before the first write.
- **Small fixes by the main agent (section 6):** [n/a] no C# code and no new skill; single sentences in files the implementers wrote with the skills loaded.
