---
name: shade-kit-interview
description: SHADE Kit helper skill, loaded only by other SHADE Kit skills (shade-kit-refine, shade-kit-plan) – asks the human one topic at a time with the agent's own proposal and alternatives and returns only the human's answers as decisions. Do not call it directly.
---

# shade-kit-interview

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §3.2 (helper skills), §4.2 (Refine).
> Sections marked `TODO` are not written yet.

## Purpose

Run a structured interview so that decisions come from the human, not from the agent.

## Used by

- `shade-kit-refine` – findings from `research.md`.
- `shade-kit-plan` – approvals and plan changes.
- Later: `shade-kit-discuss` (open mode) – not part of the MVP.

## Input from the caller

- A list of topics; for each: context, the agent's proposal, alternatives.
- Mode: `focused` (fixed topic list) or `open` (brainstorming). TODO: final mode names.

## Steps

1. Ask one topic at a time, using the agent's structured question tool where one exists.
2. Put the agent's proposal first, followed by the alternatives; the human can always answer freely.
3. Record the human's answer. No answer or "skip" means no decision; the topic stays open.
4. Repeat until all topics are answered or the human stops.

## Output to the caller

- Decisions (topic → human's answer).
- Open topics.
- TODO: output format (list in the conversation or written section).

## Rules

- Only the human's answers count as decisions.
- P3: an approval question needs an explicit "yes".

## Agent-specific notes (P8)

- **Claude Code:** `AskUserQuestion`.
- **GitHub Copilot CLI:** TODO structured question tool, else plain text.
- **OpenAI Codex CLI:** TODO structured question tool, else plain text.
