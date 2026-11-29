---
name: shade-kit-done
description: SHADE Kit step skill for the gate Implement → Done – checks the Definition of Done, has the human work through the manual check items, asks for approval, writes the optional report, and closes the feature. Use only when the user calls it by name (/shade-kit-done). Never start it from another skill.
---

# shade-kit-done

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §4.2 (Done), §4.3, §4.4, §5 (DoD),
> §6.4. Sections marked `TODO` are not written yet.

## Purpose

Close the feature after the DoD check, the manual verification by the human, and the human's approval.

## When to run

- Phase `implement` with step `implement-dev-plan` done.

## Inputs

- `spec.md`, `plan.md`, `review.md`, `verification.md`, `config.json` (`report`, `coverageThreshold`).
- Templates `.shadekit/templates/checks/definition-of-done.md`, `.shadekit/templates/report.md`.

## Start checks

1. `shade-kit version --json` – contract check. TODO: expected contract version.
2. Resolve the current feature; if none, ask the human.
3. Check phase and completed steps (`shade-kit status --json`).
4. TODO: shared start-check block for all skills.

## Steps

1. **DoD:** load the helper `shade-kit-checklist` with `dod`. On `fail`: name the gaps, end.
2. **Manual verification:** the human works through the manual check items in `verification.md` and
   checks them off. The agent never checks them.
3. **Approval:** ask the human for explicit approval (P3). On "no": name the gaps, end.
4. **Report** (§6.4), controlled by `report` in `config.json`: `ask` (default) → ask the human,
   `always` → write, `never` → skip. Writes `report.md` from the template.
5. `shade-kit phase advance done --json`.
   TODO: how the approval is passed to the CLI (flag or separate command).

## CLI calls

| Call | When |
|---|---|
| `shade-kit version --json` | Start |
| `shade-kit feature current --json`, `shade-kit status --json` | Start |
| `shade-kit phase advance done --json` | Step 5 |

## Artifacts

- `.shadekit/features/<id>/checks/definition-of-done.md` (via `shade-kit-checklist`)
- `.shadekit/features/<id>/report.md` (optional)

## Rules

- P3: approval only after an explicit "yes" in the conversation.
- P4: a "no" leaves the feature in `implement`.
- P7: no commit, push, branch, or pull request; the human does that.

## Agent-specific notes (P8)

- **Claude Code:** approval and report question via `AskUserQuestion`; call form `/shade-kit-done`.
- **GitHub Copilot CLI:** TODO question tool and call form.
- **OpenAI Codex CLI:** TODO question tool and call form.

## End

- Closed: the feature is done; next is `/shade-kit-new` for a new feature.
- Gate failed or declined: `/shade-kit-implement`.
