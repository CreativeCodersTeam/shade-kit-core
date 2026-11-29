---
name: shade-kit-implement
description: SHADE Kit step skill for the Implement Dev Plan step – implements the approved plan task by task with proving tests, runs a simplify and independent review loop, and records the verification in verification.md. Use only when the user calls it by name (/shade-kit-implement). Never start it from another skill.
---

# shade-kit-implement

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §4.2 (Implement, step 3), §4.4.
> Sections marked `TODO` are not written yet.

## Purpose

Turn the approved `plan.md` into working code with proving tests, reviewed and verified.

## When to run

- Phase `implement`, plan approved (`step done implement-dev-plan` is refused by the CLI otherwise).

## Inputs

- `spec.md`, `plan.md` (tasks, quality commands, coverage matrix), the code base.
- Templates `.shadekit/templates/review.md`, `.shadekit/templates/verification.md`.

## Start checks

1. `shade-kit version --json` – contract check. TODO: expected contract version.
2. Resolve the current feature; if none, ask the human.
3. Check phase and plan approval (`shade-kit status --json`).
4. TODO: shared start-check block for all skills.

## Steps

1. **Task by task:** code and proving tests, build and tests green, check the task off in `plan.md`.
   TODO `bugfix`: write the regression test first and see it fail for the diagnosed reason.
2. **Loop:** implement → simplify → independent review (helper `shade-kit-review`, round written to
   `review.md`) until no blocker is open. After three rounds with blockers, ask the human how to go on.
3. **Verification:** run the quality commands from `plan.md`; record AC → test → result, the command
   results, and the coverage value in `verification.md`. Criteria that cannot be tested automatically
   become manual check items.
4. **Spec changes** found on the way: write them into `spec.md` and record a deviation in `plan.md`
   (no way back to Spec, P4).
5. `shade-kit step done implement-dev-plan --json`.

## CLI calls

| Call | When |
|---|---|
| `shade-kit version --json` | Start |
| `shade-kit feature current --json`, `shade-kit status --json` | Start |
| `shade-kit step done implement-dev-plan --json` | Step 5 |

## Artifacts

- Code and tests in the repository.
- `.shadekit/features/<id>/plan.md` (checked tasks, deviations)
- `.shadekit/features/<id>/review.md`
- `.shadekit/features/<id>/verification.md`
- `.shadekit/features/<id>/spec.md` (only on a spec change)

## Rules

- Do not lower the quality bar: no new suppressions, skipped or deleted tests, or weakened assertions
  without a reason the human accepted (DOD-06).
- The agent never checks off manual check items.
- P7: no commit, push, branch, or pull request.

## Agent-specific notes (P8)

- **Claude Code:** review in a subagent; questions via `AskUserQuestion`; call form `/shade-kit-implement`.
- **GitHub Copilot CLI:** TODO subagent support, question tool, and call form.
- **OpenAI Codex CLI:** TODO subagent support, question tool, and call form.

## End

Name the next skills: `/shade-kit-done`; `/shade-kit-implement` if tasks are still open.
