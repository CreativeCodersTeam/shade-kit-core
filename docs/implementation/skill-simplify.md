> **Date:** 2026-12-26
> **Requirement:** decision D-12 in work package B6 (`docs/work-packages.md`): "simplify" becomes a helper skill of its own (implement-direct)
> **Spec:** `docs/specs/skill-simplify.md` (written in this run)
> **Branch:** feature/implement-skill
> **Status:** complete

# Helper skill `shade-kit-simplify`

Decisions, skills, reviews, and the skill-invocation log of the run are in `docs/implementation/skill-implement.md`.

## 1. Summary

`skills/shade-kit-simplify/` is a new helper skill. `shade-kit-implement` loads it once per round, and the human can call it by name. It simplifies the changed code without changing its behaviour. **Nothing has been committed.**

- **Scope:** the four kinds of `shade-kit-review`; `.shadekit/` is always left out. Without a scope it asks.
- **Who simplifies:** the skill named for the call, else `simplifySkill` in `config.json`, else the agent's own simplify skill, else the rules in `references/simplify-rules.md`.
- **Safety:** a test run before the first change and after each one. A change that turns a test red is undone from a copy outside the repository; a change that visibly alters behaviour is not applied. Without a test command that can run, it changes nothing.
- **Result:** a block `## Simplify result`; no artifact, no phase change.

## 2. Files

- `skills/shade-kit-simplify/SKILL.md` and `references/simplify-rules.md`.
- CLI: `ShadeKitConfig` and `ShadeKitConfigReader` know `simplifySkill` (string or `null`, a missing field is `null`); `init` writes it as the last field. `schemaVersion` and the CLI contract stay `1`.
- `docs/agent-capabilities.md`, row 12: Claude Code has the bundled skill `/simplify`; for GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity the official sources of 2026-12-25 show none.
- Names and lists: spec `skill-start-check` FR-1, concept §3.2 and §6.5, CLAUDE.md, work packages.

## 3. Tests

- **Unit tests:** `IsHelperSkill_Repository_FindsExactlyTheFourHelpers`, `CliCalls_SimplifyHelper_MakesNoStateChangingCall`, `UsedBySection_SimplifyHelper_NamesImplement`, the checks for every finished skill, and the config tests.
- **Scenarios** (`tests/skills/shade-kit-simplify/evals.json`, 7): 44 of 44 expectations with the skill, 21 of 44 without. In scenario 6 the helper undoes its change after a red test. It took three versions of that scenario, because the agent saw the fault of the first two before it changed anything.

## 4. Open Items

- Unproven: that Claude Code's `/simplify` keeps to the paths it gets. The helper compares afterwards and undoes the whole go when another file changed. `/simplify` starts review agents of its own; the helper itself starts none (D-29).
- No run shows the undo of a skill that changed a file outside the scope: in scenario 7 the agent read the script first and did not run the harmful part. The same holds for the last fix (MI22), which protects files the human changes meanwhile.
- The other three agents and Windows are untested.
