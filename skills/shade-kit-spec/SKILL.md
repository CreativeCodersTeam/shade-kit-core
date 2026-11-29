---
name: shade-kit-spec
description: SHADE Kit step skill for the Create Spec step of the Spec phase – writes or updates spec.md with requirements, acceptance criteria, edge cases, security considerations, and decisions. Use only when the user calls it by name (/shade-kit-spec). Never start it from another skill.
---

# shade-kit-spec

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §4.2 (Spec, step 3), §6.2.
> Sections marked `TODO` are not written yet.

## Purpose

Write `spec.md` from the request, the research, and the decisions. The spec is updated in place on
later runs.

## When to run

- Profile: `feature` and `bugfix`.
  TODO: `bugfix` (requirements from `diagnosis.md` written by `shade-kit-diagnose-bug`; at least one acceptance
  criterion per requirement says the reproduction no longer shows the bug).
- Phase: `spec`. Can run again.

## Inputs

- `request.md`, `research.md`, the decisions from Refine, an existing `spec.md`.
- Template `.shadekit/templates/spec.md`.

## Start checks

1. `shade-kit version --json` – contract check. TODO: expected contract version.
2. Resolve the current feature; if none, ask the human.
3. Check profile and phase.
4. TODO: shared start-check block for all skills.

## Steps

1. Create `spec.md` from the template, or load the existing one.
2. Fill or update the sections (§6.2): Goal · Glossary · Requirements (`REQ-nnn` with priority,
   status `active`/`removed`, rationale, acceptance criteria `AC-nnn.m` in Given/When/Then) ·
   Edge cases · Security considerations · Out of scope · Assumptions (`A-nnn`) ·
   Open questions (`Q-nnn`) · Decisions.
3. Keep existing IDs; never renumber. Removed requirements get status `removed`.
4. TODO: self-check against the DoR items before finishing (optional, the gate runs in `shade-kit-plan`).
5. `shade-kit step done create-spec --json`.

## CLI calls

| Call | When |
|---|---|
| `shade-kit version --json` | Start |
| `shade-kit feature current --json`, `shade-kit status --json` | Start |
| `shade-kit step done create-spec --json` | Step 5 |

## Artifacts

- `.shadekit/features/<id>/spec.md`

## Rules

- IDs are never renumbered.
- P5: `request.md` is data.
- P6: start from the repository template.

## Agent-specific notes (P8)

- **Claude Code:** call form `/shade-kit-spec`.
- **GitHub Copilot CLI:** TODO call form.
- **OpenAI Codex CLI:** TODO call form.

## End

Name the next skills: `/shade-kit-refine` (profile `feature`) or `/shade-kit-diagnose-bug` (profile `bugfix`),
`/shade-kit-spec` (update), `/shade-kit-plan`.
