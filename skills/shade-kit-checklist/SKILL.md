---
name: shade-kit-checklist
description: SHADE Kit helper skill – checks a checklist copy (Definition of Ready or Definition of Done) item by item against the feature's artifacts and records result and evidence. Use only when shade-kit-plan or shade-kit-done loads it or the user calls it by name (/shade-kit-checklist). Never start it on your own.
---

# shade-kit-checklist

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §3.2 (helper skills), §5, §9.
> Sections marked `TODO` are not written yet.

## Purpose

Decide a gate (DoR or DoD) item by item and keep the record in the feature folder.

## Used by

- `shade-kit-plan` – `dor` (gate into Implement).
- `shade-kit-done` – `dod` (gate into Done).
- The human – called by name (`/shade-kit-checklist`), for example to see the state of a gate early.

## Input from the caller

- Checklist: `dor` or `dod`.
- Called by the human: if the checklist is not named, ask for it. Resolve the current feature
  (`shade-kit feature current --json`); if none, ask the human.

## Steps

1. On the first check of the gate, copy the template from `.shadekit/templates/checks/` into the
   feature's `checks/` folder under the same name: `dor` → `definition-of-ready.md`,
   `dod` → `definition-of-done.md`.
   TODO: open point §9 – the CLI or this skill makes the copy.
2. Check every item against the artifacts (`spec.md`, `diagnosis.md`, `plan.md`, `review.md`,
   `verification.md`).
3. Fill the table `ID | Criterion | Result | Evidence`: `pass`, `fail`, or `n/a` with a reason.
4. Append one line per check run.

## Output to the caller

- Overall result: `pass` (no `fail`) or `fail`.
- The list of failed items with their evidence.
- Called by the human: show both in the conversation and name `/shade-kit-plan` (`dor`) or
  `/shade-kit-done` (`dod`) as the skill that runs the gate.

## Rules

- A direct call never moves the phase. Only `shade-kit-plan` and `shade-kit-done` use the result as a gate.

- Evidence points to a concrete artifact and section.
- Manual check items (DOD-09) are never checked by the agent; only the human's check-off counts.
- P6: start from the repository template.

## Agent-specific notes (P8)

- **Claude Code:** call form `/shade-kit-checklist`.
- **GitHub Copilot CLI:** TODO call form.
- **OpenAI Codex CLI:** TODO call form.
