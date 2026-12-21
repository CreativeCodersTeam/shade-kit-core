> **Date:** 2026-12-21
> **Requirement:** user request (German): "Erweitere die Doku und Specs dahingehend, dass neben Claude Code, GitHub
> Copilot und Codex auch Antigravity von Google unterstützt werden soll"; spec `docs/specs/agent-antigravity-support.md`
> (written in this run)
> **Branch:** feature/gemini-agent-support-spec
> **Mode:** direct
> **Status:** complete. No finding is deferred; §9 lists the open points that the docs cannot settle.

# Google Antigravity as the fourth supported agent in the docs, specs, and skills

## 1. Summary

This run adds Google Antigravity as the fourth supported agent, next to Claude Code, GitHub Copilot CLI, and OpenAI
Codex CLI:
- `docs/agent-capabilities.md` has a Google Antigravity column with sources from the official docs, checked
  2026-12-21;
- the new spec `docs/specs/agent-antigravity-support.md` records the decisions;
- 11 existing specs, all 12 skills, README.md, CLAUDE.md, the concept, and `docs/work-packages.md` name the fourth
  agent;
- the existing call-form unit test also checks the Google Antigravity bullet.

All 5 tasks are done. There were 2 review rounds and 2 rework rounds (R-1, R-2 and five Minor/Info fixes after
round 1; three wording fixes after round 2). Build and the full suite are green (2428/2428). **Nothing has been
committed.** Review the diff with `git diff` (plus the untracked files in §10) and commit what you accept.

## 2. Preconditions

- **Working tree at start:** clean (D-1). **FACT:** `git status --porcelain` was empty on branch
  `feature/gemini-agent-support-spec`.
- **Runtime skill list:** available. The skill map in §5 comes from it.
- **Size note:** n/a. The work touches more than five files.
- **Antigravity facts:** a research sub-agent saved the official doc pages (antigravity.google/docs, the Google
  developers blog) as static HTML and text in the session scratchpad. The main agent and both reviewers checked the
  quotes against these copies. Google Antigravity is not installed on this machine; nothing was run on it.

## 3. Requirement and Acceptance Criteria

Extend the documentation and the specs so that Google Antigravity is a supported agent next to Claude Code, GitHub
Copilot CLI, and OpenAI Codex CLI. Because spec `skill-start-check` and CLAUDE.md demand that the spec and every
skill copy change together, the user chose to include the skills and the unit test (D-6).

The checks C-n are reproducible commands (grep and short Python scripts) run in verification and re-run by the
reviewers. The only automated repository test is the unit test (D-15).

| AC | Text | Origin | Tests / checks | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | README, CLAUDE.md, concept (P8, §3.1, §3.2, §8, §9), and `docs/work-packages.md` name Google Antigravity | explicit | C-1: "three agents" only in historical lines; "Google Antigravity" in the 4 files | pass | proven (executed: removed "Google Antigravity" from README.md in a copy → C-1 red) |
| AC-2 | The specs with agent rules include Google Antigravity | explicit | C-5 (new spec has sections 1–8, every FR in an AC); "Google Antigravity" and an `AG` decisions row in each of the 11 amended specs | pass | proven (executed: deleted the `AG` row of `skill-review.md` in a copy → check red) |
| AC-3 | `docs/agent-capabilities.md` has a Google Antigravity column with sources and date | implicit | C-3 (equal cell count in §1, §2.1, §2.3); C-4 (AG/GDB references used ⇔ defined) | pass | proven (executed, round 1: dropped a cell in §2.3 → C-3 red; round 2: dropped a cell in §2.1 → C-3 red at line 46) |
| AC-4 | Docs, skills, and the unit test stay consistent | implicit | `tests/CreativeCoders.ShadeKit.Core.UnitTests/Skills/SkillStartCheckTests.cs` · `AgentNotes_EverySkill_NameCallFormForEachAgent` (12 cases); C-2 (one bullet per skill); C-7 (bullets mirror the Copilot bullet) | pass (12/12) | proven (executed: `$shade-kit-plan`, later `/shade-kit:shade-kit-new` in a copy → 1/12 red) |
| AC-5 | `install --agent` includes Google Antigravity | implicit | C-6: `--agent claude\|copilot\|codex\|antigravity` in concept §3.1 and C3 | pass | proven (executed: removed `\|antigravity` from the C3 heading in a copy → C-6 red) |
| AC-6 | Undocumented points are recorded as open | implicit | Open points in concept §9, agent-capabilities §3, spec §8 | pass | proven (executed, round 1: removed the concept §9 item → red; round 2: removed the plugin call-form item from §3 → red) |

6 proven (executed), 0 read-checked, 0 unproven. The unit test was red before the skills changed (12/12 failed at
the new assertion) and green after.

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | working tree | Clean; no question | n/a | — |
| D-2 | 0 / G-2 surfaces | All surfaces supported: App, CLI `agy`, standalone IDE | user's own (recommended: App + CLI) | 1 |
| D-3 | 0 / G-6, G-7 install | Google Antigravity is in the first `install`; the tag pin is an open point for C2/C3 | recommended accepted | 1 |
| D-4 | 0 / G-10 Gemini CLI | Named as not supported, in `docs/agent-capabilities.md` | recommended accepted | 1 |
| D-5 | 0 / G-9 reports | `docs/implementation/*` unchanged | recommended accepted | 1 |
| D-6 | 1 Structure / G-1 scope | Docs, specs, all skills, and the unit test | recommended accepted | 1 |
| D-7 | 1 Structure / G-3 spec form | New spec plus in-place edits; each amended spec's decisions table refers to it | recommended accepted | 1 |
| D-8 | 2 Architecture | `agent-capabilities.md` stays the one source of agent facts (pre-answered: `docs/work-packages.md:58`, "P8 notes and `install` build on that file, not on guesses"); Google Antigravity is a fourth column in §1, §2.1, §2.3 | recommended accepted | 1 |
| D-9 | 3 Naming / G-8 | "Google Antigravity"; bullet `- **Google Antigravity:**` | recommended accepted | 1 |
| D-10 | 3 Naming | `install --agent antigravity` | recommended accepted | 1 |
| D-11 | 3 Naming | Spec `agent-antigravity-support` | recommended accepted | 1 |
| D-12 | 4 Contracts | Full bullet like GitHub Copilot CLI in finished skills; call form plus `TODO` in skeletons | recommended accepted | 1 |
| D-13 | 4 Contracts | §2.3 and C3 name the documented `agy plugin` commands; tag pin "not documented" | recommended accepted | 1 |
| D-14 | 5 Errors / G-5 | Review chain step 3 is none in Google Antigravity → step 4 | recommended accepted | 1 |
| D-15 | 6 Tests | Only the existing call-form test is extended; no content test, no scenario run | user's own (recommended: also a new content test) | 1 |
| D-16 | 7 Persistence / G-4 | `init` unchanged, no `GEMINI.md` | recommended accepted | 1 |
| D-17 | 8 Dependencies | n/a — Markdown files and one test file; `Directory.Packages.props` unchanged | n/a | 1 |
| D-18 | Gate 2 skills | Kept `writing-for-agents`; dropped `dotnet-tester`, `dotnet-fundamentals`; review set `mattpocock-skills:code-review` only | user's own | — |
| D-19 | Gate 3 mode | Direct, sequential | recommended accepted | — |
| D-21 | Gate 5, round 1 | Rework R-1, R-2 as proposed; fix m-1, m-2, m-3, m-5, i-3; m-4 rejected as a false positive (characters, not bytes) | recommended accepted | — |
| D-22 | Gate 5, round 2 | Fix n-1, i-7, i-8; checked by the main agent, no third review round | recommended accepted | — |

D-20 was not a decision; the number was used in the conversation for the first load of `writing-for-agents`.

Waivers: none. The round-2 fixes were not reviewed by a third sub-agent (D-22); they are three wording changes,
checked with C-3, C-4, the line-length check, and the full suite.

## 5. Skills

**Runtime discovery:** 7 candidates after matching; the others in the runtime list did not match the scope
(Markdown, one xUnit test file).

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| `mattpocock-skills:writing-for-agents` | documentation | implementation, all tasks | kept, loaded |
| `cc-ai-dotnet:dotnet-tester` | tester | test task | dropped by user (D-18) |
| `cc-ai-dotnet:dotnet-fundamentals` | knowledge | test task | dropped by user (D-18) |
| `skill-creator:skill-creator` | tooling | excluded: eval flow for one bullet line | stayed excluded |
| `cc-ai-dev:create-dev-spec` | workflow | excluded: nested workflow | stayed excluded |
| `mattpocock-skills:code-review` | reviewer | review | used in both review rounds |
| `cc-ai-dotnet:dotnet-reviewer` | reviewer | review | dropped by user (D-18) |

**Mapping and loading:**

| Task | Mapped skills | Loaded |
|---|---|---|
| #1–#5 | `writing-for-agents` | yes, by the main agent before the first write of Task #1 |
| R-1, R-2, round-1 Minor fixes | `writing-for-agents` | yes, invoked again before the first rework write |
| Round-2 fixes | `writing-for-agents` | already loaded in the same context |

## 6. Tasks

### Task #1 — `docs/agent-capabilities.md`: fourth column (Status: done)

- Delivers: AC-3, AC-6. Files: `docs/agent-capabilities.md`. Checks: C-3, C-4 green. Packages: n/a.
- Implementer and verifier: main agent. Smoke check: n/a — no runnable code touched.
- Content: title, date checked, versions, method; Gemini CLI note (D-4); cells for 11 rows in §1, 4 rows in §2.1,
  4 rows in §2.3; §2.1 bullets (question tool, model invocation, `AGENTS.md`), §2.2 (packaging), §2.3 bullets (tag
  pin, scope, `--json`, update), §3 open points, §4 sources [AG-…] and [GDB-TRANSITION].
- Deviations: none.

### Task #2 — New spec `docs/specs/agent-antigravity-support.md` (Status: done)

- Delivers: AC-2, AC-5, AC-6. Check: C-5 green. FR-1 to FR-13, AC-1 to AC-7, design §5.1 with the 12 bullets word
  for word, decisions D-2 to D-16, open points.
- Deviations: none.

### Task #3 — Existing specs edited in place (Status: done)

- Delivers: AC-2. Files: `skill-start-check`, `skill-interview`, `skill-review`, `skill-refine`, `skill-create-spec`,
  `skill-research`, `skill-new`, `skill-status`, `skill-checklist`, `checklist-copy`, and `cli-init-command`
  (context only). Each got an `AG` row at the end of its decisions table (placement checked).
- Deviations: none. Dated FACT bullets in Context sections were left as they are.

### Task #4 — Skills and unit test (Status: done)

- Delivers: AC-4. Files: 12 `skills/*/SKILL.md`, `SkillStartCheckTests.cs` (fourth assertion, second trait
  `agent-antigravity-support:FR-3`). Test first: 12/12 red, then 12/12 green.
- The bullets were inserted by a script that reads them from spec §5.1, so spec and skills match word for word.
  `shade-kit-review` also names Google Antigravity in chain step 3 of its steps.
- Deviations: none.

### Task #5 — Concept, README, CLAUDE.md, work packages (Status: done)

- Delivers: AC-1, AC-5, AC-6. Checks: C-1, C-6 green.
- Deviation: CLAUDE.md also names `.agents/skills/` as an example of an agent-specific copy (review i-2, accepted).

## 7. Review

| Round | Report | Critical | Major | Minor | Info | Rework done | Minor/Info selected | Deferred |
|---|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-21-feature-gemini-agent-support-spec-uncommitted.md` | 0 | 2 | 5 | 6 | R-1 (plugin call form conflicts in the docs), R-2 (IDE loads plugins) | m-1, m-2, m-3, m-5, i-3 | none; m-4 rejected (false positive), i-2, i-4, i-5, i-6 need no change, i-1 resolved by this report |
| 2 | `docs/reviews/2026-12-21-feature-gemini-agent-support-spec-uncommitted-r2.md` | 0 | 0 | 1 | 2 | — | n-1, i-7, i-8 (D-22) | none |

Requirement conformance, round 1: "6 proven (executed) / 0 read-checked / 0 unproven, of 6 ACs; 0 decision
departures; 0 scope findings". Round 2: AC-3, AC-4, and AC-6 proven again by execution; AC-1, AC-2, AC-5 not
touched.

Reviewer: `mattpocock-skills:code-review` in a general-purpose sub-agent. Repeated findings: none. n-1 was a
sibling of m-1 that round 1 had missed.

## 8. Verify Before Committing

- D-2 (all surfaces, against the recommendation App + CLI): the standalone IDE reads fewer skill locations
  (`.agents/skills/`, `~/.gemini/config/skills/`), see `docs/agent-capabilities.md` row 2.
- D-15 (no content test): only the call form is tested; the rest of each bullet rests on C-7 and review.
- The bullet wording in `docs/specs/agent-antigravity-support.md` §5.1 and in the 12 skills, in particular the
  helper loading in `shade-kit-refine` and the parallel subagents in `shade-kit-research`; neither is proven on
  Google Antigravity.
- `docs/agent-capabilities.md` row 3: Google's docs contradict themselves on the call form of a plugin skill.
- CLAUDE.md: the added `.agents/skills/` example.
- Two review reports are new untracked files in `docs/reviews/`; decide whether to commit them.

## 9. Open Items

- Installing the skills at the release tag in Google Antigravity: `agy plugin install` documents no ref (C2/C3).
- Call form of a plugin skill in Google Antigravity: the docs conflict (C2).
- Whether an `invoke_subagent` subagent gets `AGENTS.md` and the rules; how one skill loads another; which shell the
  agent uses on Windows: not documented.
- No skill has run on Google Antigravity; every finished skill needs a walk-through there (spec §8).
- Deferred findings: none.

## 10. Final Verification

- Build: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- Full suite: `dotnet test ShadeKitCore.slnx` → 2428 passed, 0 failed, 0 skipped.
- Smoke check: n/a — no file under `src/` changed.
- Files changed: 29 modified; untracked: `docs/specs/agent-antigravity-support.md`,
  `docs/implementation/agent-antigravity-support.md`, and the two reports in `docs/reviews/`.

## 11. Skill-Invocation Log

Task #1 — `docs/agent-capabilities.md`
  [x] mattpocock-skills:writing-for-agents — invoked before the first write of `docs/agent-capabilities.md`
Task #2 — new spec
  [x] mattpocock-skills:writing-for-agents — loaded before Task #1, same context
Task #3 — existing specs
  [x] mattpocock-skills:writing-for-agents — loaded before Task #1, same context
Task #4 — skills and test
  [x] mattpocock-skills:writing-for-agents — loaded before Task #1, same context
  [n/a] cc-ai-dotnet:dotnet-tester, cc-ai-dotnet:dotnet-fundamentals — dropped by the user at Gate 2 (D-18), not
  in the final skill set
Task #5 — concept, README, CLAUDE.md, work packages
  [x] mattpocock-skills:writing-for-agents — loaded before Task #1, same context
R-1, R-2, m-1, m-2, m-3, m-5, i-3 — rework round 1
  [x] mattpocock-skills:writing-for-agents — invoked again before the first rework write
n-1, i-7, i-8 — rework round 2
  [x] mattpocock-skills:writing-for-agents — loaded in the same context before round 1
