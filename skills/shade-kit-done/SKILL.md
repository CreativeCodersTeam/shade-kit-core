---
name: shade-kit-done
description: SHADE Kit step skill for the gate Implement → Done – checks the Definition of Done, has the human work through the manual check items, asks for approval, writes the optional report, and closes the feature. Use only when the user calls it by name (/shade-kit-done). Never start it from another skill.
---

# shade-kit-done

> **Skeleton.** Behaviour source: `docs/shade-kit-initial-concept.md` §4.2 (Done), §4.3, §4.4, §6.4;
> DoD check: `docs/specs/skill-checklist.md`. Sections marked `TODO` are not written yet.

## Purpose

Close the feature after the DoD check, the manual verification by the human, and the human's approval.

## When to run

- Phase `implement` with step `implement-dev-plan` done.

## Inputs

- `spec.md`, `plan.md`, the newest review report `reviews/review-<n>.md`, `verification.md`, `config.json`
  (`report`, `coverageThreshold`).
- Templates `.shadekit/templates/checks/definition-of-done.md`, `.shadekit/templates/report.md`.

## Start checks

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

Then:

1. Resolve the current feature; if none, ask the human.
2. Check phase and completed steps (`shade-kit status --json`).

## Steps

1. **DoD:** load the helper `shade-kit-checklist` with `dod` and read its result:
   - `Record` says `shown only`: the feature is already done; say so, end.
   - `Waiting for` says `nobody`: go on with step 3.
   - `Waiting for` says `human only`: go on with step 2.
   - `Waiting for` says `agent`: name the gaps, end.
   - The helper stopped and returned no result: show its reason, end.
2. **Manual verification:** name what is open and ask the human to do it: to work through the manual check items in
   `verification.md` and check them off. The agent never checks them. When the human says it is done, load the helper
   with `dod` again. Only `pass` leads to step 3; otherwise name the gaps, end. When the human does not do the checks
   now, end; the feature stays in `implement`.
3. **Approval:** ask the human for explicit approval (P3). On "no": name the gaps, end.
4. **Report** (§6.4), controlled by `report` in `config.json`: `ask` (default) → ask the human,
   `always` → write, `never` → skip. Writes `report.md` from the template.
5. `shade-kit phase enter done --json`.
   TODO: how the approval is passed to the CLI (flag or separate command).

## CLI calls

| Call | When |
|---|---|
| `shade-kit version --json` | Start |
| `shade-kit feature current --json`, `shade-kit status --json` | Start |
| `shade-kit phase enter done --json` | Step 5 |

## Artifacts

- `.shadekit/features/<id>/checks/definition-of-done.md` (via `shade-kit-checklist`)
- `.shadekit/features/<id>/report.md` (optional)

## Rules

- P3: approval only after an explicit "yes" in the conversation.
- P4: a "no" leaves the feature in `implement`.
- P7: no commit, push, branch, or pull request; the human does that.

## Agent-specific notes (P8)

- **Claude Code:** approval and report question via `AskUserQuestion`; call form `/shade-kit-done`.
- **GitHub Copilot CLI:** call form `/shade-kit-done`; TODO question tool.
- **OpenAI Codex CLI:** call form `$shade-kit-done`; TODO question tool.
- **Google Antigravity:** call form `/shade-kit-done`; TODO question tool.

## End

- Closed: the feature is done; next is `/shade-kit-new` for a new feature.
- Manual checks still open: `/shade-kit-done`, once the human has checked them off.
- Gate failed otherwise, or declined: `/shade-kit-implement`.
