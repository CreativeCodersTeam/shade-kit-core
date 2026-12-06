---
name: shade-kit-interview
description: SHADE Kit helper skill – asks the human one topic at a time with the agent's own proposal and alternatives and returns only the human's answers as decisions. Use only when shade-kit-refine or shade-kit-plan loads it or the user calls it by name (/shade-kit-interview). Never start it on your own.
---

# shade-kit-interview

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §3.2 (helper skills), §4.2 (Refine).
> Sections marked `TODO` are not written yet.

## Purpose

Run a structured interview so that decisions come from the human, not from the agent.

## Used by

- `shade-kit-refine` – findings from `research.md`.
- `shade-kit-plan` – approvals and plan changes.
- Later: `shade-kit-discuss` (open mode) – the skill does not exist yet.
- The human – called by name (`/shade-kit-interview`) to clarify topics of their own.

## Input from the caller

- A list of topics; for each: context, the agent's proposal, alternatives.
- Mode: `focused` (fixed topic list) or `open` (brainstorming). TODO: final mode names.
- Called by the human: the human names the topics; the agent adds context, its proposal, and
  alternatives for each. Mode `focused` unless the human asks for brainstorming.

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

1. Ask one topic at a time, using the agent's structured question tool where one exists.
2. Put the agent's proposal first, followed by the alternatives; the human can always answer freely.
3. Record the human's answer. No answer or "skip" means no decision; the topic stays open.
4. Repeat until all topics are answered or the human stops.

## Output to the caller

- Decisions (topic → human's answer).
- Open topics.
- TODO: output format (list in the conversation or written section).
- Called by the human: show the decisions and open topics in the conversation. They change no workflow
  state and no artifact.

## Rules

- Only the human's answers count as decisions.
- P3: an approval question needs an explicit "yes".

## Agent-specific notes (P8)

- **Claude Code:** `AskUserQuestion`; call form `/shade-kit-interview`.
- **GitHub Copilot CLI:** call form `/shade-kit-interview`; TODO structured question tool, else plain text.
- **OpenAI Codex CLI:** call form `$shade-kit-interview`; TODO structured question tool, else plain text.
