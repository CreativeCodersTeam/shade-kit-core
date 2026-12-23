---
name: shade-kit-plan
description: SHADE Kit step skill for the Create Dev Plan step – checks the Definition of Ready and asks for approval (Spec → Implement), analyses the code base, writes plan.md, and records the plan approval. Use only when the user calls it by name (/shade-kit-plan). Never start it from another skill.
---

# shade-kit-plan

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §4.2 (Implement, steps 1–2), §4.3,
> §4.4, §6.3; DoR check: `docs/specs/skill-checklist.md`. Sections marked `TODO` are not written yet.

## Purpose

1. Gate Spec → Implement: DoR check plus explicit approval by the human.
2. Code-base analysis and `plan.md`.
3. Plan approval by the human (not a phase transition).

## When to run

- Phase `spec` with step `create-spec` done: runs the gate first.
- Phase `implement`: skips the gate and (re)plans.

## Inputs

- `spec.md` (and `diagnosis.md` for `bugfix`), the code base.
- Templates `.shadekit/templates/plan.md`, `.shadekit/templates/checks/definition-of-ready.md`.

## Start checks

<!-- shade-kit:start-check:begin -->
**Contract check.** This skill expects CLI contract `1`. Run `shade-kit version --json` once, before any other
`shade-kit` call, and read the JSON envelope it prints:

- `ok` is `true` and `data.contract` is `1`: the check passes; go on with the rest of this skill.
- `data.contract` is greater than `1`: stop and tell the human: "The installed SHADE Kit skills are older than the
  shade-kit CLI `<data.version>` (CLI contract `<data.contract>`, the skills expect `1`). Update the skills with
  `shade-kit update`, then call this skill again."
- `data.contract` is less than `1`: stop and tell the human: "The shade-kit CLI `<data.version>` is older than the
  installed SHADE Kit skills (CLI contract `<data.contract>`, the skills expect `1`). Update the CLI, then call this
  skill again."
- `shade-kit` cannot be started (command not found): stop and tell the human that the shade-kit CLI is not installed
  or not on the `PATH`; point to "Getting started" in https://github.com/CreativeCodersTeam/shade-kit-core#readme.
- The command ends with an exit code other than `0`, prints no valid JSON envelope or no whole-number
  `data.contract`, or `ok` is `false`: stop and show the human what it printed (`error.code` and `error.message`
  when there is an envelope).

After a stop, make no other `shade-kit` call, write no artifact, and ask the human to call this skill again once the
cause is fixed.
<!-- shade-kit:start-check:end -->

Then:

1. Resolve the current feature; if none, ask the human.
2. Check phase and completed steps (`shade-kit status --json`).

## Steps

### A. Gate Spec → Implement (only in phase `spec`)

1. Load the helper `shade-kit-checklist` with `dor`.
2. On `fail`: name the gaps, end; the feature stays in `spec`.
3. On `pass`: ask the human for explicit approval (P3).
4. On "yes": `shade-kit phase enter implement --json`. On "no": name the gaps, end.
   TODO: how the approval is passed to the CLI (flag or separate command).

### B. Create Dev Plan

1. Code-base analysis: best practice, existing architecture, affected code, existing libraries that
   already solve parts ("don't hand-roll"), security at code level. Every finding names its source.
2. Write `plan.md` from the template (§6.3): Summary · Technical context · Code-base analysis ·
   Approach · Design decisions (`D-nnn`) · Quality commands (build, test, lint, coverage) ·
   Tasks (`T-nnn`, requirements, depends on, proving tests → `AC-` IDs) · Coverage matrix ·
   Risks · Deviations.
3. TODO `bugfix`: short plan, task 1 is always the regression test; its code is in "Regression test" of
   `diagnosis.md`, the options to choose from in "Fix options".
4. `shade-kit step done create-dev-plan --json`.

### C. Plan approval

1. Present the plan, including the quality commands, and ask for explicit approval (P3).
2. On "yes": `shade-kit plan approve --json`. On "no": collect the changes, update `plan.md`, ask again
   or end.

## CLI calls

| Call | When |
|---|---|
| `shade-kit version --json` | Start |
| `shade-kit feature current --json`, `shade-kit status --json` | Start |
| `shade-kit phase enter implement --json` | A.4 |
| `shade-kit step done create-dev-plan --json` | B.4 |
| `shade-kit plan approve --json` | C.2 |

## Artifacts

- `.shadekit/features/<id>/checks/definition-of-ready.md` (via `shade-kit-checklist`)
- `.shadekit/features/<id>/plan.md`

## Rules

- P3: approval only after an explicit "yes" in the conversation.
- P4: no way back; a "no" leaves the feature in its phase.
- P6: start from the repository templates.
- P7: no commit, push, branch, or pull request.

## Agent-specific notes (P8)

- **Claude Code:** approvals via `AskUserQuestion`; call form `/shade-kit-plan`.
- **GitHub Copilot CLI:** call form `/shade-kit-plan`; TODO question tool.
- **OpenAI Codex CLI:** call form `$shade-kit-plan`; TODO question tool.
- **Google Antigravity:** call form `/shade-kit-plan`; TODO question tool.

## End

- Plan approved: `/shade-kit-implement`.
- Gate failed or declined: `/shade-kit-refine` (`feature`) or `/shade-kit-diagnose-bug` (`bugfix`), `/shade-kit-spec`.
- Plan not approved: `/shade-kit-plan`.
