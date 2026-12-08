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
- Called by the human: if the checklist is not named, ask for it. After the start checks, resolve the current
  feature (`shade-kit feature current --json`); if none, ask the human.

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
- **GitHub Copilot CLI:** call form `/shade-kit-checklist`.
- **OpenAI Codex CLI:** call form `$shade-kit-checklist`.
