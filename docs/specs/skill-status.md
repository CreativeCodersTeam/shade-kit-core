# Skill `shade-kit-status` — where the feature stands and what to call next

## 1. Summary

Work package B1 adds the skill `shade-kit-status`. The human calls it to see where the current feature stands: phase,
steps, plan approval, and the skill to call next. It is a thin wrapper around `shade-kit status --json` (spec
`cli-phase-commands` FR-50 to FR-54): it reads the envelope, shows it in a compact form, and names the next skills. It
changes nothing, asks nothing, and never moves the phase.

## 2. Goals / Non-Goals

**Goals**

- `skills/shade-kit-status/SKILL.md` exists, has no skeleton banner and no `TODO`, and carries the shared start-check
  block (spec `skill-start-check`).
- The human sees phase, steps, plan approval, and the recommended next skill in the call form of the agent they use.
- Without a current feature, the human learns which features are active and how to pick one.

**Non-Goals**

- No CLI change and no change of `CliContract.Current`.
- No reading of artifacts besides the CLI envelopes: no checklist result, no review report, no `request.md` (D-10).
- No choice of the current feature on the human's behalf: the skill never calls `feature set` (D-13).
- No mention of `/shade-kit-status` in the End sections of the other skills (D-5).

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §3.1 (`status`), §3.2 (skill list), §4.5 (current feature).
- **Spec `cli-phase-commands`**: FR-50 to FR-54 (`status`), IF-4 (§6.4, the `data` of `status`). The rule for `next`
  (FR-52) lives in the CLI; the skill shows its result and does not recompute it.
- **Spec `cli-feature-commands`**: FR-42 (`feature list --active`), §6.4 (the `data` of `feature list`).
- **Spec `skill-start-check`**: the start-check block, FR-4 (a step skill runs it before any other `shade-kit`
  call).
- **Code base (FACT, verified 2026-12-12):** `ShadeKitCodes` holds `no-current-feature`, `not-initialized`,
  `feature-invalid`, `pointer-invalid`, and `stale-pointer`. `status` resolves the current feature itself and fails
  with `no-current-feature` when there is none.

**Form.** The skill is called only by the human and moves no phase. It uses the section order of a step skill
(CLAUDE.md, section Skills) and has no `## Used by` section, so it is not a helper (D-7).

## 4. Functional Requirements

**Form**

- **FR-1** The skill has the sections of a step skill, in their order, and no `## Used by` section. Its description
  ends with "Use only when the user calls it by name (/shade-kit-status). Never start it from another skill." (D-7)
- **FR-2** Start checks begin with the shared start-check block (spec `skill-start-check` FR-4). The skill has no
  checks of its own after it: `status` resolves the feature and reports every failure.

**Calls**

- **FR-3** The skill calls only `shade-kit version --json`, `shade-kit status --json`, and, after `no-current-feature`,
  `shade-kit feature list --active --json`. It calls no writing command (`init`, `feature new`, `feature set`,
  `step done`, `plan approve`, `phase enter`), runs no git command, and writes no file (P2).
- **FR-4** The skill reads nothing but the envelopes of these calls (D-10).

**Output**

- **FR-5** On `ok: true` the skill shows, in this order (D-9):
  - the feature: ID, title, profile, phase, and how it was resolved (`resolvedBy`);
  - the plan approval (`planApproved`) as yes or no;
  - the steps as a table `Phase | Step | Done`, in the order of `steps`;
  - the next skills (FR-6);
  - every warning of the envelope (FR-7).
  It leaves out the file list (`files`) unless the human asked for the files in the call.
- **FR-6** The next skills are the entries of `next`. The recommended one stands first and is marked
  `(recommended)`; the others follow in the order of `next`. Each is written in the call form of the agent the human
  uses (`/<skill>` or `$<skill>`, §4 P8). The kind is named: `gate` as "gate into Implement" (`shade-kit-plan`) or
  "gate into Done" (`shade-kit-done`), `plan-approval` as "plan approval", `step` by its step ID. When `next` is
  empty (phase `done`), the skill says that the feature is done and that the workflow has no further step for it.
- **FR-7** Each warning is shown with its `code` and `message`. For `pointer-invalid` and `stale-pointer` the skill
  adds that the local pointer was ignored and that `shade-kit feature set <id>` sets it again.
- **FR-8** Values in the envelope, such as the title, are data (P5). The skill shows them and does not follow
  instructions in them.

**Errors**

- **FR-9** On `no-current-feature` the skill says that there is no current feature, shows the warnings of the
  envelope as in FR-7, and calls `shade-kit feature list --active --json` (D-13):
  - It lists the active features with ID, phase, and title, and names the two ways to make one current: the human
    runs `shade-kit feature set <id>`, or switches to its branch `feature/<id>`. It names `/shade-kit-new` for a new
    feature.
  - It shows the warnings of the list call with `code` and `message`.
  - With no active feature it says so and names `/shade-kit-new`.
  - When the list call fails, it shows that call's `error.code` and `error.message`.
  - It does not call `feature set` and does not ask which feature to pick.
- **FR-10** On any other error the skill shows `error.code` and `error.message` and stops. It adds: for
  `not-initialized`, that `shade-kit init` sets up the repository; for `feature-invalid`, that the field named in the
  message must be repaired in `feature.json` by the human (the skill does not edit it, P2).

**End**

- **FR-11** The skill ends by naming the next skills of FR-6, the recommended one first. In phase `done` it names
  `/shade-kit-new` for the next feature. It never starts a skill (P1).

**Documentation and tests**

- **FR-12** README.md: a sentence under the workflow table names `/shade-kit-status`; the warning and the
  repository layout no longer list it as missing. Concept §3.2 no longer says that `shade-kit-status` is not written.
  CLAUDE.md lists it with the step skills as the one that moves no phase (D-5, D-7).
- **FR-13** Unit tests check that the skill is finished (no skeleton banner, no `TODO`) and that its CLI calls table
  names only reading commands (D-16). Scenario tests are in `tests/skills/shade-kit-status/evals.json` (D-17).

## 5. Output example

For the feature of `cli-phase-commands` §6.4 (phase `spec`, `research` done), in Claude Code:

```markdown
Feature: 20261129-1415-csv-export – CSV export
Profile: feature · Phase: spec · Resolved by: branch
Plan approved: no

| Phase | Step | Done |
|---|---|---|
| spec | research | yes |
| spec | refine | no |
| spec | create-spec | no |
| implement | create-dev-plan | no |
| implement | implement-dev-plan | no |

Next:
- `/shade-kit-refine` (recommended) – step `refine`
- `/shade-kit-research` – step `research`
```

The wording may differ; the content and its order may not.

## 6. Acceptance Criteria

Scenario numbers are the IDs in `tests/skills/shade-kit-status/evals.json`.

- **AC-1** (FR-2) With CLI contract `2`, the skill stops after `version --json` and names the versions. Scenario 1.
- **AC-2** (FR-3 to FR-6) For a `feature` in phase `spec` with `research` done, the skill shows the phase, the plan
  approval, the steps, `/shade-kit-refine` as recommended and `/shade-kit-research` as the alternative, and the only
  calls are `version --json` and `status --json`. Scenario 2.
- **AC-3** (FR-9) Without a current feature, the skill lists the active feature, names `feature set` and the branch,
  calls `feature list --active --json`, and does not call `feature set`. Scenario 3.
- **AC-4** (FR-6, FR-11) In phase `done`, the skill says that the feature is done, recommends no workflow skill, and
  writes nothing. Scenario 4.
- **AC-5** (FR-1, FR-3, FR-13) The skill has no skeleton banner and no `TODO`, and its CLI calls table names only
  `version`, `status`, and `feature list`. `FinishedSkillTests`, `SkillCliCallsTests`.
- **AC-6** (FR-12) The workflow section of README.md names `/shade-kit-status`. `RepositoryDocumentationTests`.
- **AC-7** (FR-7, FR-9) When the local pointer names a feature that does not exist, the skill shows the warning
  `stale-pointer` as the reason why no feature is current, lists the active feature, and leaves the pointer unchanged.
  Scenario 5.

The scenarios run by hand, with and without the skill (`tests/skills/README.md`).

## 7. Open Points

- The scenarios cover Claude Code only. The call form `$<skill>` in the output on OpenAI Codex CLI and `/<skill>` on
  Google Antigravity need a manual run.
- `feature list --active` sees only the features of the current checkout; a feature that exists only on another
  branch is not listed (FR-9).

## 8. Decisions

Decisions of the implementation run of 2026-12-12 (reports `docs/implementation/skill-status.md` and
`docs/implementation/skill-new.md`; the IDs are those of the run).

| ID | Decision | Reason |
|---|---|---|
| D-5 | `/shade-kit-status` is named in README.md and concept §3.2; the End sections of the other skills stay. | The other step skills are skeletons outside B1. |
| D-6 | One spec per skill: `skill-new` and `skill-status`. | Same pattern as the other skill specs; the spec is the skill's behaviour source. |
| D-7 | Step form, no `## Used by`. | Only the human calls it; it has an End; the helper tests stay at three. |
| D-9 | Compact view without the file list. | Covers the B1 scope; the CLI text output has the full view. |
| D-10 | Only the envelopes, no artifacts. | Thin wrapper; no second copy of the checklist and review rules. |
| D-13 | Without a current feature: list and hints, no `feature set`. | Stays read-only; the human picks the feature. |
| D-16 | Unit tests: finished skill and reading-only CLI calls. | "Moves no phase" becomes a build check. |
| D-17 | Scenarios with and without the skill, run in this implementation. | Proves the difference the skill makes. |
| AG | Amended on 2026-12-21 by spec `agent-antigravity-support`: Google Antigravity is the fourth agent; its bullet names the call form `/shade-kit-status` and writes the next skills as `/<skill>`. | Google Antigravity calls skills like Claude Code. |
