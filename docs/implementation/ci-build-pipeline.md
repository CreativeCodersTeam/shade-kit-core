> **Date:** 2026-12-04
> **Requirement:** "Build a CI and build pipeline analogous to the build and CI pipeline in
> https://github.com/CreativeCodersTeam/shade-kit. The build project is created with CreativeCoders.CakeBuild."
> (`/implement-direct`, user prompt)
> **Branch:** feature/ci-build-pipeline
> **Mode:** sub-agents (sequential); one implementer sub-agent per task, the main agent verified every task (D-20)
> **Status:** complete. Deferred review findings and the repository setup needed before the first release are in §9.

# CI and build pipeline (Cake + GitHub Actions) and the `shade-kit version` command

## 1. Summary

The repository now has a Cake Frosting build on CreativeCoders.CakeBuild 6.10.0 in `build/`, the bootstrappers
`build.cmd` / `build.sh` / `build.ps1`, and four GitHub Actions workflows (`pull-request`, `integration`, `main`,
`release`) modelled on CreativeCodersTeam/shade-kit. The CLI is packed as the dotnet tool
`CreativeCoders.ShadeKitCore.Cli`. Because the reference smoke test needs `shade-kit version --json`, the command
`version` was implemented (spec `docs/specs/cli-version-command.md`). All 5 tasks are done; 3 review rounds with
2 rework runs (R-A, R-B) plus R-15 fixed every finding the user selected. The suite grew from 2131 to 2136 tests,
the build has 0 warnings, and the full Cake run (pack, smoke test, dist archives) is green.

**Nothing has been committed.** Review the diff (`git diff`, plus the untracked files) and commit what you accept.

## 2. Preconditions

- Working tree at start: clean (D-1), branch `feature/ci-build-pipeline`, HEAD `8b2e1c4`.
- Runtime skill list: available (≈ 70 skills, 13 agent types).
- Size note: n/a — the work was not small (5 tasks, > 30 files).
- Language: this report is in English per the user's global rule (documentation in English); the review reports
  were written in German as briefed.

## 3. Requirement and Acceptance Criteria

Build a CI and build pipeline for SHADE Kit Core analogous to the one in CreativeCodersTeam/shade-kit, with the build
project based on CreativeCoders.CakeBuild. AC-9 to AC-11 come from decisions D-3 and D-13.

Verdicts are taken from the review reports (round 1 for AC-4 mismatch; round 2 for the rest; round 3 for AC-7).
`proven` = a test or check was seen failing against a broken version; `read-checked` = read or run green only.
**Totals: 4 proven (executed) — AC-4 (partly), AC-9, AC-10, AC-11; 7 read-checked — AC-1, AC-2, AC-3, AC-5, AC-6,
AC-7, AC-8; 0 unproven.**

| AC | Text | Origin | Tests / checks (file · name) | Result | Verdict |
|---|---|---|---|---|---|
| AC-1 | `build/Build.csproj` (Cake Frosting, CreativeCoders.CakeBuild) with own `Directory.Build.props` / `Directory.Packages.props`; in the slnx but not built by solution builds | explicit | `dotnet build build/Build.csproj`; `dotnet build ShadeKitCore.slnx` does not build it (counter-check without `<Build Project="false" />` builds `Build.dll`) | pass | read-checked — not executed (counter-check run by the implementer, not by the reviewer) |
| AC-2 | Bootstrappers `build.cmd`, `build.sh`, `build.ps1` | implicit | `./build.sh …`, `./build.cmd …` (bash path) on macOS | pass | read-checked — not executed (`build.ps1` / cmd path need Windows) |
| AC-3 | Targets build, test with coverage report, pack, single-file publish per host RID, dist archives | implicit | `./build.sh -t pack -t smoketest -t createdistpackages` → nupkg/snupkg, `shade-kit-osx-arm64.tar.gz`, `.tests/coverage-report/index.html`, TRX | pass | read-checked — not executed |
| AC-4 | Smoke test of the published host-RID binary; fails hard in CI | implicit | `build/Tasks/SmokeTestTask.cs` via `./build.sh -t smoketest` | pass | proven (executed: version mismatch → exit 255 "Smoke test failed…" [r1]; non-JSON output → "unexpected output" and 1 ms timeout → "timed out" [r2]); CI-only branch for a missing host binary read-checked |
| AC-5 | Workflows pull-request, integration, main, release (tag check, OS matrix, NuGet push, GitHub release) | explicit | YAML parse, job graph, tag-regex test (accept v1.2.3, v1.2.3-beta.1; reject v1.2, 1.2.3, v1.2.3+meta, v01.2.3) | pass | read-checked — not executed (runs only on GitHub) |
| AC-6 | Actions pinned to commit SHAs, minimal permissions | implicit | grep: every `uses:` is `@<sha> # vX.Y.Z`; write permissions only at job level | pass | read-checked — not executed |
| AC-7 | CLI packable as dotnet tool | implicit | `dotnet pack` → `CreativeCoders.ShadeKitCore.Cli.*.nupkg`, `DotnetToolSettings.xml` (command `shade-kit`), `<readme>PACKAGE.md</readme>` | pass | read-checked — not executed |
| AC-8 | README and CLAUDE.md describe the build | implicit | doc read-check against code and workflows | pass | read-checked — not executed |
| AC-9 | `shade-kit version [--json]`: version (SemVer without build metadata) and contract 1; text two lines; exit 0; unknown option/positional → exit 2 | D-3/D-11 | Core.UnitTests/Versions/CliContractTests · Current_Value_IsOne | pass | proven (executed: `CliContract.Current = 2`, `[Options]` without `AllArgsMustMatch`, `Markup.Escape` removed, no-op `Strip` → tests red) |
|  |  |  | Core.UnitTests/Versions/VersionServiceTests · GetVersion_InformationalVersionWithBuildMetadata_ReturnsVersionWithoutMetadata; · GetVersion_AnyVersion_ReturnsCurrentCliContractWithoutWarnings; · GetVersion_NullVersion_ThrowsArgumentNullException | pass |  |
|  |  |  | Cli.IntegrationTests/Versions/VersionCommandTests · Version_Json_WritesOneEnvelopeWithVersionAndContract; · Version_Text_WritesVersionAndContractLines; · Version_UnknownArgumentWithJson_WritesUsageErrorEnvelope; · Version_UnknownArgumentWithoutJson_WritesUsageErrorToStandardError; · Version_OutsideGitRepository_Succeeds | pass |  |
|  |  |  | Cli.IntegrationTests/Output/VersionTextRendererTests · Render_SuccessEnvelope_WritesVersionAndContractLines; · Render_VersionWithSquareBrackets_WritesVersionVerbatim | pass |  |
| AC-10 | `CliInformationalVersion` never throws; "0.0.1" when the attribute is missing, empty, or whitespace | D-13/D-21 | Cli.IntegrationTests/ShadeKitAppTests · GetInformationalVersion_AssemblyWithAttribute_ReturnsAttributeValue; · …AssemblyWithoutAttribute_ReturnsFallbackVersion; · …EmptyAttribute_ReturnsFallbackVersion; · …WhitespaceAttribute_ReturnsFallbackVersion | pass | proven (executed: fallback "0.0.2" → 3 tests red; `IsNullOrEmpty` → whitespace test red) |
| AC-11 | Shared `BuildMetadata` helper used by `VersionService` and `ShadeKitConfig.CreateDefault`; `initializedWith` unchanged | D-8 | Core.UnitTests/Versions/BuildMetadataTests · Strip_VersionWithBuildMetadata_ReturnsPartBeforePlus; · Strip_VersionWithoutBuildMetadata_ReturnsVersionUnchanged; Core.UnitTests/Config/ShadeKitConfigTests (existing) | pass | proven (executed: no-op `Strip` → BuildMetadataTests, VersionServiceTests and 5 ShadeKitConfigTests cases red) |

Planned renames: `Version_UnknownOption_ExitsWithUsageError` → `Version_UnknownOptionOrPositionalArgument_ExitsWithUsageError`
(Sonar S4144) → split into the two `Version_UnknownArgumentWith(out)Json_…` theories in R-A.

## 4. Decisions

| ID | Point | Decision | Origin | Round |
|---|---|---|---|---|
| D-1 | working tree | clean, branch `feature/ci-build-pipeline` | n/a (no question) | — |
| D-2 | G-1 scope `.github` | only the 4 build workflows; no Dependabot files | user's own | 0 |
| D-3 | G-2 smoke test | implement `shade-kit version`; the smoke test calls it (reference smoke test needs `version --json`) | user's own | 0 |
| D-4 | G-3 package identity | PackageId `CreativeCoders.ShadeKitCore.Cli`, tool command `shade-kit` (avoids collision with the reference's `CreativeCoders.ShadeKit.Cli`) | recommended accepted | 0 |
| D-5 | G-4 feeds | tag `v<SemVer>` on main → nuget.org via NuGet trusted publishing (OIDC, secret `NUGET_USER`); main and `feature/**` → GitHub Packages; GitHub release with archives and nupkg | recommended accepted | 0 |
| D-6 | 1 Structure | `build/` at root, in `ShadeKitCore.slnx` with `<Build Project="false" />`; bootstrappers at root; `version` in its own folder | user's own | 1 |
| D-7 | 1 Documentation | short spec `docs/specs/cli-version-command.md`; README, CLAUDE.md, concept updated | recommended accepted | 1 |
| D-8 | 2 Architecture (version) | Core `VersionService` → `Envelope<VersionData>`; shared `BuildMetadata` helper; thin `VersionCommand` like `StatusCommand` | recommended accepted | 1 |
| D-9 | 2 Architecture (Cake) | mirror the reference (`BuildContext`, `Program`, `TargetRuntimes`, `SmokeTestTask`) | recommended accepted | 1 |
| D-10 | 3 Naming | `Core/Versions`, `Cli/Versions` (`VersionCommand`, `VersionOptions`); `Build` / `Build.Tasks`; traits `cli-version-command:FR-n` | user's own | 1 |
| D-11 | 4 API contract (version) | `data {version, contract}`, `CliContract.Current = 1`; text `shade-kit <version>` / `CLI contract 1` | user's own | 1 |
| D-12 | 4 API contract (build) | reference RIDs (win-x64/arm64, osx-arm64, linux-x64/arm64) and artifact paths, dist prefix `shade-kit-` | recommended accepted | 1 |
| D-13 | 5 Error handling | `CliInformationalVersion` returns "0.0.1" instead of throwing | user's own | 1 |
| D-14 | 5 Error handling (smoke) | smoke test fails on exit ≠ 0 or version mismatch; missing host binary fails in CI, warns locally; `version` always exit 0, usage errors exit 2 | recommended accepted | 1 |
| D-15 | 6 Test strategy | Core unit tests, CLI contract tests via `ShadeKitProcess`, fallback test via an `Assembly` overload, local Cake run; no unit tests for `build/` | recommended accepted | 1 |
| D-16 | 7 Persistence | n/a — neither `version` nor the pipeline touches a store; `ShadeKitConfig` only uses the extracted helper | n/a | 1 |
| D-17 | 8 Dependencies | CakeBuild 6.10.0; `System.Security.Cryptography.Pkcs` override only if the vulnerability scan flags it (it did: 10.0.12 → 10.0.15); CodeCoverage + TrxReport in both test projects; action SHAs as in the reference | recommended accepted | 1 |
| D-18 | follow-up (round 2) | skills stay unchanged; only CLAUDE.md notes that `version` exists | recommended accepted | 2 |
| D-19 | Gate 2 skills | kept: dotnet-fundamentals, dotnet-xmldocs, dotnet-tester, dotnet-nuget-manager, dotnet-inspect, ci-cd-and-automation; dropped: security-and-hardening, code-design; review set: dotnet-reviewer | user's own | — |
| D-20 | Gate 3 mode | sub-agent implementer per task, main agent verifies (instead of verifier sub-agents) | user's own | — |
| D-21 | Gate 5 round 1 | fix all 14 findings (M1–M4, S1–S7, 3 nitpicks); deliberate deviation of the workflows from the reference | user's own | — |
| D-22 | Gate 5 round 2 | fix N-M1 (package README); defer N-1, N-2, N-3; release guard not selected → deferred | user's own | — |
| D-23 | Gate 5 round 3 | accept the review; defer S-r3 | user's own | — |

Waivers: none.

## 5. Skills

**Runtime discovery:** ≈ 70 skills and 13 agent types in the runtime; 10 candidates after matching.

| Skill / agent | Category | Proposed use | Outcome |
|---|---|---|---|
| cc-ai-dotnet:dotnet-fundamentals | knowledge | all C# | kept |
| cc-ai-dotnet:dotnet-xmldocs | documentation | XML docs | kept |
| cc-ai-dotnet:dotnet-tester | tester | tests | kept |
| cc-ai-dotnet:dotnet-nuget-manager | tooling | package references, vulnerability scan | kept |
| cc-ai-dotnet:dotnet-inspect | tooling | CakeBuild / Cake API checks | kept |
| agent-skills:ci-cd-and-automation | implementation | workflows | kept |
| agent-skills:security-and-hardening | cross-cutting | workflow permissions | dropped by user (D-19) |
| cc-ai-dev:code-design | design | optional | dropped by user (D-19) |
| cc-ai-dotnet:dotnet-reviewer | reviewer | Phase 5 | used in all 3 rounds |
| agent-skills:security-auditor (agent) | reviewer | Phase 5 | dropped by user (D-19) |
| cc-ai-dotnet:dotnet-dev, cc-ai-dev:implement-dev-plan, create-dev-* | workflow | — | stayed excluded (nested workflow) |
| cc-ai-dev:upgrade-gh-wf-actions | tooling | — | stayed excluded (upgrades only) |

**Mapping (Gate 3) and as loaded:**

| Task | Mapped skills | Loaded by implementer | Confirmed by verifier (main agent) |
|---|---|---|---|
| #1 version | fundamentals, tester, xmldocs | all 3, turns 1–3, before the first write | yes; main agent loaded the same 3 |
| #2 packaging/coverage | fundamentals, tester, nuget-manager | all 3, turns 1–3 | yes; main agent loaded nuget-manager |
| #3 Cake build | fundamentals, inspect, nuget-manager, xmldocs | all 4, turn 1 | yes; main agent loaded inspect |
| #4 workflows | ci-cd-and-automation | turn 2, first write turn 7 | yes; main agent loaded it |
| #5 docs | — (no code) | — | — |
| R-A | fundamentals, tester, xmldocs, inspect | all 4, turn 1 | yes |
| R-B | ci-cd-and-automation, inspect | both before the first write | yes |
| R-15 | fundamentals | before the first write | yes |

## 6. Tasks

### Task #1 — `shade-kit version` command (Status: done)

- Delivers: AC-9, AC-10, AC-11. Files: `src/CreativeCoders.ShadeKit.Core/Versions/{CliContract,BuildMetadata,VersionData,VersionService}.cs`,
  `src/CreativeCoders.ShadeKit.Cli/Versions/{VersionCommand,VersionOptions}.cs`, `Cli/Output/VersionTextRenderer.cs`,
  `ShadeKitApp.cs`, `Core/Config/ShadeKitConfig.cs`, `docs/specs/cli-version-command.md`, tests.
- Tests: 12 of 12 planned green, plus 5 extra (null guards, empty attribute, CLI assembly version).
- Implementer: sub-agent (attempt 1). Verifier: main agent — PASS (build 0 warnings, 2131/2131).
- Smoke-check: `dotnet run … -- version --json` → `{"version":"0.9.0-ci-build-pipeline.6","contract":1}`, exit 0;
  `version --foo` → exit 2.
- Deviations: no CA1822 / S2325 suppression is needed on `VersionService.GetVersion`: `IVersionService` requires an
  instance member (D-8); dotnet-tester Phase 3 gap agent skipped (user rule against code-analysis agents).

### Task #2 — packable CLI, coverage-ready test projects (Status: done)

- Delivers: AC-3 (coverage), AC-7. Files: CLI csproj (`PackAsTool`, `ToolCommandName`, `PackageId`, `Description`,
  `IsPackable`), both test csproj (`Microsoft.Testing.Extensions.CodeCoverage`, `…TrxReport`, via `dotnet add package`).
- Checks: red before — MTP "Unknown option '--coverage'" (exit 5); green after (1736 + 395 tests with
  `--coverage --report-trx`); solution pack produces only the tool package.
- Implementer: sub-agent. Verifier: main agent — PASS. Smoke-check: n/a — packaging only.
- Deviations: `dotnet add package` reformatted an unrelated `<None>` item; restored by hand.

### Task #3 — Cake build project (Status: done)

- Delivers: AC-1–AC-4. Files: `build/{Build.csproj,Directory.Build.props,Directory.Packages.props,Program.cs,BuildContext.cs,TargetRuntimes.cs,Tasks/SmokeTestTask.cs}`,
  `build.cmd` (755), `build.sh` (755), `build.ps1`, `ShadeKitCore.slnx`.
- Packages: CreativeCoders.CakeBuild 6.10.0; Pkcs 10.0.15 because the scan flagged transitive Pkcs 10.0.12
  (GHSA-846f-f764-76mx High, GHSA-2fmv-rv2c-59x7 Moderate); scan clean afterwards.
- Implementer: sub-agent. Verifier: main agent — PASS (own `./build.cmd -t pack -t smoketest -t createdistpackages`,
  exit 0, all 10 tasks succeeded).
- Smoke-check: "Smoke test passed: version 0.9.0-ci-build-pipeline.6"; counter-check with a falsified expected
  version → failed; reverted → green.
- Deviations: XML docs completed beyond the reference; `ReadEngineVersion` → `ReadVersion` (reads `data.version`).

### Task #4 — GitHub workflows (Status: done)

- Delivers: AC-5, AC-6. Files: `.github/workflows/{pull-request,integration,main,release}.yml`.
- Initially byte-identical to the reference; reworked in R-B (see §7).
- Implementer: sub-agent. Verifier: main agent — PASS. Smoke-check: n/a — runs only on GitHub; actionlint not installed.

### Task #5 — documentation (Status: done)

- Delivers: AC-8. Files: `README.md` (version section, Roadmap, install, Build and CI sections, layout table),
  `CLAUDE.md` (commands, architecture, sync rules, conventions), `docs/shade-kit-initial-concept.md` (§3.1 version
  Decided, §8 note, §9 tech stack resolved).
- Implementer: sub-agent. Verifier: main agent — PASS (no release claimed; `git tag` is empty).

## 7. Review

Reviewer: `cc-ai-dotnet:dotnet-reviewer` in a sub-agent (taxonomy Critical / Major / Minor / Suggestion / Nitpick).

| Round | Report | Critical | Major | Minor | Suggestion | Nitpick | Rework done | Selected | Deferred |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-04-feature-ci-build-pipeline-uncommitted.md` | 0 | 0 | 4 | 7 | 3 | R-A, R-B (R-1…R-14) | all 14 (D-21) | — |
| 2 | `docs/reviews/2026-12-04-feature-ci-build-pipeline-uncommitted-r2.md` | 0 | 0 | 1 | 0 | 3 | R-15 | N-M1 (D-22) | N-1, N-2, N-3; release guard |
| 3 | `docs/reviews/2026-12-04-feature-ci-build-pipeline-uncommitted-r3.md` | 0 | 0 | 0 | 1 | 0 | — | — | S-r3 (D-23) |

Conformance lines: round 1 — 4 proven (executed) / 7 read-checked / 0 unproven; round 2 — 3 proven + AC-4 partly
proven / 7 read-checked / 0 unproven, 14 of 14 round-1 findings resolved; round 3 — AC-7 read-checked, others
unchanged. Repeated findings: none.

Rework content:
- **R-A:** spec non-goal fixed and FR-2/FR-7 notes; `SmokeTestTask` 1-minute process timeout and a uniform
  "Smoke test failed" message for malformed output; branch-free usage-error theories; `IsNullOrWhiteSpace` fallback
  plus test; `VersionTextRendererTests`; literal contract assertion; nitpicks.
- **R-B:** `integration` / `main` build without any token, separate `nuget-push` job (`contents: read`,
  `packages: write`) pushes the Ubuntu nupkg with `nugetpush --exclusive`; `persist-credentials: false` on all
  checkouts; `timeout-minutes` on all jobs (30 build, 10 others); release `nuget-push` gets `contents: read`;
  release uploads `*.snupkg` as well; README / CLAUDE.md CI descriptions updated. The workflows therefore deviate
  deliberately from the reference (D-21).
- **R-15:** package readme `src/CreativeCoders.ShadeKit.Cli/PACKAGE.md` (timeless, absolute links) instead of the
  repository README.

## 8. Verify Before Committing

- `build.cmd` and `build.sh` must be committed with mode `100755` (`git ls-files -s build.cmd build.sh` after staging);
  otherwise `./build.cmd` fails on Linux/macOS runners.
- `.github/workflows/*.yml` — deliberately different from the reference (D-21): new `nuget-push` job in
  `integration` / `main`; the GitHub Packages push now waits for all three OS builds. The matrix is the reusable
  `build.yml` (§12).
- `ShadeKitCore.slnx` — `build/Build.csproj` with `<Build Project="false" />` (D-6); check that your IDE handles it.
- `build/Directory.Packages.props` — Pkcs override 10.0.15 (vulnerability scan, D-17).
- `src/CreativeCoders.ShadeKit.Cli/ShadeKitApp.cs` — fallback "0.0.1" instead of an exception (D-13).
- `docs/specs/cli-version-command.md` and concept §3.1 / §8 / §9 — `version` and the tech stack marked Decided/Resolved.
- `docs/reviews/*.md` — three review reports in German; decide whether to commit them.

## 9. Open Items

- **Deferred findings:**
  - N-1 (D-22): `build/Tasks/SmokeTestTask.cs:60` — `version --json` literal three times; use a constant.
  - N-2 (D-22): `docs/specs/cli-version-command.md:25` — sentence about README/concept updates sits under Non-Goals
    and refers to the run-internal D-7; move it to §3 Context.
  - N-3 (D-22): `tests/CreativeCoders.ShadeKit.Core.UnitTests/Versions/VersionServiceTests.cs:29` — name says
    "CurrentCliContract", assertion checks literal 1; rename to `…_ReturnsContractOneWithoutWarnings`.
  - Release guard (D-22, not selected): CreativeCoders.CakeBuild falls back to version 0.0.0 when GitVersion fails;
    the `github-release` job has no smoke test, so a release `v0.0.0` is possible. Guard: compare `v<SemVer>` with
    the pushed tag before creating the release.
  - S-r3 (D-23): `PACKAGE.md` keeps a second command list; add a sync rule to CLAUDE.md ("Keep in sync") so it is
    updated when `install` / `update` arrive.
- **Repository setup before the first release (cannot be done from code):** repository secret `NUGET_USER`;
  nuget.org trusted-publishing policy for `CreativeCoders.ShadeKitCore.Cli`, repository
  CreativeCodersTeam/shade-kit-core, workflow `release.yml`; GitHub Packages write access for the workflow token.
- **Only verifiable on GitHub:** the push jobs, OIDC login, `persist-credentials: false` side effects, Windows /
  Linux runners (`build.ps1`, cmd path), the CI-only smoke-test branch.
- **Pre-existing / informational:** without Dependabot (D-2) the action SHA pins age — update them with
  `upgrade-gh-wf-actions`; no `osx-x64` binary; untagged pushes to `main` may reuse a SemVer (push skips duplicates);
  the skills' contract check (`TODO: expected contract version`) stays open (D-18).
- Blocked tasks: none. Skills that could not be loaded: none.

## 10. Final Verification

- Build: `dotnet build ShadeKitCore.slnx` → 0 warnings, 0 errors.
- Full suite: `dotnet test ShadeKitCore.slnx` → 2136 passed / 0 failed / 0 skipped.
- Cake: `./build.sh -t pack -t smoketest -t createdistpackages` → exit 0; Test (1736 + 400, 0 failed), CodeCoverage,
  Pack, Publish, SmokeTest ("Smoke test passed: version 0.9.0-ci-build-pipeline.6"), CreateDistPackages succeeded.
- Smoke-check: see Cake line; `shade-kit version --json` from the published osx-arm64 binary.
- Files changed: 24 entries in `git status --porcelain` (41 files including all untracked files), before this report.

## 11. Skill-Invocation Log

Task #1 — `version` command
  [x] cc-ai-dotnet:dotnet-fundamentals — invoked before the first write (implementer turn 1; verifier loaded it)
  [x] cc-ai-dotnet:dotnet-tester — invoked before the first write (implementer turn 2; verifier loaded it)
  [x] cc-ai-dotnet:dotnet-xmldocs — invoked before the first write (implementer turn 3; verifier loaded it)
Task #2 — packaging and coverage
  [x] cc-ai-dotnet:dotnet-fundamentals — implementer turn 1, before the first write
  [x] cc-ai-dotnet:dotnet-tester — implementer turn 2, before the first write
  [x] cc-ai-dotnet:dotnet-nuget-manager — implementer turn 3, before `dotnet add package` (turn 7)
  [n/a] cc-ai-dotnet:dotnet-xmldocs — no public API members added (project files only)
Task #3 — Cake build
  [x] cc-ai-dotnet:dotnet-fundamentals — implementer turn 1, before the first write
  [x] cc-ai-dotnet:dotnet-inspect — implementer turn 1, used for the CakeBuild API check before `BuildContext.cs`
  [x] cc-ai-dotnet:dotnet-nuget-manager — implementer turn 1, before `dotnet add package`
  [x] cc-ai-dotnet:dotnet-xmldocs — implementer turn 1, before the first write
Task #4 — workflows
  [x] agent-skills:ci-cd-and-automation — implementer turn 2, before the first write (turn 7)
Task #5 — documentation
  [n/a] code skills — no production code in this task (Markdown only)
R-A — code, tests, spec
  [x] cc-ai-dotnet:dotnet-fundamentals, dotnet-tester, dotnet-xmldocs, dotnet-inspect — implementer turn 1, before the first write
R-B — workflows
  [x] agent-skills:ci-cd-and-automation, cc-ai-dotnet:dotnet-inspect — before the first write (integration.yml)
R-15 — package readme
  [x] cc-ai-dotnet:dotnet-fundamentals — before the first write (PACKAGE.md)
  [n/a] cc-ai-dotnet:dotnet-xmldocs — no C# changed

## 12. Follow-up: simplify review

Changes made after the report above, from `docs/reviews/simplify-ci-build-pipeline.md` (selected by the user). Test
names in §3 and §6 that changed are listed here; the rest of the report describes the state before these changes.

- **SIM-02:** The build matrix is now the reusable workflow `.github/workflows/build.yml` (`workflow_call`, inputs
  `targets`, `upload-dist`, `nuget-package-paths`). `pull-request`, `integration`, `main`, and `release` call it; the
  single-runner jobs (`verify-tag`, `nuget-push`, `github-release`) are unchanged. The check names of the matrix jobs
  are now `build / <os>` instead of `<os>`.
- **SIM-04:** `pull-request` and `integration` have `concurrency` with `cancel-in-progress: true`; `main` has the same
  group with `cancel-in-progress: false`.
- **SIM-22:** The CLI version is normalized once, in `ShadeKitApp.GetVersion` (strip first, then the `0.0.1`
  fallback). `ShadeKitApp.CliInformationalVersion` → `CliVersion`, `ICliInfo.InformationalVersion` → `Version`,
  `InitRequest.CliInformationalVersion` → `CliVersion`; `VersionService.GetVersion` and `ShadeKitConfig.CreateDefault`
  take the version unchanged. Spec `cli-version-command` FR-2, FR-7, FR-8, §5.1, AC-2, AC-3 updated. Behavior change:
  an informational version like `+abc` now gives `0.0.1` instead of an empty version.
- **SIM-23:** `EnvelopeTextRenderer.Render<TData>` replaces the copies in the Feature, Workflow, Init, and Version
  renderers (new `EnvelopeTextRendererTests`).
- **SIM-30:** `CliContractTests` removed; FR-3 stays covered by the literal check in `VersionServiceTests`.
- **SIM-31:** `ShadeKitAppTests`: the three fallback facts are one theory,
  `GetVersion_NoVersionBeforeBuildMetadata_ReturnsFallbackVersion`; the attribute test is the theory
  `GetVersion_AssemblyWithAttribute_ReturnsVersionWithoutBuildMetadata`.
- **SIM-33:** The stale CA1822 / S2325 suppression is removed from §6 and §8.
- **SIM-34:** The CI paragraph in CLAUDE.md keeps only the rules for workflow changes and points to the CI table in
  README.md.
