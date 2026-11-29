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
- **GitHub Copilot CLI:** TODO structured question tool, else plain text; TODO call form.
- **OpenAI Codex CLI:** TODO structured question tool, else plain text; TODO call form.
