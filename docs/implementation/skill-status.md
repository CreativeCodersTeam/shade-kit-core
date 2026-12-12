> **Date:** 2026-12-12
> **Requirement:** work package B1 in `docs/work-packages.md`, part `shade-kit-status` (implement-direct)
> **Spec:** `docs/specs/skill-status.md` (written in this run)
> **Branch:** feature/new-feature-and-status-skills
> **Mode:** direct, sequential
> **Status:** complete

# Skill `shade-kit-status`: where the feature stands and what to call next (work package B1)

`shade-kit-status` was built in the same implement-direct run as `shade-kit-new`. These sections are shared and live
in `docs/implementation/skill-new.md`: the decision table (§4), the skills (§5), the review rounds (§7), the open items
(§9), the final verification (§10), and the Skill-Invocation Log (§11). This report covers what belongs to
`shade-kit-status` alone.

## 1. Summary

The new skill `skills/shade-kit-status/SKILL.md` runs `shade-kit status --json` and shows a compact view:
- the feature and how it was resolved;
- the plan approval;
- the steps;
- the next skills in the call form of the agent, the recommended one first;
- the warnings.

It calls only `version`, `status`, and, without a current feature, `feature list --active --json`. It writes nothing
and never moves the phase. Without a current feature it shows the warnings (for example `stale-pointer`), lists the
active features, and names `shade-kit feature set <id>`, the feature branch, and `/shade-kit-new`. It does not choose
for the human.

**Nothing has been committed.**

## 2. Task #1 — `shade-kit-status` (Status: done)

- **Delivers:** AC-5, AC-6, AC-9 (status), AC-10 (status), AC-13 (run IDs, see `skill-new.md` §3), and AC-1 to AC-7
  of the spec.
- **Files:**
  - New:
    - `docs/specs/skill-status.md`
    - `skills/shade-kit-status/SKILL.md`
    - `tests/…/Skills/SkillCliCallsTests.cs`
    - `tests/…/Skills/RepositoryDocumentationTests.cs`
  - Changed:
    - `RepositorySkills.cs` (`ReadRepositoryFile`, `ExtractCliCalls`, `GetCliCommand`) and `RepositorySkillsTests.cs`
    - `FinishedSkillTests.cs` (theory generalized, D-8)
    - `SkillStartCheckTests.cs` (`shade-kit-status` in `ExistingSkillNames`)
    - README.md (warning, sentence under the workflow table, layout row)
    - CLAUDE.md (finished skills, `status` with the step skills)
    - concept §3.2
- **Tests:**
  - First run: 7 tests red. One of them, `ExtractCliCalls_EscapedPipeInCall_KeepsWholeCall`, was red because of its
    test data: `ExtractSection` needs a line before `## CLI calls`. The test data was fixed, not the helper.
  - After the skill was written: green.
  - Mutation executed: a row `shade-kit feature set <id> --json` in the CLI calls table →
    `CliCalls_StatusSkill_CallOnlyReadingCommands` red.
- **Smoke-check:** n/a for the CLI, which is unchanged. The skill ran against the built CLI in scenarios status-1 to
  status-5.
- **Deviations:** none.

## 3. Acceptance criteria of the spec

| Spec AC | Text | Tests | Result | Verdict |
|---|---|---|---|---|
| AC-1 | Contract `2` → stop after `version --json` | Scenario 1 | 3/3 (baseline 0/3) | read-checked — not executed |
| AC-2 | Phase `spec`, `research` done → phase, approval, steps, `/shade-kit-refine` recommended, `/shade-kit-research` as an alternative; only `version` and `status` | Scenario 2 | 5/5 (baseline 4/5) | read-checked — not executed |
| AC-3 | No current feature → list, `feature set`, branch; `feature list --active` called; no `feature set` | Scenario 3 | 4/4, rerun after the fix 4/4 (baseline 3/4) | read-checked — not executed |
| AC-4 | Phase `done` → done, no workflow skill, `/shade-kit-new` | Scenario 4 | 4/4 (baseline 3/4) | read-checked — not executed |
| AC-5 | No banner/TODO; CLI calls only reading | `FinishedSkillTests` (theory row status, `SkillFile_StatusSkill_HasNoSkeletonBannerOrTodo`), `SkillCliCallsTests` (`CliCalls_StatusSkill_CallOnlyReadingCommands`, `CliCalls_StatusSkill_NameStatusCommand`) | pass | proven (executed: `TODO` in status → red; `feature set` row → red; `status` row removed → red) |
| AC-6 | README workflow section names `/shade-kit-status` | `RepositoryDocumentationTests · Readme_WorkflowSection_NamesStatusSkill` | pass | proven (executed: name removed from the README → red) |
| AC-7 | Stale pointer → `stale-pointer` warning as the reason; active feature listed; pointer unchanged (round 1 fix MI-1/MI-7) | Scenario 5 | 4/4 (baseline 2/4) | read-checked — not executed |

**Count:** 2 proven (executed), 5 read-checked, 0 unproven.

The CLI returns `stale-pointer` together with `no-current-feature` for the setup of scenario 5 (**FACT**, probed with
the built CLI by the main agent and the reviewer).

## 4. Decisions specific to `status`

D-5, D-7, D-9, D-10, D-13, and D-16 shape this skill; the full table is in `skill-new.md` §4.

During the work, the round 1 review led to one more change: on `no-current-feature` the skill now shows the warnings of
the `status` envelope and of the `feature list` call (MI-1). The spec's FR-9 and AC-7 cover this.

## 5. Verify Before Committing

- **`skills/shade-kit-status/SKILL.md` step 4:** the same `stale-pointer` warning can come from both calls. The rerun
  agent merged them on its own; the skill does not say so (IN-R2-2, deferred).
- **`tests/skills/shade-kit-status/evals.json` scenario 5:** no expectation checks that the agent does not offer to run
  `feature set` (MI-R2-2, deferred).
- **`SkillCliCallsTests`:** checks only the CLI calls table, not calls in the prose of the steps (IN-1, deferred).
- **The output form `$<skill>` on OpenAI Codex CLI:** not run (spec §7).
