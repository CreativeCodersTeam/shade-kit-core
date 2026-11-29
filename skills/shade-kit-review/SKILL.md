---
name: shade-kit-review
description: SHADE Kit helper skill, loaded only by shade-kit-implement – runs an independent code review of the change in a separate context (subagent where available) and returns findings with severities for review.md. Do not call it directly.
---

# shade-kit-review

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §3.2 (helper skills), §4.2
> (Implement Dev Plan, loop). Sections marked `TODO` are not written yet.

## Purpose

Give an independent review whose judgement is not anchored on the implementing agent's reasoning.

## Used by

- `shade-kit-implement` – once per loop round.

## Input from the caller

- The change to review (changed files or diff).
- `spec.md` and `plan.md` of the current feature.
- The review round number.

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

## Rules

- The reviewer never changes code.
- Findings name file and line as evidence.

## Agent-specific notes (P8)

- **Claude Code:** subagent via the Agent tool.
- **GitHub Copilot CLI:** TODO subagent support, else a separate review pass.
- **OpenAI Codex CLI:** TODO subagent support, else a separate review pass.
