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
- Template `.shadekit/templates/verification.md` (the review report template `review.md` is used by
  `shade-kit-review`).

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
2. Check phase and plan approval (`shade-kit status --json`).

## Steps

1. **Task by task:** code and proving tests, build and tests green, check the task off in `plan.md`. Skip an open task
   marked "Not done: <reason>".
   TODO `bugfix`: write the regression test first (its code is in "Regression test" of `diagnosis.md`) and see it
   fail for the diagnosed reason; record the failing run in `verification.md`.
2. **Loop:** implement → simplify → independent review. For the review, load the helper `shade-kit-review` once per
   round and pass it the scope `branch-and-uncommitted` and the feature (ID and title); it writes one report per round
   in `reviews/review-<n>.md` and returns a `## Review result` block. Decide from its `Blocking` line: `yes (…)` (an
   open `Critical` finding, or a report it could not read) means the loop goes on; `no` ends it. A finding the human
   marked `not an issue` does not block. After three rounds with `Blocking: yes`, ask the human how to go on. Record
   each round and the commands that ran in `verification.md`.
3. **Verification:** run the quality commands from `plan.md`; record AC → test → result, the command
   results, and the coverage value in `verification.md`. The column "Baseline" in `plan.md` says which command was
   already red before the first change. Criteria that cannot be tested automatically become manual check items.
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
- `.shadekit/features/<id>/reviews/review-<n>.md` (written by `shade-kit-review`, one per round)
- `.shadekit/features/<id>/verification.md`
- `.shadekit/features/<id>/spec.md` (only on a spec change)

## Rules

- Do not lower the quality bar: no new suppressions, skipped or deleted tests, or weakened assertions
  without a reason the human accepted (DOD-06).
- The agent never checks off manual check items.
- P7: no commit, push, branch, or pull request.

## Agent-specific notes (P8)

- **Claude Code:** call form `/shade-kit-implement`; the review runs in the subagent that `shade-kit-review` starts;
  questions via `AskUserQuestion`.
- **GitHub Copilot CLI:** call form `/shade-kit-implement`; TODO subagent support and question tool.
- **OpenAI Codex CLI:** call form `$shade-kit-implement`; TODO subagent support and question tool.
- **Google Antigravity:** call form `/shade-kit-implement`; TODO subagent support and question tool.

## End

Name the next skills: `/shade-kit-done`; `/shade-kit-implement` if tasks are still open.
