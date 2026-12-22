> **Date:** 2026-12-22
> **Requirement:** `docs/draft/cli-skill-install.md` (replaced by the spec, see D-2)
> **Spec:** `docs/specs/cli-skill-install.md` (written in this run)
> **Branch:** feature/skill-install
> **Mode:** sub-agents, sequential; the main agent was the verifier (D-24)
> **Status:** complete. Nothing ran on Windows or Linux yet; what only CI can prove is in §8.

# `shade-kit install`, `update`, `uninstall`: install the skills for the agents

## 1. Summary

The CLI now carries the 12 skills and copies them into the user-level skills folders of Claude Code, GitHub Copilot CLI,
OpenAI Codex CLI, and Google Antigravity. A manifest records what lies where, and a skill that was changed by hand is
never overwritten or deleted without `--force`. All six planned tasks are done, with two review rounds and one rework
round. The first review found a real defect (skills of another agent deleted when two spellings name the same folder on
macOS); it is fixed. The suite grew from 2428 to 3023 tests, all green on macOS.

**Nothing has been committed.** Review the diff and commit what you accept.

## 2. Preconditions

- Working tree at start: clean, after the user had committed the draft and the research notes (D-1).
- Runtime skill list: available.
- Size note: n/a, the change has six tasks and touches far more than five files.
- Tooling: Serena had no active language server and the tokensave server was not connected, so the run used the built-in
  read, search, and edit tools.

## 3. Requirement and Acceptance Criteria

The draft asks for three commands that copy the skills embedded in the CLI to the agents' user-level folders, keep them
at the version of the CLI, and remove them. Skills run through a transformation pipeline first (without steps for now),
and changes made by hand are protected.

UT = `tests/CreativeCoders.ShadeKit.Core.UnitTests/Skills`, IT = `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests`.
All tests pass. The AC numbers are those of the spec. "Proven" means that a reviewer broke the code in a copy and saw a
test of that criterion fail; the details are in the review reports (§7).

| AC | Text | Origin | Tests | Verdict |
|---|---|---|---|---|
| AC-1 | Every skill is embedded, byte for byte | explicit | UT `EmbeddedSkillSourceTests` | proven (executed, round 1) |
| AC-2 | `install` writes to the folder of each named agent; Copilot and Codex share one copy | explicit | UT `Install_AllAgents_WritesThreeFolders`, `Install_CopilotAndCodex_WritesOneSharedCopy`; IT `Install_ChildProcessWithHome_WritesBelowHome` | proven (executed, round 1) |
| AC-3 | A missing or unknown agent is a usage error, nothing is written | explicit | UT `SkillAgentsTests`, `Install_`/`Uninstall_UnknownAgent_ReturnsUsageErrorAndWritesNothing`; IT `SkillUsageTests` | proven (executed, round 1) |
| AC-4 | Running `install` again leaves equal skills alone and replaces outdated ones | explicit | UT `SkillPlannerNewFolderTests`, `Install_Again_LeavesEverythingUnchanged` | proven (executed, round 1) |
| AC-5 | `update` covers every agent: rewrites, adds, removes | explicit | UT `Update_OlderSkills_UpdatesEveryAgent`, `Plan_SkillNoLongerShipped_Removes`, `Plan_NewSkillInCli_CreatesForEveryAgent`; IT `Update_SkillsOfOlderCli_BringsEveryAgentToShippedSkills` | proven (executed, round 1) |
| AC-6 | Skills move when the folder of an agent changes | explicit | UT `SkillPlannerMoveTests`, `Update_ManifestNamesOldFolder_MovesSkills` | proven (executed, round 1) |
| AC-7 | `uninstall` works from the manifest and keeps files another agent uses | explicit | UT `SkillPlannerRemovalTests`, `SkillUninstallServiceTests`; IT `Uninstall_AgentsWithSharedFolder_DeletesFilesWithLastAgent` | proven (executed, round 1) |
| AC-8 | One conflict stops the run before the first write; all are listed | explicit | UT `…_Conflict_WritesNothingAndWarnsPerConflict`, `Plan_SeveralConflicts_ReportsAll`; IT `Run_ChangedAndReplacedSkills_FailsWithEveryConflictAndLeavesFiles` | proven (executed, round 1) |
| AC-9 | `--force` overwrites conflicts without a backup | explicit | UT `…_ConflictWithForce_Overwrites`; IT `Install_ForceAtAnyPosition_ReplacesChangedSkill` | proven (executed, round 1) |
| AC-10 | Manifest shape, hash after the transformation, saved after each skill change | explicit | UT `SkillManifestStoreTests`, `SkillHashTests`, `Plan_PipelineChangesFiles_RecordsHashOfTransformedFiles`, `Install_FailureAfterFirstSkill_ManifestHoldsFirstSkill` | proven (executed, round 2); partly unproven in round 1 |
| AC-11 | An invalid manifest is an error and never replaced | explicit | UT `Load_InvalidManifest_ReturnsManifestInvalid`, `…_InvalidManifest_FailsAndKeepsManifest` | proven (executed, round 2) |
| AC-12 | Only `shade-kit-*` folders, extra files are kept, a linked skill folder is foreign | explicit | UT `SkillFilesTests`, `SkillFilesOnDiskTests`, `Plan_LinkedSkillFolder_ReportsSkillNotManaged`, `Plan_OtherFoldersInSkillsFolder_AreNotTouched` | proven (executed, round 2) |
| AC-13 | The pipeline is ordered, decides by target, keeps name and start-check block; UTF-8 with LF | explicit | UT `SkillPipelineTests` | proven (executed, round 1); "uses no disk" was only read |
| AC-14 | `--json` writes one envelope; text output; works outside a git repository | explicit | IT `SkillCommandTests`, `SkillInstallationTextRendererTests`, `UsageErrorBoundaryTests` | proven (executed, round 1) |
| AC-15 | CLI contract stays `1`; documents and start check are updated | explicit | UT `Readme_SkillInstallSection_NamesCommandsAndCodes`, `StartCheckBlock_NewerCli_NamesUpdateCommand`, existing block and contract tests | read-checked — not executed (no test reads most of the documents) |
| AC-16 | An IO failure gives `io-error`; a later run completes the rest | implicit | UT `Install_WriteFails_ReturnsIoError`, `Install_AfterFailedRun_CompletesTheRest`, `Install_WriteFailsWhenVersionDropsFile_KeepsDroppedFile`, `…_UserFolderUnknown_ReturnsIoError` | proven (executed, round 1) |
| AC-17 | Nothing installed: exit 0 and `nothing-installed` | implicit | UT `Update_NoOrEmptyManifest_WarnsNothingInstalled`, `Uninstall_AgentNotInstalled_WarnsNothingInstalled`; IT `Run_NothingInstalled_SucceedsWithOnlyWarning` | proven (executed, round 1) |
| AC-18 | No test touches the real user folder | explicit | IT `InstallUpdateUninstall_TemporaryUserFolder_LeavesOnlyManifest`, `ShadeKitProcessTests` | proven (executed, round 2), macOS only |
| AC-19 | Two skills folders that are the same place are one shared folder | user, after task 1 | UT `SkillFolderResolverTests`, `Uninstall_LinkTargetInOtherSpelling_KeepsFilesOfOtherAgent`; IT `Uninstall_ClaudeFolderLinkedToAgentsFolder_KeepsFilesForCodex` | proven (executed, round 2) |

**18 proven (executed), 1 read-checked, 0 unproven.**

## 4. Decisions

The numbers are those of this run. The decisions log of the spec has the same D-2 to D-20; its D-21 to D-27 are numbered
on their own (last column).

| ID | Point | Decision | Origin | Round | Spec |
|---|---|---|---|---|---|
| D-1 | Working tree | The user committed first; the tree was clean at `a7c07f4` | recommended accepted | — | — |
| D-2 | G-1 spec | Write the spec, delete the draft | recommended accepted | 1 | D-2 |
| D-3 | G-2 nothing installed | Success with the warning `nothing-installed` | recommended accepted | 1 | D-3 |
| D-4 | G-3 config variables | Ignore variables such as `CLAUDE_CONFIG_DIR` | recommended accepted | 1 | D-4 |
| D-5 | G-4 start check | The block names `shade-kit update`, in its spec and all skills | recommended accepted | 1 | D-5 |
| D-6 | 1 Structure | `Core/Skills/` with `Manifest/`, `Planning/`, `Transformation/`; CLI folders `Install/`, `Update/`, `Uninstall/` | recommended accepted | 1 | D-6 |
| D-7 | 2 Architecture (G-5) | New class `SkillFiles` instead of reusing `RepositoryFiles` | user's own | 1 | D-7 |
| D-8 | 2 Architecture | Pure planner plus one executor | recommended accepted | 1 | D-8 |
| D-9 | 3 Naming | Prefix `Skill` | recommended accepted | 1 | D-9 |
| D-10 | 4 Contracts (G-6) | Error `skill-conflict` plus one warning per conflict | recommended accepted | 1 | D-10 |
| D-11 | 4 Contracts | Result data grouped by skills folder | recommended accepted | 1 | D-11 |
| D-12 | 4 Contracts | Text output lists every skill | recommended accepted | 1 | D-12 |
| D-13 | 5 Errors (G-7) | Every file is replaced atomically | recommended accepted | 1 | D-13 |
| D-14 | 5 Errors (G-7) | `--force` replaces a link itself, never its target | recommended accepted | 1 | D-14 |
| D-15 | 5 Errors (G-7) | A different file at the path of a new skill file is a conflict | recommended accepted | 1 | D-15 |
| D-16 | 5 Errors | Unknown user folder: `io-error` | recommended accepted | 1 | D-16 |
| D-17 | 6 Tests (G-8) | In-process tests everywhere; writing child processes only on Linux and macOS | recommended accepted | 1 | D-17 |
| D-18 | 7 Persistence (G-9) | An empty manifest stays after the last `uninstall` | user's own | 1 | D-18 |
| D-19 | 8 Dependencies | n/a: hashing, JSON, and resources are part of .NET (checked against `Directory.Packages.props` and every csproj) | n/a | 1 | D-19 |
| D-20 | 4 Contracts | `agents` and `result` describe the state after the run | recommended accepted | 2 | D-20 |
| D-21 | Gate 2 | Decision table confirmed, with the items the draft marks as Proposed | recommended accepted | — | — |
| D-22 | Gate 2 | Skills and reviewer, see §5 | user's selection | — | — |
| D-23 | Gate 3 | Six tasks | recommended accepted | — | — |
| D-24 | Gate 3 | One sub-agent per task; the main agent verifies | user's own | — | — |
| D-25 | Gate 3 | Sequential | recommended accepted | — | — |
| D-26 | After task 1 | A changed skill also stops `uninstall` when its files stay for another agent | recommended accepted | — | D-22 |
| D-27 | After task 1 | Linked skills folders are detected and treated as one | user's own | — | D-26 |
| D-28 | After task 1 | Four details: empty folder, equal content, links inside a skill, leftover old file | recommended accepted | — | D-21, D-23 to D-25 |
| D-29 | Gate 5, round 1 | Rework as proposed, and all eight selectable lower findings | user's selection | — | D-27 (`.DS_Store`) |
| D-30 | Gate 5, round 2 | Fix both open findings, no third review round | recommended accepted | — | — |

Waivers: none.

## 5. Skills

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| `cc-ai-dotnet:dotnet-fundamentals` | knowledge | implementation | kept |
| `cc-ai-dev:code-design` | knowledge | implementation | kept |
| `cc-ai-dotnet:dotnet-tester` | tester | implementation | kept |
| `cc-ai-dotnet:dotnet-xmldocs` | documentation | implementation | kept |
| `mattpocock-skills:writing-for-agents` | documentation | documents task | dropped by the user (not selected, D-22) |
| `mattpocock-skills:tdd` | knowledge | excluded, redundant | stayed excluded |
| `cc-ai-dotnet:dotnet-nuget-manager` | tooling | excluded unless a package changes | stayed excluded (D-19) |
| `cc-ai-dotnet:dotnet-dev`, `feature-dev:feature-dev` | workflow | excluded, nested workflow | stayed excluded |
| `cc-ai-dotnet:dotnet-reviewer` | reviewer | review | used in both rounds |
| `feature-dev:code-reviewer` | review agent | review, fallback | not chosen (D-22) |

| Task | Mapped skills | Loaded by the implementer (its report) |
|---|---|---|
| #1 to #5, rework | `dotnet-fundamentals`, `code-design`, `dotnet-tester`, `dotnet-xmldocs` | all four |
| #6 | `dotnet-tester` | `dotnet-tester` |

The main agent loaded the four implementation skills as well, before task 1, to verify against the same rules.

## 6. Tasks

The verifier of every task was the main agent: build, both test projects, planned tests against their criteria, scope,
and reading the production code (task 6: the documents and tests). All tasks passed at the first attempt. No task changed
a package.

### Task #1: Spec, embedded skills, pipeline (done)

- Delivers AC-1, AC-13. All 8 planned tests present, no renames.
- Files: the spec, the Core csproj, `EmbeddedSkillSource`, `ShippedSkill`, `SkillTarget`, `Transformation/*`; the draft
  deleted. Extra types: `SkillFile`, `SkillTransformationContext`.
- Smoke-check: n/a, no command yet.

### Task #2: Manifest, target folders, file access (done)

- Delivers AC-10, AC-11, AC-12, the parsing part of AC-3. Three planned tests renamed to match the method names
  (`DeleteFiles_…`, `RemoveLinkOrFile_…`, `WriteFile_…`).
- Files: `Manifest/*`, `SkillFiles`, `SkillHash`, `SkillTargets`, `SkillAgents`, `UserFolder`, `ShadeKitCodes`.
- Deviations: extra types `SkillManifestFormat`, `SkillManifestDocument`, `SkillPathComparer`; additions to
  `FaultyFileSystem`. The tests were never seen failing for missing behavior, only for a syntax error; the implementer
  made up for it with 15 mutations, by its own statement.
- Smoke-check: n/a.

### Task #3: Planner and link resolver (done)

- Delivers the rules of AC-4 to AC-9, AC-12, AC-19. All planned tests present, no renames.
- Files: `Planning/*`, `SkillFolderResolver`, `SkillDirectoryReport`.
- Smoke-check: n/a.

### Task #4: Executor and services (done)

- Delivers AC-2, AC-5 to AC-11, AC-16, AC-17. All planned tests present, no renames.
- Files: `SkillPlanExecutor`, `SkillRunner`, the three services with interfaces and requests, `SkillInstallationData`.
- Smoke-check: n/a.

### Task #5: CLI commands and integration tests (done)

- Delivers AC-3, AC-14, AC-18, and AC-2, AC-5, AC-7, AC-8, AC-19 on real files. All planned tests present; the unknown
  option and positional argument cases are separate tests.
- Files: `Install/`, `Update/`, `Uninstall/`, `SkillInstallationTextRenderer`, `ShadeKitApp`, `UsageErrorBoundary`.
- `ShadeKitProcess` refuses to run these commands without a temporary user folder.
- Smoke-check: run by the implementer and repeated by the main agent, see §10. The single-file binary for osx-arm64
  installed all 12 skills, identical to `skills/` (implementer's run).

### Task #6: Start check and documents (done)

- Delivers AC-15. Both planned tests present, no renames.
- Files: 12 `SKILL.md` files, `skill-start-check.md`, concept, work packages, README, `PACKAGE.md`, CLAUDE.md, three
  `evals.json`.
- Deviations: four more documents that still described the plugin plan (`agent-capabilities.md`,
  `agent-antigravity-support.md`, `cli-version-command.md`, `cli-init-command.md`). The changed skill scenarios were not
  run.

## 7. Review

Reviewer: `cc-ai-dotnet:dotnet-reviewer` in a new sub-agent per round.

| Round | Report | Critical | Major | Minor | Suggestion | Nitpick | Rework done | Deferred |
|---|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-22-feature-skill-install-uncommitted.md` | 1 | 1 | 3 | 5 | 1 | all (R-1 to R-3 and eight lower findings) | none |
| 2 | `docs/reviews/2026-12-22-feature-skill-install-uncommitted-round-2.md` | 0 | 0 | 3 | 0 | 0 | all | none |

Conformance, round 1: 17 proven (executed) / 1 read-checked / 1 unproven. Round 2: AC-10, AC-11, AC-12, AC-18, and AC-19
proven (executed), the rest as in round 1.

| Rework | What was wrong | What changed |
|---|---|---|
| R-1, Critical | No test failed when the hash was taken before the transformation; the code was correct | Test added |
| R-2, Major | On a volume that ignores case, two spellings of one folder counted as two. `uninstall --agent claude` deleted the skills of Codex | `SkillFolderResolver` takes every existing folder name from the disk |
| R-3, found in task 6 | The fake CLI of the skill scenarios passed `update` to the real CLI, and so to the real user folder | It refuses `install`, `update`, and `uninstall` |
| Lower findings, round 1 | See the report | Texts on `--force`, skill names in the manifest, `.DS_Store` after `uninstall`, read-only files on Windows, four test and naming items |
| Follow-up | A manifest with `shade-kit-New` would still have crashed on Windows | Skill names must be lower case, on every system |
| Round 2 | The effect of a known limit was not named; no test for "write first, delete last" | Spec text; `Install_WriteFailsWhenVersionDropsFile_KeepsDroppedFile`, seen failing with the wrong order in a copy |

Repeated findings: the missing implementation report was named in both rounds. This file resolves it.

## 8. Verify Before Committing

- **Windows and Linux CI.** Only CI can prove these: a read-only skill file is replaced and deleted on Windows
  (`SkillFilesOnDiskTests`), and all path and link tests on both systems. CI runs after a push.
- **A linked configuration folder** (D-27): when `~/.claude` is a link, the output and the manifest name the real path
  (`SkillFolderResolver.cs`).
- **Your two own decisions with a visible effect:** `SkillFiles` beside `RepositoryFiles` (D-7), and the empty manifest
  that stays after the last `uninstall` (D-18).
- **CLAUDE.md:** the overview, the architecture bullets, and the Skills section changed. It is loaded in every agent
  session, so read that diff yourself.
- **Work package C2** was shortened in `docs/work-packages.md`, because `install` needs no plugins. The plugin facts are
  still in `docs/agent-capabilities.md` §2.2 and §2.3.

## 9. Open Items

- Unverified: whether Claude Code also reads `~/.agents/skills`. If it does, its skills appear twice next to Copilot CLI
  or Codex CLI. No agent was started with the installed skills in this run.
- Unverified: whether the agents use the same folders on Windows.
- The skill scenarios in `tests/skills/` were not run after the change of the start-check block. They run by hand.
- Known limits by design are in spec §7, for example no lock against two runs at the same time.
- Deferred findings: none. Blocked tasks: none.

## 10. Final Verification

- Build: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- Full suite: `dotnet test --project <test project> --no-build`, both projects → 2510 unit and 513 integration tests
  passed, 0 failed, 0 skipped (macOS).
- Smoke-check, built CLI with `HOME` set to a temporary folder: `install` for all four agents wrote 3 folders; `update`
  reported 36 × `unchanged`; after a change by hand `update` failed with `skill-conflict` (exit 1) and `update --force`
  repaired that one skill; `uninstall --agent codex` kept the folder for Copilot; the last `uninstall` left only the
  empty manifest. The real user folder has no `~/.shade-kit`.
- Files changed: 141 entries in `git status --porcelain -uall`, including this report. Nothing is staged.

## 11. Skill-Invocation Log

The evidence is the turn order in the report of each implementer. The main agent checked that every report lists all
mapped skills before the first write; it did not check the transcripts.

```text
Task #1 — Spec, embedded skills, pipeline
  [x] cc-ai-dotnet:dotnet-fundamentals — turn 2, before the first write
  [x] cc-ai-dev:code-design — turn 2, before the first write
  [x] cc-ai-dotnet:dotnet-tester — turn 2, before the first write
  [x] cc-ai-dotnet:dotnet-xmldocs — turn 2, before the first write
Task #2 — Manifest, target folders, file access
  [x] all four skills as in task #1 — turn 1, before the first write
Task #3 — Planner and link resolver
  [x] all four skills as in task #1 — turn 1, first write several turns later
Task #4 — Executor and services
  [x] all four skills as in task #1 — first tool batch, first write several batches later
Task #5 — CLI commands and integration tests
  [x] all four skills as in task #1 — turn 1, first write several turns later
Task #6 — Start check and documents
  [x] cc-ai-dotnet:dotnet-tester — turn 1, first write at turn 5
  [n/a] cc-ai-dotnet:dotnet-fundamentals, cc-ai-dev:code-design — no production C# file changed
  [n/a] cc-ai-dotnet:dotnet-xmldocs — no C# API added or changed
Rework, round 1 and follow-up
  [x] all four skills as in task #1 — first tool batch, before the first write
Fixes, round 2 (main agent)
  [x] all four skills — loaded before task #1, long before the edits of the spec text and the test
```

The separate gap-analysis agent of `dotnet-tester` (phase 3) was not started, because sub-agents could not start others.
The implementers of tasks #1 to #5 did that analysis themselves; in task #6 it was left out.
