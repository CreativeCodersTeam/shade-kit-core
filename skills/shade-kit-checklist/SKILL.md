---
name: shade-kit-checklist
description: SHADE Kit helper skill, loaded only by shade-kit-plan (Definition of Ready) and shade-kit-done (Definition of Done) – checks a checklist copy item by item against the feature's artifacts and records result and evidence. Do not call it directly.
---

# shade-kit-checklist

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §3.2 (helper skills), §5, §9.
> Sections marked `TODO` are not written yet.

## Purpose

Decide a gate (DoR or DoD) item by item and keep the record in the feature folder.

## Used by

- `shade-kit-plan` – `dor` (gate into Implement).
- `shade-kit-done` – `dod` (gate into Done).

## Input from the caller

- Checklist: `dor` or `dod`.

## Steps

1. On the first check of the gate, copy the template from `.shadekit/templates/checks/` into the
   feature's `checks/` folder.
   TODO: open point §9 – the CLI or this skill makes the copy.
   TODO: file names – the concept says `dor.md` / `dod.md`, the templates on branch `feature/cli-init-repo`
   are `definition-of-ready.md` / `definition-of-done.md`.
2. Check every item against the artifacts (`spec.md`, `diagnosis.md`, `plan.md`, `review.md`,
   `verification.md`).
3. Fill the table `ID | Criterion | Result | Evidence`: `pass`, `fail`, or `n/a` with a reason.
4. Append one line per check run.

## Output to the caller

- Overall result: `pass` (no `fail`) or `fail`.
- The list of failed items with their evidence.

## Rules

- Evidence points to a concrete artifact and section.
- Manual check items (DOD-09) are never checked by the agent; only the human's check-off counts.
- P6: start from the repository template.

## Agent-specific notes (P8)

- No agent-specific behaviour so far. TODO: confirm for Copilot CLI and Codex CLI.
