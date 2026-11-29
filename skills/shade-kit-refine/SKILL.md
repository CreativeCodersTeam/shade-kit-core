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

1. `shade-kit version --json` – contract check. TODO: expected contract version.
2. Resolve the current feature; if none, ask the human.
3. Check profile and phase.
4. TODO: shared start-check block for all skills.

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
- **GitHub Copilot CLI:** TODO call form.
- **OpenAI Codex CLI:** TODO call form.

## End

Name the next skills: `/shade-kit-refine` (another round), `/shade-kit-spec`.
