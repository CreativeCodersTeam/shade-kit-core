---
name: shade-kit-checklist
description: SHADE Kit helper skill – checks a checklist copy (Definition of Ready or Definition of Done) item by item against the feature's artifacts and records result and evidence. Use only when shade-kit-plan or shade-kit-done loads it or the user calls it by name (/shade-kit-checklist). Never start it on your own.
---

# shade-kit-checklist

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §3.2 (helper skills), §5; step 1 (the copy):
> `docs/specs/checklist-copy.md`.
> Sections marked `TODO` are not written yet.

## Purpose

Decide a gate (DoR or DoD) item by item and keep the record in the feature folder.

## Used by

- `shade-kit-plan` – `dor` (gate into Implement).
- `shade-kit-done` – `dod` (gate into Done).
- The human – called by name (`/shade-kit-checklist`), for example to see the state of a gate early.

## Input from the caller

- Checklist: `dor` (`definition-of-ready.md`) or `dod` (`definition-of-done.md`).
- Called by the human: if the checklist is not named, ask for it.
- Feature: on every run, also when a step skill loaded this skill, resolve it yourself with
  `shade-kit feature current --json` (after the start checks when the human called it) and take `data.feature.id`
  and `data.feature.phase`. If `data.feature` is `null`: called by the human, ask the human for the feature ID and
  read its phase with `shade-kit feature show <id> --json` (`data.feature.phase`); if that call ends with `ok`
  `false`, stop and show `error.code` and `error.message`. Loaded by a step skill, stop and report that there is no
  current feature.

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

1. Make sure the feature's copy of the checklist exists (spec `checklist-copy`). The copy at
   `.shadekit/features/<id>/checks/<name>` is the record of the gate; you make it, the CLI has no command for it.
   Go through these checks in order and stop at the first that applies:
   1. **The copy exists:** use it as it is. Never replace, overwrite, or copy it again, and do not compare it with
      the template: it holds the earlier check runs. This run did not create it.
   2. **The phase is `done`:** make no copy. Stop and report that the feature is done and that no new gate record
      is created.
   3. **The template `.shadekit/templates/checks/<name>` does not exist or is not a regular file:** make no copy
      and check nothing. Stop and name the path. A missing template is restored by `shade-kit init`, which never
      overwrites existing files; when something else is at that path (for example a directory), `init` leaves it
      alone, so the human removes it first.
   4. **Otherwise copy the template with the shell, from the repository root.** Check first that the copy does
      not exist (above); do not rely on a no-clobber option of `cp`, which behaves differently per system.
      - POSIX shell (macOS, Linux):
        `mkdir -p ".shadekit/features/<id>/checks" && cp ".shadekit/templates/checks/<name>" ".shadekit/features/<id>/checks/<name>"`
      - PowerShell (Windows):
        `New-Item -ItemType Directory -Force -Path ".shadekit/features/<id>/checks" | Out-Null; Copy-Item -LiteralPath ".shadekit/templates/checks/<name>" -Destination ".shadekit/features/<id>/checks/<name>"`

      Then replace every `{{feature-id}}` in the copy with the feature ID, with your own file edit tool (not
      `sed -i`, which differs between macOS and Linux). Change nothing else at this point. This run created the
      copy.
2. Check every item against the artifacts (`spec.md`, `diagnosis.md`, `plan.md`, `review.md`,
   `verification.md`).
3. Fill the table `ID | Criterion | Result | Evidence`: `pass`, `fail`, or `n/a` with a reason.
4. Append one line per check run.

## Output to the caller

- Overall result: `pass` (no `fail`) or `fail`.
- The list of failed items with their evidence.
- The path of the copy (`.shadekit/features/<id>/checks/<name>`) and whether this run created it.
- After a stop in step 1 or for a missing current feature: the reason of the stop instead of a result.
- Called by the human: show the output above in the conversation and name `/shade-kit-plan` (`dor`) or
  `/shade-kit-done` (`dod`) as the skill that runs the gate.

## Rules

- A direct call never moves the phase. Only `shade-kit-plan` and `shade-kit-done` use the result as a gate.

- Evidence points to a concrete artifact and section.
- Manual check items (DOD-09) are never checked by the agent; only the human's check-off counts.
- P6: start from the repository template. A missing template is a stop, never a reason to rebuild the checklist
  from memory or from the concept.
- P2: the copy is a Markdown artifact of the feature folder, so this skill writes it directly; it never edits
  `feature.json` or `config.json`.

## Agent-specific notes (P8)

- **Claude Code:** call form `/shade-kit-checklist`.
- **GitHub Copilot CLI:** call form `/shade-kit-checklist`.
- **OpenAI Codex CLI:** call form `$shade-kit-checklist`.
