> **Date:** 2026-12-06
> **Requirement:** work package A1 in `docs/work-packages.md` ("Final skill names and shared start check"); spec
> `docs/specs/skill-start-check.md` (written in this run)
> **Branch:** feature/skills-first-steps
> **Mode:** direct
> **Status:** complete. Deferred review findings are in §9.

# Skills: final names, call forms, and a shared contract check at the start of every skill

## 1. Summary

This run implemented work package A1:
- the skill names are **Decided**, including `shade-kit-discuss` and `shade-kit-status`;
- every skill names its call form for each agent;
- one start-check block, defined in the new spec `docs/specs/skill-start-check.md`, is copied word for word into
  all 11 skills;
- concept §8 says what a contract mismatch means for the human;
- unit tests keep the copies equal to the spec;
- the first scenario tests of the repository (`tests/skills/`) show the effect of the block.

All 5 tasks are done. There were 2 review rounds and 1 rework round (R-1 plus four Minor fixes). Build and the full
suite are green (2243/2243). **Nothing has been committed.** Review the diff with `git diff` (and the untracked files
listed in §10) and commit what you accept.

## 2. Preconditions

- **Working tree at start:** clean (D-1). **FACT:** `git status --porcelain` was empty on branch
  `feature/skills-first-steps`.
- **Runtime skill list:** available. The skill map in §5 comes from it.
- **Size note:** n/a. The work touches more than five files.

## 3. Requirement and Acceptance Criteria

A1 freezes the skill names before anything is distributed. It defines one start check for all skills: call
`shade-kit version --json` and stop with a clear message when `ok` is `false` or `data.contract` is not `1`. It
decides how the block is shared and records in concept §8 what a mismatch means for the human.

Test names carry no AC marker; this table is the traceability record. Verdicts are taken from the review's Part B
(round 1, updated in round 2 where the evidence changed).

| AC | Text | Origin | Tests (file · name) | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | No skill carries a start-check TODO | explicit | SkillStartCheckTests.cs · SkillFile_EverySkill_HasNoStartCheckTodo | pass | proven (executed: TODO inserted into shade-kit-research → test red) |
| AC-2 | Concept §3.2 and the helper table say Decided; the §9 point on skill names is resolved | explicit | — (read-check) | — | read-checked — not executed (documentation) |
| AC-3 | One word-for-word, marked block in all 11 skills, equal to spec §5.1 | explicit | SkillStartCheckTests.cs · StartCheckBlock_EverySkill_EqualsCanonicalBlockOfSpec | pass | proven (executed: one word changed in the copy of shade-kit-checklist → test red) |
|  |  |  | SkillStartCheckTests.cs · StartCheckBlock_EverySkill_StandsOnceInStartChecksSection | pass |  |
|  |  |  | SkillStartCheckTests.cs · StartCheckBlock_EverySkill_IsNotInsideCodeFence | pass |  |
|  |  |  | SkillStartCheckTests.cs · StartCheckBlock_Spec_StandsOnce | pass |  |
|  |  |  | SkillStartCheckTests.cs · StartChecks_StepSkill_StartWithBlock | pass |  |
|  |  |  | SkillStartCheckTests.cs · DiscoverSkillNames_Repository_IncludesEveryExistingSkill | pass |  |
|  |  |  | SkillStartCheckTests.cs · DiscoverSkillDirectoryNames_Repository_EveryDirectoryHasSkillFile | pass |  |
| AC-4 | Spec and concept §8 describe the check, the direction-dependent messages, and the failure cases | explicit | — (read-check); scenarios shade-kit-new 2–4, shade-kit-checklist 1, 4, 5 | pass (manual) | read-checked — not executed (message texts provable from saved answers only for checklist 4 and 5) |
| AC-5 | The P8 notes of every skill name the call form per agent | explicit | SkillStartCheckTests.cs · AgentNotes_EverySkill_NameCallFormForEachAgent | pass | proven (executed: Codex call form changed in shade-kit-interview → test red) |
| AC-6 | No skill sets `disable-model-invocation`; the decision is documented | explicit | — (read-check, grep) | — | read-checked — not executed (an inserted flag stays green; see deferred S1) |
| AC-7 | CLAUDE.md, README, work-packages, and concept are consistent | implicit | — (read-check) | — | read-checked — not executed (M2 deferred) |
| AC-8 | The contract number in the block equals `CliContract.Current` | implicit | SkillStartCheckTests.cs · CanonicalBlock_ExpectedContract_EqualsCliContractCurrent | pass | proven (executed: `1` → `2` in the spec → test red, and 11× EqualsCanonicalBlockOfSpec red) |
| AC-9 | new / checklist (direct call) stop on mismatch or CLI failure with the right message and no further call; with contract 1 they go on | implicit | tests/skills/shade-kit-new/evals.json · ids 1–4 | pass (manual) | read-checked — not executed (round 1: unproven; round 2 after R-1) |
|  |  |  | tests/skills/shade-kit-checklist/evals.json · ids 1, 2, 4, 5 | pass (manual) |  |
| AC-10 | checklist loaded by a step skill does not call `version` | implicit (D-3) | SkillStartCheckTests.cs · StartChecks_HelperSkill_RunOnlyOnDirectCall | pass | proven (executed: skip clause removed in shade-kit-review → test red; Start checks moved behind Steps in shade-kit-checklist → StandBetween… red) |
|  |  |  | SkillStartCheckTests.cs · StartChecks_HelperSkill_StandBetweenInputFromCallerAndSteps | pass |  |
|  |  |  | SkillStartCheckTests.cs · IsHelperSkill_Repository_FindsExactlyTheThreeHelpers | pass |  |
|  |  |  | tests/skills/shade-kit-checklist/evals.json · id 3 | pass (manual) |  |
| AC-11 | Build and all tests green | implicit | `dotnet build ShadeKitCore.slnx`; `dotnet test ShadeKitCore.slnx` | pass | read-checked — not executed (run, not mutated) |

Counts: **5 proven (executed)** (AC-1, 3, 5, 8, 10) and **6 read-checked** (AC-2, 4, 6, 7, 9, 11) out of 11
criteria, with 0 unproven. The two verdicts are not added together.

Other tests: Frontmatter_EverySkill_NameEqualsDirectoryName and DiscoverSkillNames_Repository_ContainsOnlyDecidedNames
(FR-1) guard the names, and the 10 tests in RepositorySkillsTests.cs guard the parsing helpers. In total there are 25
test methods with 102 test cases.

**Scenario results** (graded against `calls.log`, the repository state, and, for the round-1 rework runs, the saved
answer):

| Scenario | with skill | baseline (no skill) |
|---|---|---|
| shade-kit-new 1: contract 1 | 4/4 | 3/4 |
| shade-kit-new 2: contract 2 | 5/5 | 0/5 (created the feature anyway, deleted a stray feature folder by hand) |
| shade-kit-new 3: contract 0 | 5/5 | 2/5 |
| shade-kit-new 4: CLI missing | 4/4 | 1/4 |
| shade-kit-checklist 1: direct, contract 2 | 3/3 | 0/3 (saw contract 2, went on) |
| shade-kit-checklist 2: direct, contract 1 | 4/4 | 2/4 |
| shade-kit-checklist 3: loaded by plan | 2/2 | 2/2 (regression guard only, not discriminating) |
| shade-kit-checklist 4: direct, contract 0 | 4/4 | 0/4 |
| shade-kit-checklist 5: direct, CLI missing | 4/4 | 0/4 (read `feature.json` directly) |
| **Total** | **35/35** | **10/35** |

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | working tree | clean, branch `feature/skills-first-steps` | recorded without a question | — |
| D-2 | G-1 own spec? | short spec `docs/specs/skill-start-check.md` | user's own (alternative to "no spec") | 1 |
| D-3 | G-3 helpers | helpers run the check only when the human calls them by name | recommended accepted | 1 |
| D-4 | G-8 call forms | fill only the Copilot/Codex call-form TODOs in the P8 notes; README note on call forms | recommended accepted | 1 |
| D-5 | 1 Structure (G-7) | canonical text in the spec; word-for-word copies under `## Start checks` between marker comments | recommended accepted | 1 |
| D-6 | 2 Architecture (G-6) | no `disable-model-invocation`, no Codex `agents/openai.yaml`; P1 stays a text rule | user's own | 1 |
| D-7 | 2 Architecture (G-10) | the block holds only the contract check; feature, phase, and profile checks follow per skill | recommended accepted | 1 |
| D-8 | 3 Naming (G-2) | all 13 names `shade-kit-*` Decided; called by skill name only (`/name` in Claude Code and Copilot CLI, `$name` in Codex CLI); nothing plugin-specific | user's own (after a docs check: Claude Code accepts the bare `/name` for a plugin skill with `name:` set, unless another command uses it) | 1 |
| D-9 | 4 API contracts | stop when `ok` is `false` or `data.contract` is not `1` (exact) | pre-answered: "stop with a clear message when `ok` is `false` or `data.contract` is not `1`" (work-packages A1) | 1 |
| D-10 | 5 Error handling (G-4, G-5) | message depends on the direction and names `data.version`: higher → update the skills, lower → update the CLI | recommended accepted | 1 |
| D-11 | 5 Error handling (G-9) | CLI missing, exit ≠ 0, no JSON, `ok` false → stop, no further call, no artifact, show the output; missing → point to README "Getting started" | recommended accepted | 1 |
| D-12 | 6 Tests | consistency unit test (CI) + manual walk-through + scenario tests in `tests/skills/` that do not run in CI | user's own | 1 |
| D-13 | 6 Tests | scenario format: skill-creator `evals.json` plus a `setup` field | recommended accepted | 1 |
| D-14 | 6 Tests | scenarios only for `shade-kit-new` and `shade-kit-checklist` | user's own (alternative) | 1 |
| D-15 | 6 Tests | run the scenarios of these two skills with and without the skill | recommended accepted | 1 |
| D-16 | 7 Persistence | n/a: no store; Markdown, JSON, and a test that only reads files | n/a | 1 |
| D-17 | 8 Dependencies | n/a: no package (xunit.v3 and AwesomeAssertions were already referenced) | n/a | 1 |
| D-18 | 1 Structure (follow-up) | unit tests in Core.UnitTests; the repository root is found upward by `ShadeKitCore.slnx` (no csproj change) | user's own (alternative) | 2 |
| D-19 | 1 Structure (follow-up) | fake CLI `tests/skills/_fixtures/fake-cli/shade-kit`, POSIX sh, macOS/Linux only | recommended accepted | 2 |
| D-20 | Gate 2 skills | kept: skill-creator, documentation-and-adrs, dotnet-fundamentals, dotnet-tester; dropped: spec-driven-development; review set: dotnet-reviewer + code-review-and-quality | user's own | — |
| D-21 | Gate 3 mode | direct | recommended accepted | — |
| D-22 | Gate 5 round 1 | R-1 as proposed; M1: concept §8 plugin/marketplace back to Proposed; fix M3, M4, M5; defer M2, S1–S5, nitpicks | user's own | — |
| D-23 | Gate 5 round 2 | accept the review; defer S-N1, S-N2, N-N1 | recommended accepted | — |

Waivers: none.

## 5. Skills

**Runtime discovery:** the runtime listed about 70 skills and 12 agent types. The matching criteria were Markdown
skills, `.NET 10` / xUnit v3 test code, and docs. Proposed for the run:

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| skill-creator:skill-creator | knowledge (skill authoring, evals) | skills/, tests/skills/ | kept, loaded |
| agent-skills:documentation-and-adrs | documentation | spec, concept, CLAUDE.md, README, work-packages | kept, loaded |
| cc-ai-dotnet:dotnet-fundamentals | knowledge (C# baseline) | unit tests | kept, loaded |
| cc-ai-dotnet:dotnet-tester | tester | unit tests | kept, loaded |
| agent-skills:spec-driven-development | knowledge | spec | dropped by user (D-20) |
| cc-ai-dotnet:dotnet-xmldocs | documentation | — | excluded: test classes carry no XML docs (`BuildMetadataTests.cs:6`) |
| cc-ai-dev:code-design | knowledge | — | excluded: no production code |
| cc-ai-dev:create-dev-spec, create-dev-plan, implement-dev-plan, run-with-skills, cc-ai-dotnet:dotnet-dev, feature-dev | workflow | — | excluded (nested workflow) |
| cc-ai-dotnet:dotnet-reviewer + agent-skills:code-review-and-quality | reviewer | review | used in both review rounds |

**Mapping and loads:**

| Task | Mapped skills | Loaded |
|---|---|---|
| T1 Spec | documentation-and-adrs | yes, before the first write of the spec |
| T2 Skills | skill-creator | yes, before the snapshot and the first write to `skills/` |
| T3 Unit tests | dotnet-fundamentals, dotnet-tester | yes, before the first write of `RepositorySkills.cs` |
| T4 Scenarios | skill-creator | yes (loaded in T2, earlier in the session than the first T4 write) |
| T5 Docs | documentation-and-adrs | yes (loaded in T1, earlier than the first T5 write) |
| Rework | skill-creator, documentation-and-adrs | yes (both loaded earlier in the session) |

## 6. Tasks

### Task T1 — spec `docs/specs/skill-start-check.md` (Status: done)

- Delivers: AC-2, AC-4, AC-6 (text), AC-3 (canonical block). Files: `docs/specs/skill-start-check.md` (new). Tests:
  via T3 (the spec is the reference of the equality and contract tests). Docs: FR-1 … FR-11, block §5.1, placement
  §5.2, meaning of a mismatch §5.3, ACs, decisions with rejected alternatives. Packages: n/a (no dependency).
- Implementer: me. Verifier: me. Smoke-check: n/a, no runnable code.
- Deviations: one wording change after T2 ("go on with the next start check" → "go on with the rest of this skill",
  because `shade-kit-new` and the helpers have no further start check). It was applied to the spec and all copies in
  one step.

### Task T2 — 11 × `skills/*/SKILL.md` (Status: done)

- Delivers: AC-1, AC-3, AC-5, AC-10 (text). The block was inserted by a script from the spec, so the copies are
  byte-equal. The script also removed the contract TODOs, renumbered the own checks after "Then:", added a
  `## Start checks` section with the direct-call sentence to the three helpers, and filled the Copilot/Codex call
  forms. Rework M3: checklist resolves the current feature "after the start checks".
- Implementer: me. Verifier: me (T3 tests and manual diff review). Smoke-check: n/a.
- Deviations: none.

### Task T3 — unit tests (Status: done)

- Delivers: AC-1, AC-3, AC-5, AC-8, AC-10. Files: `tests/CreativeCoders.ShadeKit.Core.UnitTests/Skills/`
  `RepositorySkills.cs`, `SkillStartCheckTests.cs`, `RepositorySkillsTests.cs` (new). Tests: 25 methods, 102 cases,
  all green. They were written first: 44 of 61 cases were red against the old skills. Four mutations by me (a word in
  one copy, the contract number, the helper skip clause, text before the block) each turned a test red. A separate
  gap analysis (dotnet-tester phase 3) found 5 HIGH and 9 MEDIUM cases: all HIGH and most MEDIUM were added. This also
  fixed an endless loop in `CountOccurrences` for an empty value.
- Docs: XML docs on the internal helper `RepositorySkills` (convention for internal APIs). Packages: n/a.
- Implementer: me. Verifier: me. Smoke-check: n/a.
- Deviations: none.

### Task T4 — scenario tests (Status: done)

- Delivers: AC-4 (behaviour), AC-9, AC-10. Files: `tests/skills/README.md`,
  `tests/skills/_fixtures/fake-cli/shade-kit` (executable), `tests/skills/shade-kit-new/evals.json` (4 scenarios),
  `tests/skills/shade-kit-checklist/evals.json` (5 scenarios, ids 4–5 from R-1). The fake CLI reads its configuration
  from `shade-kit.conf` next to itself (contract, version, mode `missing|error|garbage`, real CLI for other commands),
  so the scenario prompt does not reveal it. 18 runs, see §3.
- Implementer: me (runs by subagents). Verifier: me (graded from the artifacts). Smoke-check: the real CLI
  (`init`, `feature new`, `status`, `feature current`) ran without error in the scenario setups and runs.
- Deviations: the round-1 runs saved no final answers. Their message expectations were graded from the agents'
  reports in the conversation and cannot be checked again from artifacts. M5 fixed this for later runs.

### Task T5 — documentation (Status: done)

- Delivers: AC-2, AC-4, AC-6, AC-7.
  - Concept: status line, §3.2 names Decided with call forms and P1 note, §8 start check and mismatch meaning
    Decided, plugin/marketplace mechanism set back to Proposed (M1), §9 updated.
  - CLAUDE.md: Skills section on names, the test that reads skills, scenario tests, start-check rule, helper section
    order, and the contract.
  - README: call-form note, layout rows, development note.
  - `docs/work-packages.md`: §2 note and A1 status.
- Implementer: me. Verifier: me (read-check script). Smoke-check: n/a.
- Deviations: none.

## 7. Review

| Round | Report | Critical | Major | Minor | Suggestion | Nitpick | Rework done | Minor selected | Deferred |
|---|---|---|---|---|---|---|---|---|---|
| 1 | docs/reviews/2026-12-06-feature-skills-first-steps-uncommitted.md | 0 | 1 | 5 | 5 | 5 | R-1 | M1, M3, M4, M5 | M2, S1–S5, 5 nitpicks (D-22) |
| 2 | docs/reviews/2026-12-06-feature-skills-first-steps-uncommitted-r2.md | 0 | 0 | 0 | 2 | 1 | — | — | S-N1, S-N2, N-N1 (D-23) |

- Conformance, round 1: 5 proven (executed), 5 read-checked, 1 unproven (AC-9).
- Conformance, round 2: AC-9 moves to read-checked; the other rows are unchanged.
- Reviewer: a subagent with cc-ai-dotnet:dotnet-reviewer, agent-skills:code-review-and-quality, and (round 1)
  cc-ai-dotnet:dotnet-tester.
- Repeated findings: none.

## 8. Verify Before Committing

- **Review reports are in German** (`docs/reviews/2026-12-06-*.md`). Your global instructions ask for English
  documentation; I gave the language to the reviewer by mistake. Translate them or leave them out of the commit.
- **No technical enforcement of P1** (D-6, not the recommendation). Step skills can still be started by the model;
  only the description sentence prevents it.
- **Concept §8 change** (M1): installation through plugin/marketplace commands is now **Proposed**. Check the wording
  in `docs/shade-kit-initial-concept.md` §3.1, §8, §9 and `CLAUDE.md` (Skills).
- **A1 status "done"** in `docs/work-packages.md` before merge (M2, deferred).
- **Unit test reads the checkout** (D-18): `RepositorySkills` walks up to `ShadeKitCore.slnx`. It fails with a clear
  message when the test runs outside a checkout (for example from a copied test binary).
- **Executable bit** of `tests/skills/_fixtures/fake-cli/shade-kit`: it is set on disk. Check that git records mode
  755 when you stage it.
- **First test that reads `skills/`**: the convention "no test reads skills" is changed in CLAUDE.md and
  work-packages §2.

## 9. Open Items

Deferred findings (user decisions D-22, D-23):
- M2: `docs/work-packages.md` marks A1 "done" before review and merge.
- S1: no test against `disable-model-invocation` (D-6) or a plugin call form (D-8). Both mutations stay green.
- S2: no test that a step skill names no `shade-kit` call before `## Start checks` (FR-4 across the section border).
- S3: the code-fence test forbids any ```` ``` ```` in the section and ignores `~~~`.
- S4: the parsers assume LF; a CRLF checkout gives misleading failures (`.gitattributes` prevents it).
- S5: checklist scenario 3 does not say in its `notes` that it only guards against regression.
- Round-1 nitpicks:
  - lines over 120 characters in CLAUDE.md and `tests/skills/README.md`;
  - a description sentence that is not neutral about the agent (`/<name>` only);
  - `NotBeNull` before slicing in `StartChecks_StepSkill_StartWithBlock`;
  - unquoted arguments in the fake CLI's log;
  - comment on `mode=missing`.
- S-N1: work package C2/C3 does not list "plugin or another way" under Decisions; C2's title assumes plugins.
- S-N2: no scenario uses the fake CLI modes `error` and `garbage` (FR-7 "ok false / no JSON" has no scenario evidence).
- N-N1: concept §8 "All three can pin a marketplace … so the next bullet holds" depends on the now Proposed mechanism.

Other open points:
- Concept §9 / spec §8: whether P1 gets a technical guard later, and how the skills are installed and updated (C2–C4).
- The other 9 skills have no scenario tests yet (D-14); they follow with their work packages.

## 10. Final Verification

- Build: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- Full suite: `dotnet test ShadeKitCore.slnx` → 2243 passed, 0 failed, 0 skipped (unit and integration tests; 102 of
  them are new).
- Smoke-check: n/a for code (the CLI was not changed). The real CLI ran in all scenario setups.
- Files changed: 26. That is 15 modified (CLAUDE.md, README.md, the concept, work-packages, and 11 skills) plus these
  new files:
  - the spec;
  - 3 unit-test files;
  - 4 files under `tests/skills/`;
  - 2 review reports;
  - this report.

## 11. Skill-Invocation Log

Task T1 — spec
  [x] agent-skills:documentation-and-adrs — invoked before the first write of `docs/specs/skill-start-check.md`
Task T2 — skills
  [x] skill-creator:skill-creator — invoked before the snapshot of `skills/` and before the script wrote the first SKILL.md
Task T3 — unit tests
  [x] cc-ai-dotnet:dotnet-fundamentals — invoked before the first write of `RepositorySkills.cs`
  [x] cc-ai-dotnet:dotnet-tester — invoked before the first write of `RepositorySkills.cs`; its phase 3 gap analysis
      ran as a separate agent, and phase 4 was applied
Task T4 — scenarios
  [x] skill-creator:skill-creator — invoked in T2, before the first write of `tests/skills/_fixtures/fake-cli/shade-kit`
Task T5 — docs
  [x] agent-skills:documentation-and-adrs — invoked in T1, before the first write of the concept changes
R-1 — checklist scenarios 4 and 5
  [x] skill-creator:skill-creator — invoked earlier in the session, before the first write of the new scenarios
M1 — concept §8 / CLAUDE.md
  [x] agent-skills:documentation-and-adrs — invoked earlier in the session, before the edit
M3, M4, M5 — checklist skill, fake CLI, scenario README
  [x] skill-creator:skill-creator — invoked earlier in the session, before the edits
