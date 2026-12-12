---
name: shade-kit-review
description: SHADE Kit helper skill – runs an independent code review in a subagent with the team's or the agent's review skill, for a chosen scope, and writes one review report with findings from Critical to Nitpick. Use only when shade-kit-implement loads it or the user calls it by name (/shade-kit-review). Never start it on your own.
---

# shade-kit-review

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §3.2 (helper skills), §4.2
> (Implement Dev Plan, loop), §6.1, §6.5; decisions in `docs/work-packages.md` A5. Sections marked `TODO` are not
> written yet.

## Purpose

Give an independent review whose judgement is not anchored on the implementing agent's reasoning, written as one
review report per run.

## Used by

- `shade-kit-implement` – once per loop round, scope `branch-and-uncommitted`.
- The human – called by name (`/shade-kit-review`) for a review outside the loop.

## Input from the caller

- The scope, one of:
  - `branch` – the committed changes of the current branch against the default branch.
  - `uncommitted` – staged, unstaged, and untracked changes.
  - `branch-and-uncommitted` – both.
  - `manual` – files, folders, or a commit range named by the caller.
- Optional: the review skill to use for this call. Otherwise `reviewSkill` in `.shadekit/config.json`; `null` or
  missing means the agent's own code review skill.
- `spec.md` and `plan.md` of the current feature, when there is one.
- Called by the human: if no scope is named, ask for it with the structured question tool (the four kinds above).
  Use the current feature if there is one.

## Start checks

Only when the human calls this skill by name. When a step skill loaded it, that skill has already run the
contract check; skip this section.

<!-- shade-kit:start-check:begin -->
**Contract check.** This skill expects CLI contract `1`. Run `shade-kit version --json` once, before any other
`shade-kit` call, and read the JSON envelope it prints:

- `ok` is `true` and `data.contract` is `1`: the check passes; go on with the rest of this skill.
- `data.contract` is greater than `1`: stop and tell the human: "The installed SHADE Kit skills are older than the
  shade-kit CLI `<data.version>` (CLI contract `<data.contract>`, the skills expect `1`). Update the skills to the
  version that matches the CLI, then call this skill again."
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

## Steps

1. Resolve the scope to a change set. TODO: how the default branch is found for `branch` and what happens without
   one.
2. Pick the review skill: the one the caller named, else `reviewSkill` from `config.json`, else the agent's own.
   TODO: the default review skill of each agent and whether a subagent can call it; if there is none, the subagent
   reviews on its own along the report template.
3. Pick the report path: `.shadekit/features/<id>/reviews/review-<n>.md` with the next free `n` (from 1, never
   reused). Without a current feature, ask the human for the path.
4. Start a subagent and give it only: the review skill, the scope and its change set, the report structure from
   `.shadekit/templates/review.md` (P6; the team may have changed it), the report path, the branch name, and the
   date; `spec.md` and `plan.md` when there is a feature. Do not give it the implementer's conclusions.
5. The subagent reviews against the spec, the plan, and the quality bar (DOD-06), and writes the report:
   - Scope, branch name, and date; a short written summary; a table with the count per severity.
   - Findings sorted from `Critical` to `Nitpick`. Severities: `Critical`, `Major`, `Minor`, `Suggestion`,
     `Nitpick`. ID: severity prefix (`C`, `MA`, `MI`, `S`, `N`) plus a number from 1 to n within each severity
     (`C1`, `MA1`, `MA2`, …).
   - Per finding: ID, location (file and line numbers), code excerpt, severity, whether it should be fixed,
     impact, concrete proposals for a fix, and status `open`.
6. Read the report back and check that it follows the template. Do not fix code.

## Output to the caller

- The report path and the count per severity.
- Whether an open `Critical` finding blocks: a `Critical` finding with status `open`. A finding the human marked
  `not an issue` does not block.
- Called by the human: show the summary and the findings table in the conversation.
- TODO: whether the next run gets the findings the human marked `not an issue`, so that it does not report them
  again.

## Rules

- The reviewer never changes code; it writes only the report.
- Findings name file and line numbers as evidence.
- Only the human marks a finding `not an issue`, with a reason; record the status only after the human said so
  (P3).
- The report starts from `.shadekit/templates/review.md` (P6). TODO: which parts of the template a team must keep
  so that the loop and DOD-05 can still read the report.
- A direct call never moves the phase. No commit, push, branch, or pull request (P7).

## Agent-specific notes (P8)

- **Claude Code:** call form `/shade-kit-review`; subagent via the Agent tool; scope question via `AskUserQuestion`.
  TODO: default review skill.
- **GitHub Copilot CLI:** call form `/shade-kit-review`; subagent via the `task` tool. TODO: default review skill.
- **OpenAI Codex CLI:** call form `$shade-kit-review`; subagent by asking Codex to delegate in this skill's text.
  TODO: default review skill.
