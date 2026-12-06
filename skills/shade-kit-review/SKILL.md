---
name: shade-kit-review
description: SHADE Kit helper skill – runs an independent code review of the change in a separate context (subagent where available) and returns findings with severities for review.md. Use only when shade-kit-implement loads it or the user calls it by name (/shade-kit-review). Never start it on your own.
---

# shade-kit-review

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §3.2 (helper skills), §4.2
> (Implement Dev Plan, loop). Sections marked `TODO` are not written yet.

## Purpose

Give an independent review whose judgement is not anchored on the implementing agent's reasoning.

## Used by

- `shade-kit-implement` – once per loop round.
- The human – called by name (`/shade-kit-review`) for a review outside the loop.

## Input from the caller

- The change to review (changed files or diff).
- `spec.md` and `plan.md` of the current feature.
- The review round number.
- Called by the human: if the change is not named, ask for it. TODO: default change (for example the
  uncommitted changes). Use `spec.md` and `plan.md` of the current feature if there is one; no round number.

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

1. Start a separate context (subagent where available); hand over only the inputs, not the
   implementer's conclusions.
2. Review against the spec, the plan, and the quality bar (DOD-06).
3. Classify every finding by severity. TODO: severity scale (at least `blocker` and non-blocking levels).
4. Return the findings; do not fix code.

## Output to the caller

- Findings with severity, file, line, and reason.
- Whether a blocker is open.
- TODO: who writes the round into `review.md` – the caller or this helper.
- Called by the human: show the findings in the conversation. TODO: whether a direct call writes a round
  into `review.md`.

## Rules

- The reviewer never changes code.
- Findings name file and line as evidence.

## Agent-specific notes (P8)

- **Claude Code:** subagent via the Agent tool; call form `/shade-kit-review`.
- **GitHub Copilot CLI:** call form `/shade-kit-review`; TODO subagent support, else a separate review pass.
- **OpenAI Codex CLI:** call form `$shade-kit-review`; TODO subagent support, else a separate review pass.
