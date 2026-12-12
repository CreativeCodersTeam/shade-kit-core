> **Date:** 2026-12-12
> **Requirement:** work package A5 in `docs/work-packages.md` ("Helper `shade-kit-review` and template `review.md`"),
> detailed in a clarification interview (implement-direct)
> **Spec:** `docs/specs/skill-review.md` (written in this run)
> **Branch:** feature/review-skill
> **Mode:** sub-agents implement, the main agent verifies (D-23), sequential
> **Status:** complete. The fixes after review round 3 were checked by the main agent, not by an independent reviewer
> (D-29).

# Helper skill `shade-kit-review`, template `review.md`, and config key `reviewSkill` (work package A5)

## 1. Summary

The helper `shade-kit-review` is finished. It turns a scope into a change set (leaving out `.shadekit/`), picks the
review skill through a four-step chain, starts a subagent that writes one report per run from the team's `review.md`,
reads the report back, and returns the block `## Review result`. The template `review.md` is final: it holds the
severity rubric and the readable core a team must keep. `init` now writes `"reviewSkill": null` as the last field of
`config.json`, and `ShadeKitConfigReader` checks its type.

All 5 tasks are done, with 3 review rounds and 4 rework runs. The full suite passes (2282/2282). In the hand-run
scenarios the skill met 36 of 36 expectations; the baseline without the skill met 16 of 36. **Nothing has been
committed.** Review the diff and the untracked files (§10), and commit what you accept.

## 2. Preconditions

- **Working tree at start:** clean on `feature/review-skill` (D-1, recorded without a question). Commit `9cc4829` had
  already done part of A5 (report format, skill skeleton, DOD-05/06/10, fixtures).
- **Runtime skill list:** available; the candidates were taken from the skill list of this session.
- **Size note:** n/a. The work was not small (five tasks, more than five files).
- **Tooling:** Serena had no active C# language server and the Rider MCP server was not reachable, so C# files were read
  and edited with the built-in tools.

## 3. Requirement and Acceptance Criteria

A5 finishes the review helper: remove the skeleton banner and every `TODO`, resolve the four open A5 decisions (the
default review skill per agent and whether a subagent can use it; how the default branch is found; which template parts
a team must keep; whether the next run gets the `not an issue` findings), finish the `review.md` template, add the
config key `reviewSkill` (CLI part and spec `cli-init-command`), and record the default review skill of each agent in
`docs/agent-capabilities.md`.

Test names carry no AC marker; this table is the traceability record. The IDs are those of this run; spec §6 numbers
its own criteria differently. "Scenario" means `tests/skills/shade-kit-review/evals.json`. Verdicts are those of the
reviews' Part B (round 1, re-confirmed in round 2 for AC-1, AC-2, AC-4, AC-11 after the test restructuring).

| AC | Text | Origin | Tests (file · name) | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | `review.md` has no skeleton banner; final guidance | explicit | TemplateContentTests · ReviewTemplate_TopComment_HasNoSkeletonBanner | pass | proven (executed: banner put back, Overview row and rubric line deleted → the matching test red) |
|  |  |  | TemplateContentTests · ReviewTemplate_Finding_HasHeadingSeverityAndStatusLines | pass |  |
|  |  |  | TemplateContentTests · ReviewTemplate_Severity_HasPrefixAndOverviewRow (5 cases) | pass |  |
|  |  |  | TemplateContentTests · ReviewTemplate_Rubric_DefinesEverySeverity (5 cases) | pass |  |
| AC-2 | Skill without banner and `TODO`; caller contract written | explicit | FinishedSkillTests · SkillFile_FinishedHelper_HasNoSkeletonBannerOrTodo (3 cases) | pass | proven (executed: `TODO` and banner inserted → both tests red; start-check word changed → SkillStartCheckTests red); caller contract read-checked |
|  |  |  | FinishedSkillTests · SkillFile_ReviewHelper_HasNoSkeletonBannerOrTodo | pass |  |
|  |  |  | SkillStartCheckTests (existing, all) | pass |  |
| AC-3 | `init` writes `"reviewSkill": null` | explicit | ShadeKitConfigTests · Serialize_DefaultConfig_MatchesConfigContract | pass | proven (executed: `JsonIgnore(WhenWritingNull)` on `ReviewSkill` → three tests red) |
|  |  |  | ShadeKitConfigTests · CreateDefault_Version_SetsDefaultsAndVersionUnchanged | pass |  |
|  |  |  | ShadeKitConfigTests · Serialize_ReviewSkillSet_WritesString | pass |  |
|  |  |  | ShadeKitStructureWriterTests · Write_EmptyRoot_CreatesEveryStructurePath | pass |  |
|  |  |  | InitStructureTests · Init_FreshRepository_CreatesCompleteStructure (integration) | pass |  |
| AC-4 | Reader checks the type; missing field = default | explicit | ShadeKitConfigReaderTests · Read_ReviewSkillField_ReturnsValueOrConfigInvalid (8 cases) | pass | proven (executed: type check removed, missing → `""`, blank → null, read order changed → tests red) |
|  |  |  | ShadeKitConfigReaderTests · Read_ReviewSkillWrongType_ErrorMessageNamesFirstWrongFieldInWriteOrder (2 cases) | pass |  |
| AC-5 | Spec `cli-init-command` updated (FR-9, §6.3, AC-1) | explicit | document | — | read-checked — not executed (document) |
| AC-6 | Default review skill per agent with source in `agent-capabilities.md` | explicit | document (row 11, §2.1, §4) | — | read-checked — not executed (document; 3 vendor quotes re-checked at the source by the main agent) |
| AC-7 | The four open A5 decisions resolved in the skill | explicit | scenarios S1–S5 | pass (36/36) | read-checked — not executed (hand-run scenarios; `branch` scope, D-3/D-20, has no scenario) |
| AC-8 | Own spec `docs/specs/skill-review.md` and this report | implicit | document | — | read-checked — not executed (document) |
| AC-9 | Scenario tests with baseline | implicit | `tests/skills/shade-kit-review/evals.json` (S1–S5) | with 36/36, baseline 16/36 | read-checked — not executed (graded by the main agent of this run) |
| AC-10 | Concept, README, work packages, CLAUDE.md agree | implicit | document | — | read-checked — not executed (rounds 2 and 3 found and closed the remaining gaps) |
| AC-11 | A `config.json` without `reviewSkill` stays valid | implicit | ShadeKitConfigReaderTests · Read_ConfigContent_ReturnsConfigWithDefaultsOrConfigInvalid (row `{ "schemaVersion": 1 }`) | pass | proven (executed: missing → `""` → row red; missing records a problem → 8+ FeatureNewServiceTests red) |
|  |  |  | full suite (FeatureNewServiceTests read configs without the field) | pass |  |

Counts: 5 proven (executed), 6 read-checked, 0 unproven.

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | working tree | Clean; branch `feature/review-skill` | recorded without a question | — |
| D-2 | G-1 default review skill | Chain: named for the call → `reviewSkill` → the agent's own review skill where a subagent can use it → template rubric; facts verified per agent | recommended accepted | 1 |
| D-3 | G-2 base branch | `origin/HEAD`, else ask the human; change set from the merge base | recommended accepted | 1 |
| D-4 | G-4 `not an issue` carry-over | Every earlier report's `not an issue` findings go to the subagent as a do-not-repeat list | recommended accepted | 1 |
| D-5 | 1 Structure | A4 pattern: one spec `skill-review.md`, `cli-init-command` adjusted, one `SKILL.md`, `evals.json`, report | recommended accepted | 1 |
| D-6 | 2 Architecture (C#) | Record property `string? ReviewSkill`, default `null` | recommended accepted | 1 |
| D-7 | 2 Architecture (skill) | Fallback rubric in the guidance comment of `review.md` | recommended accepted | 1 |
| D-8 | 3 Naming | `ReviewSkill`, `FieldReader.ReadNullableString` | recommended accepted | 1 |
| D-9 | 4 Contract (field order) | `reviewSkill` is the last field, after `initializedWith` | user's own (alternative) | 1 |
| D-10 | 4 Contract (G-3) | Readable core a team must keep; an unreadable report blocks | recommended accepted | 1 |
| D-11 | 4 Contract (output) | Fixed block `## Review result` | recommended accepted | 1 |
| D-12 | 5 Errors (G-6) | Any string or `null`; wrong type → `config-invalid`; empty or blank string = not set (skill side) | recommended accepted | 1 |
| D-13 | 5 Errors | A named skill that is not available → stop and ask (go on with the chain, or cancel) | recommended accepted | 1 |
| D-14 | 5 Errors (G-8) | Empty change set → no subagent, no report, `Blocking: no` | recommended accepted | 1 |
| D-15 | 5 Errors (G-7) | `n` = highest `n` + 1; gaps are not filled | recommended accepted | 1 |
| D-16 | 6 Tests (C#) | Full unit set incl. `TemplateContentTests` for `review.md` | recommended accepted | 1 |
| D-17 | 6 Tests (scenarios) | Five scenarios S1–S5, each with baseline | recommended accepted | 1 |
| D-18 | 6 Tests (run) | Write and run the scenarios (Claude Code only) | recommended accepted | 1 |
| D-19 | 7 Persistence | `schemaVersion` stays 1; no migration (`init` never changes an existing `config.json`) | recommended accepted | 1 |
| — | 8 Dependencies | n/a — no package added, removed, or changed (`System.Text.Json` already used) | n/a | 1 |
| D-20 | 5 Errors (round 2) | Without `origin/HEAD`, ask for the base on every run; nothing remembered | user's own (alternative) | 2 |
| D-21 | Gate 2 | Skills kept: dotnet-fundamentals, dotnet-tester, dotnet-xmldocs, skill-creator; optional none (no answer → default); review set dotnet-reviewer + code-reviewer agent | recommended accepted | — |
| D-22 | Gate 3 | Tasks T1–T5 as proposed, incl. `FinishedSkillTests` | recommended accepted | — |
| D-23 | Gate 3 (mode) | Sub-agents implement, the main agent is the verifier (no verifier sub-agents) | user's own | — |
| D-24 | Gate 3 | Sequential | recommended accepted | — |
| D-25 | gap from T3 | `branch`, `uncommitted`, `branch-and-uncommitted` leave out `.shadekit/`; `manual` reviews what was named | recommended accepted | — |
| D-26 | derived decisions | S-1…S-6 of spec §8 confirmed (S-1: a lowered quality bar is `Critical`) | recommended accepted | — |
| D-27 | Gate 5 round 1 | Rework R-1 as proposed; all Minor, Suggestion, and Nitpick findings fixed | recommended accepted | — |
| D-28 | Gate 5 round 2 | Fix the three Minor findings; Suggestion and two Nitpicks deferred | user's own | — |
| D-29 | Gate 5 round 3 | Fix both findings; delta check by the main agent instead of a fourth review round | recommended accepted | — |

Waivers: none.

## 5. Skills

**Runtime discovery:** the skill list and agent types of this session; matched on .NET 10 / C# / xUnit v3 /
AwesomeAssertions / XML docs, plus Markdown skills in the skill-creator schema.

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| cc-ai-dotnet:dotnet-fundamentals | knowledge | implementation (C#) | kept, loaded |
| cc-ai-dotnet:dotnet-tester | tester | implementation (tests) | kept, loaded |
| cc-ai-dotnet:dotnet-xmldocs | documentation | implementation (public record) | kept, loaded |
| skill-creator:skill-creator | knowledge | SKILL.md and evals.json | kept, loaded |
| cc-ai-dev:code-design | knowledge | optional | not selected (D-21) |
| agent-skills:spec-driven-development, agent-skills:documentation-and-adrs | knowledge | optional | not selected (D-21) |
| cc-ai-dotnet:dotnet-dev, cc-ai-dev:implement-dev-plan | workflow | excluded — nested workflow | stayed excluded |
| cc-ai-dotnet:dotnet-nuget-manager | tooling | excluded — no dependency change | stayed excluded |
| cc-ai-dotnet:dotnet-reviewer | reviewer | review | used in all three rounds |
| agent-skills:code-reviewer | review agent | review | ran the three review rounds |

**Mapping (Gate 3) and as actually loaded:**

| Task | Mapped skills | Loaded by implementer | Confirmed by main agent (verifier) |
|---|---|---|---|
| T1 | dotnet-fundamentals, dotnet-tester, dotnet-xmldocs | all three, turn 1 | yes; the verifier loaded the same three |
| T2 | none (document only) | none | yes |
| T3 | dotnet-tester | turn 1 | yes |
| T4 | skill-creator, dotnet-tester | turns 9 and 10, first write turn 12 | yes; the verifier loaded skill-creator |
| T5 | none (document only) | none | yes |
| Rework A | dotnet-fundamentals, dotnet-tester, dotnet-xmldocs | all three, turn 1 | yes |
| Rework B | skill-creator | turn 4, first write turn 5 | yes |
| Rework C | skill-creator | turn 2, first write turn 9 | yes |
| Rework D | skill-creator | turn 2, first write turn 5 | yes |

## 6. Tasks

### Task T1 — config key `reviewSkill` (Status: done)

- Delivers: AC-3, AC-4, AC-5, AC-11. Files: `ShadeKitConfig.cs`, `ShadeKitConfigReader.cs`, `ShadeKitConfigTests.cs`,
  `ShadeKitConfigReaderTests.cs`, `ShadeKitStructureWriterTests.cs`, `InitStructureTests.cs`,
  `docs/specs/cli-init-command.md`. Tests: all planned rows red first (compile errors, integration test), then green.
  Docs: XML docs for the record parameter, `ReadNullableString`, reader remarks. Packages: n/a — no dependency change.
- Implementer: sub-agent (attempt 1). Verifier: main agent — PASS (diff read; build 0 warnings; 2266/2266).
- Smoke-check: in a temporary repository, `init --json` wrote `"reviewSkill": null` as the last field;
  `feature new` with a `config.json` without the field: ok; with `"reviewSkill": 5`: `config-invalid`, exit 1.
- Deviations: two extra test rows (blank string; read order). The implementer deleted untracked, git-ignored test-run
  output in `TestResults/` (2 TRX, 3 Cobertura files, 3 run folders) while cleaning up its own TRX; regenerable, not
  recoverable.

### Task T2 — agent facts for the default review skill (Status: done)

- Delivers: AC-6 (and the facts for D-2). Files: `docs/agent-capabilities.md` (row 11, §2.1, §4). Tests: n/a — document
  only. Packages: n/a.
- Implementer: sub-agent. Verifier: main agent — PASS; three key quotes re-checked at the vendor sources
  (`code-review-local.md:129`, Codex `review-agent/agents/openai.yaml`, Copilot "Will not modify code.").
- Smoke-check: n/a — no runnable change.
- Result: Claude Code bundled skill `code-review`; Copilot CLI built-in agent type `code-review` (an agent, not a skill);
  Codex CLI system skill `review-agent` (source only, `allow_implicit_invocation: false`).

### Task T3 — spec `skill-review` and template `review.md` (Status: done)

- Delivers: AC-1, AC-8 (spec), AC-7 (decisions written down). Files: `docs/specs/skill-review.md`, `review.md`,
  `TemplateContentTests.cs`. Tests: 3 new tests, 7 of 7 cases red on the old template, then green.
- Implementer: sub-agent. Verifier: main agent — PASS (2273/2273). The main agent added D-25 and D-26 to the spec
  (FR-7, FR-8, §7, §8) after the user decided the open point the implementer raised.
- Smoke-check: `init` copies `review.md` byte-identical to the embedded resource.
- Deviations: derived decisions S-1…S-6 (confirmed by the user, D-26); a `Reported before:` line in the template.

### Task T4 — skill, caller, scenarios (Status: done)

- Delivers: AC-2, AC-7, AC-9. Files: `skills/shade-kit-review/SKILL.md`, `skills/shade-kit-implement/SKILL.md` (review
  lines only), `tests/skills/shade-kit-review/evals.json`, `tests/skills/_fixtures/order-export/review/`,
  `FinishedSkillTests.cs`. Tests: `FinishedSkillTests` red on the old skill (1 of 3), then green.
- Implementer: sub-agent (wrote the files, checked every scenario setup). Verifier: main agent — PASS (2276/2276) and
  ran all ten scenario runs itself (workspace in the session scratchpad, not kept in the repository).
- Scenario results: with the skill 36/36, baseline 16/36 (S1 7/3, S2 10/6, S3 7/4, S4 5/1, S5 7/2 of 7/10/7/5/7). In
  S2 and S3 the nested review subagent called `Skill: code-review` and wrote the report; the main agent wrote none.
- Deviations: S3 uses the fixture report `review-3.md`, so it expects `review-4.md`; new fixture folder
  `order-export/review/`; the scenario agents asked in plain text instead of `AskUserQuestion` (no live human).

### Task T5 — documents (Status: done)

- Delivers: AC-10. Files: concept (§3.2, §4.2, §6.5, §9), `docs/work-packages.md`, `README.md`, `CLAUDE.md`,
  `tests/skills/README.md`, plus spec FR-11/§7 and agent-capabilities row 11 for the scenario evidence.
- Implementer: sub-agent. Verifier: main agent — PASS (diffs read; suite green).

### Rework runs

- **Rework A (C#, round 1):** M1 reader remark, N1 `ReviewSkill` doc, S1 per-severity theory, S2 `FR-9` trait on the
  `reviewSkill` rows, N4 `FR-32` only on a review `[Fact]`. Case counts 25→30, 51→51, 3→4; no case lost. PASS
  (2282/2282).
- **Rework B (text, round 1):** R-1 guard for `code-review`, M2–M6, S3–S5, N2, N3. PASS; a re-run of S2 showed the
  guarded call (`code-review high …`, no forbidden option) and the fallback to chain step 4 when `code-review` reviewed
  the session's working directory instead of the scenario repository.
- **Rework C (text, round 2):** path-target form for `code-review`, precise proof claim plus a new S2 expectation,
  blocking rule in `docs/work-packages.md`. PASS. The main agent qualified the same claim in concept §9.
- **Rework D (text, round 3):** fallback when the findings do not cover the whole change set; reason clause that also
  fits `manual`. Delta check by the main agent: PASS (2282/2282, start-check block unchanged).

## 7. Review

| Round | Report | Critical | Major | Minor | Suggestion | Nitpick | Rework done | Selected below Major | Deferred |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-12-feature-review-skill-uncommitted.md` | 0 | 1 | 6 | 5 | 4 | R-1 | all (D-27) | none |
| 2 | `docs/reviews/2026-12-12-feature-review-skill-uncommitted-round-2.md` | 0 | 0 | 3 | 1 | 2 | — | 3 Minor (D-28) | 1 Suggestion, 2 Nitpicks (D-28) |
| 3 | `docs/reviews/2026-12-12-feature-review-skill-uncommitted-round-3.md` | 0 | 0 | 1 | 0 | 1 | — | both (D-29) | none |

Part B per round: round 1 — 5 proven (executed) / 6 read-checked / 0 unproven, 0 decision departures, 0 scope findings;
round 2 — 3 proven (AC-1, AC-2, AC-4/AC-11) / 0 read-checked / 0 unproven for the re-checked ACs, 16 of 16 round-1
findings resolved; round 3 — 3 of 3 round-2 findings resolved, 0 decision departures.

Reviewer: `agent-skills:code-reviewer` with `cc-ai-dotnet:dotnet-reviewer`. Repeated findings: no finding came back
verbatim, but the `code-review` call form of chain step 3 was refined in three rounds (R-1 guard → path targets →
partial-coverage fallback). The cause is that what `code-review` reviews for a path target is not documented; only the
A5 walk-through can settle it.

## 8. Verify Before Committing

- D-9: `reviewSkill` is the last field of `config.json`, after `initializedWith` (your choice; the recommendation was
  before it) — `src/CreativeCoders.ShadeKit.Core/Config/ShadeKitConfig.cs`, spec `cli-init-command` §6.3.
- D-20: without `origin/HEAD` the helper asks for the base in every Implement round (your choice) —
  `skills/shade-kit-review/SKILL.md` step 2.
- S-1: a lowered quality bar without an accepted reason is `Critical`, so DOD-06 also blocks through DOD-05 —
  `review.md` rubric.
- Chain step 3 on Claude Code: the path-target form `code-review high <changed path> …` is not proven by a run —
  spec §7 (c).
- The scenario results were graded by the main agent of this run, and S1/S5 proved only the plain-text question
  fallback — spec §7, `tests/skills/README.md`.
- In the S2 re-run the helper waited for the report with a shell loop, although the skill says not to poll on Claude
  Code (observation, not a finding).
- `docs/reviews/` is new in the repository (three review reports of this run). Decide whether to commit it.
- `TestResults/`: older untracked test-run output was deleted by the T1 implementer (regenerable).

## 9. Open Items

- Deferred (D-28): round-2 Suggestion — record the `code-review` options and levels and the Copilot write question in
  `docs/agent-capabilities.md` row 11 / §2.1; round-2 Nitpick — `shade-kit-review` is checked twice in
  `FinishedSkillTests` (theory row and FR-32 Fact); round-2 Nitpick — `AssertConfigInvalidNamingReason` asserts
  `NotContain("'report'")` for every row, and its comment says "schema order".
- A5 walk-through (spec §7): `code-review` with path targets in a top-level session in the target repository (mixed
  committed and uncommitted changes, a deleted file); Copilot CLI (`code-review` agent writes the file? fallback);
  Codex CLI (`$review-agent` in a delegation message); `branch` scope with and without `origin/HEAD`; S1 and S5 with
  `AskUserQuestion` in a top-level session, graded by someone other than the author.
- DOD-05 does not yet fail an unreadable newest report (spec §7); the DoD template or `shade-kit-checklist` must add it.
- B6 decides how `shade-kit-implement` reads `Blocking` and what it records in `verification.md`.
- Blocked tasks: none. Skills the user named that could not be loaded: none.

## 10. Final Verification

- Build: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- Full suite: `dotnet test ShadeKitCore.slnx` → 2282 passed / 0 failed / 0 skipped.
- Smoke-check: `init --json` and `feature new` in a temporary repository (T1); `init` copies `review.md`
  byte-identical (T3).
- Files changed: 22 entries in `git status --porcelain` before this report — 17 modified, 5 untracked
  (`docs/reviews/`, `docs/specs/skill-review.md`, `FinishedSkillTests.cs`, `tests/skills/_fixtures/order-export/review/`,
  `tests/skills/shade-kit-review/`); plus this report.

## 11. Skill-Invocation Log

Task T1 — config key `reviewSkill`
  [x] cc-ai-dotnet:dotnet-fundamentals — invoked before the first write (implementer turn 1; checked by the main agent)
  [x] cc-ai-dotnet:dotnet-tester — invoked before the first write (implementer turn 1; checked by the main agent)
  [x] cc-ai-dotnet:dotnet-xmldocs — invoked before the first write (implementer turn 1; checked by the main agent)
Task T2 — agent facts
  [n/a] implementation skills — no production code and no test in this task (document `docs/agent-capabilities.md` only)
Task T3 — spec and template
  [x] cc-ai-dotnet:dotnet-tester — invoked before the first write of `TemplateContentTests.cs` (implementer turn 1)
  [n/a] cc-ai-dotnet:dotnet-fundamentals — no C# production code in this task (template is Markdown)
Task T4 — skill and scenarios
  [x] skill-creator:skill-creator — invoked before the first write (implementer turn 9; first write turn 12)
  [x] cc-ai-dotnet:dotnet-tester — invoked before the first write of `FinishedSkillTests.cs` (implementer turn 10)
Task T5 — documents
  [n/a] implementation skills — documents only, no code and no test
Rework A — R1 findings M1, N1, S1, S2, N4
  [x] cc-ai-dotnet:dotnet-fundamentals — implementer turn 1, first write turn 9
  [x] cc-ai-dotnet:dotnet-tester — implementer turn 1
  [x] cc-ai-dotnet:dotnet-xmldocs — implementer turn 1
Rework B — R-1, M2–M6, S3–S5, N2, N3
  [x] skill-creator:skill-creator — implementer turn 4, first write turn 5
Rework C — round-2 Minor 1–3
  [x] skill-creator:skill-creator — implementer turn 2, first write turn 9
Rework D — round-3 Minor and Nitpick
  [x] skill-creator:skill-creator — implementer turn 2, first write turn 5
Verification (main agent)
  [x] cc-ai-dotnet:dotnet-fundamentals, cc-ai-dotnet:dotnet-tester, cc-ai-dotnet:dotnet-xmldocs — loaded before the T1
      verification
  [x] skill-creator:skill-creator — loaded before the T4 verification and the scenario runs
