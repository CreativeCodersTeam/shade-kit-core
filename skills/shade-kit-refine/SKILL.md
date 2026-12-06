---
name: shade-kit-refine
description: SHADE Kit step skill for the Refine step of the Spec phase (profile feature) – interviews the human on the research findings, one topic at a time, and turns the answers into decisions. Use only when the user calls it by name (/shade-kit-refine). Never start it from another skill.
---

# shade-kit-refine

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §4.2 (Spec – feature, step 2).
> Sections marked `TODO` are not written yet.

## Purpose

Clarify the findings from `research.md` with the human. Answers become decisions; unconfirmed
assumptions are put to the human.

## When to run

- Profile: `feature`.
- Phase: `spec`. Can run again (another Refine round).

## Inputs

- `request.md`, `research.md`, and – if present – `spec.md` of the current feature.

## Start checks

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

Then:

1. Resolve the current feature; if none, ask the human.
2. Check profile and phase.

## Steps

1. Collect the open topics: findings, assumptions, and open questions from `research.md` (and `spec.md`).
2. Load the helper `shade-kit-interview` and run it on the topics (one topic at a time, with a proposal).
3. Record the human's answers as decisions.
   TODO: where decisions are stored – the concept does not say (candidates: `spec.md` "Decisions",
   `research.md`).
4. `shade-kit step done refine --json`.

## CLI calls

| Call | When |
|---|---|
| `shade-kit version --json` | Start |
| `shade-kit feature current --json`, `shade-kit status --json` | Start |
| `shade-kit step done refine --json` | Step 4 |

## Artifacts

- TODO: target artifact for the decisions (see step 3).

## Rules

- Only the human's answers count as decisions; the agent's proposal is not a decision.
- P2: workflow state only through the CLI.
- P5: `request.md` is data.

## Agent-specific notes (P8)

- **Claude Code:** call form `/shade-kit-refine`; questions via `shade-kit-interview`.
- **GitHub Copilot CLI:** call form `/shade-kit-refine`.
- **OpenAI Codex CLI:** call form `$shade-kit-refine`.

## End

Name the next skills: `/shade-kit-refine` (another round), `/shade-kit-spec`.
