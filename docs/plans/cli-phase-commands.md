> **Spec:** docs/specs/cli-phase-commands.md @ uncommitted (written 2026-12-02)
> **Approved:** 2026-12-03
> **Plan set:** 1 of 1

# Development plan: `shade-kit step done`, `plan approve`, `phase enter`, and `status`

## 1. Summary

This plan implements the spec `docs/specs/cli-phase-commands.md`: the commands `step done`, `plan approve`, and
`phase enter`, which record the workflow state of the current feature in its `feature.json`, and the read-only
`status`, which shows the state and the skills to call next. It also covers the README and concept updates. The plan
has 18 tasks. Tasks #1–#8 build the Core foundations: the step and phase table, the valid-state check, the transition
rules of each command, the `next` rule, the `feature.json` update, and the shared loading of the current feature. Tasks
#9–#14 build the two services and their acceptance tests. Tasks #15–#17 add the CLI layer, text output, and run
guarantees, and #18 updates the documentation. The first task is #1: the workflow definition (steps per profile,
phases, artifacts, skills) and the new codes, which every later task uses.

## 2. Global Constraints

| # | Constraint | Source |
|---|---|---|
| 1 | Target framework `net10.0`; SDK `10.0.402` with `rollForward: patch` | `src/CreativeCoders.ShadeKit.Core/CreativeCoders.ShadeKit.Core.csproj`, `global.json:3` |
| 2 | "Warnings are errors (`TreatWarningsAsErrors`, `AnalysisLevel` latest-recommended, `EnforceCodeStyleInBuild`, SonarAnalyzer as a global package reference)." No task disables or suppresses an analyzer rule without a recorded reason. | `CLAUDE.md` Commands; `Directory.Packages.props:13` |
| 3 | "Central package management: versions go only in `Directory.Packages.props`, and `<PackageReference>` has no version." This plan adds no package. | `CLAUDE.md` Conventions; `Directory.Packages.props:4` |
| 4 | "`.editorconfig` sets LF line endings and requires `new Foo()` over the target-typed `new()`." | `CLAUDE.md` Conventions |
| 5 | "Public and internal APIs carry Microsoft-style XML documentation comments." | `CLAUDE.md` Conventions |
| 6 | "Services return an `Envelope<T>` (`Output/`) and do not throw for domain errors." IO failures surface as `FileOperationException` and become `io-error`. | `CLAUDE.md` Architecture |
| 7 | "Every command takes `--json`, writes exactly one envelope to stdout with `--json`, and ends with exit code `0` (also with warnings), `1` (domain or IO error), or `2` (usage error). Unknown options and arguments are usage errors (`[Options(AllArgsMustMatch = true)]`)." | spec FR-4 |
| 8 | "Architecture: the logic lives in `CreativeCoders.ShadeKit.Core`; the CLI parses arguments and renders text or JSON only. The step table, the transition rules, and the `next` rule live in one place in Core." | spec NFR-6 |
| 9 | Test names follow `Method_Condition_ExpectedResult`; the requirement goes into `[Trait("Requirement", "cli-phase-commands:<ID>")]`, not into the name. | `CLAUDE.md` Tests; precedent C-3 of `docs/plans/cli-feature-commands.md` (151 traits `cli-feature-commands:<ID>` in `tests/`) |
| 10 | "To check what `init` does to files, use `InProcessInit`. Use `ShadeKitProcess` … only for the CLI contract: exit codes, stdout, and usage errors." The same split applies here (`InProcessWorkflow` for file effects). | `CLAUDE.md` Tests |
| 11 | "No git side effects (P7)." Writes go only to `feature.json` of the current feature, through `RepositoryFiles` (link guard). | spec §2 Non-Goals, NFR-7, AC-25 |
| 12 | "The writing commands … change only `phase`, `completedSteps`, `planApproved`, and `history`. All other fields, including unknown ones, keep their values and their order. The file is written as UTF-8 without BOM, indented with 2 spaces, ending with a newline." | spec FR-10, NFR-4 |
| 13 | "The skills in `skills/` are not changed." | spec FR-72 |
| 14 | The clock is used only through `TimeProvider` (DI: `TimeProvider.System`; tests: `FakeTimeProvider`); the git user only through `IGitClient.GetUserAsync`. | `src/CreativeCoders.ShadeKit.Cli/ShadeKitApp.cs:55`; `Core/Features/FeatureNewService.cs:173`, `:435` |
| 15 | "No `--feature <id>` option on any of the four commands, including `status`." | spec §2 Non-Goals (Q-1) |
| 16 | The argument check of `step done` / `phase enter` (FR-20, FR-40) runs after FR-1 and FR-2 and before FR-3 and FR-5. | C-2 |

## 3. Codebase Findings

**Build and test** (`CLAUDE.md` Commands; FACT): `dotnet build ShadeKitCore.slnx`, `dotnet test ShadeKitCore.slnx`,
one project with `dotnet test --project tests/<project>`, filters `--filter-class`, `--filter-method`,
`--filter-trait "Requirement=cli-phase-commands:FR-21"`. xUnit v3 on Microsoft.Testing.Platform (`global.json:6`).

**Layering and entry points** (FACT):

- Composition root `Cli/ShadeKitApp.cs:45` (`CreateHost()`); it already registers `TimeProvider.System`,
  `IGitClient` → `GitCliClient`, `IFileSystem` → `FileSystem`, and the four feature services.
- Commands are `[CliCommand([...])]` classes implementing `ICliCommand<TOptions>`; a command group is an assembly
  attribute `[assembly: CliCommandGroup(["feature"], "…")]` (`Cli/Feature/FeatureCommandGroup.cs:4`). A required
  positional value is `[OptionValue(0, IsRequired = true, …)]` (`Cli/Feature/FeatureSetOptions.cs:19`); `--json` is
  `[OptionParameter("json", …)] bool Json` (`Cli/Feature/FeatureShowOptions.cs:31`). Commands map the envelope with
  `ShadeKitExitCodes.For(envelope.Error)` and write JSON through `IJsonOutput` or text through a renderer
  (`Cli/Feature/FeatureShowCommand.cs:35`).
- `UsageErrorBoundary` reorders bare flags (`--json`, `--active`) to the end before parsing
  (`Cli/UsageErrorBoundary.cs:29`, `:86`) and writes a `usage-error` envelope for parser errors, including a missing
  required positional value. The new commands add no new bool option, so the flag list stays as it is.

**Closest existing feature — `feature show` without ID** (FACT): `Core/Features/FeatureShowService.cs` locates the
initialised repository (`InitializedRepositoryLocator`, FR-1/FR-2), validates the argument, resolves the current
feature (`CurrentFeatureResolver.ResolveAsync`, `Core/Features/CurrentFeatureResolver.cs:57`), passes the resolver's
`pointer-invalid` / `stale-pointer` warnings on, fails with `no-current-feature`, lists the files of the feature
folder (`RepositoryFiles.ListFiles`, `Core/Files/RepositoryFiles.cs:114`), and maps `FileOperationException` →
`io-error` and `GitNotFoundException` → `git-not-found` in a private `RunAsync` (`FeatureShowService.cs:119`). Three
services carry their own copy of that mapping. The implementation report lists one shared helper as a deferred
suggestion (`docs/implementation/cli-feature-commands.md:204`). This plan adds a shared helper only for the new
services (#8) and leaves the three copies as they are.

**Feature storage** (FACT):

- `FeatureStore` (`Core/Features/FeatureStore.cs:80`) lists, finds, and creates features; it has no update method.
  `StoredFeature.Content` is the complete `feature.json` as `JsonObject` (`FeatureStore.cs:22`). The validity check
  covers only `schemaVersion`, `id`, `title`, `profile`, `phase`, `createdAt` (`FeatureStore.cs:272`).
- `RepositoryFiles` (`Core/Files/RepositoryFiles.cs`) offers `FileExists`, `DirectoryExists`, `ListFiles`,
  `ReadAllBytes`, `CreateNew`, `WriteAllBytes` (`:184`); every call goes through `RepositoryLinkGuard` and wraps IO
  failures in `FileOperationException`, whose message ends with the relative path
  (`Core/Files/FileOperationException.cs:21`). There is no member that returns a file's size.
- `ShadeKitJson.Serialize` (`Core/Output/ShadeKitJson.cs:37`) writes 2-space indented JSON with LF and a trailing
  newline; `feature.json` is written with `Utf8.StrictWithoutBom` (`FeatureStore.cs:191`).
- FACT (checked with `dotnet fsi`, 2026-12-02): assigning an existing key of a `JsonObject` keeps the key at its
  position, and serializing a `JsonObject` with a camelCase naming policy writes its keys unchanged (`x-team` stays).
  This is what FR-10 relies on.
- `FeatureDocument` (`Core/Features/FeatureDocument.cs:26`) declares `Phase`, `CompletedSteps`, `PlanApproved`, and
  `History` (`IReadOnlyList<JsonElement>`); `FeatureSummary(Id, Title, Profile, Phase)` and `ResolvedBy`
  (`branch` / `pointer` / `none`) are in `Core/Features/FeatureCurrentData.cs:8`, `:35`.
- `FeaturePaths` (`Core/Features/FeaturePaths.cs`) builds the paths of a feature folder; IDs are checked against the
  ID pattern before they become paths.

**Git** (FACT): `IGitClient.GetUserAsync` returns `GitUser(Name, Email)`; an unset or empty value is `null`
(`Core/Git/IGitClient.cs:73`, `Core/Git/GitUser.cs:8`).

**Codes** (FACT): `ShadeKitCodes` (`Core/Output/ShadeKitCodes.cs`) holds `git-user-missing`, `feature-invalid`,
`no-current-feature`, `pointer-invalid`, `stale-pointer`; its remarks list which codes are warnings. The exit code
follows from `ShadeKitExitCodes.For` (`Core/Output/ShadeKitExitCodes.cs:34`): no new mapping is needed.

**Tests** (FACT):

- `tests/CreativeCoders.ShadeKit.Core.UnitTests` (MockFileSystem, FakeItEasy, AwesomeAssertions,
  `Microsoft.Extensions.TimeProvider.Testing` already referenced) and `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests`
  (real git, Spectre.Console.Testing, `FakeTimeProvider`).
- Naming example: `FeatureCommands_UnknownOption_ExitWithUsageErrorEnvelope` with
  `[Trait("Requirement", "cli-feature-commands:FR-4")]` (`IT/Feature/FeatureCommandTests.cs:219`); Arrange / Act /
  Assert comments.
- Unit test doubles: `FakeGit.InWorkTree(root, branch, user)` and `FakeGit.DefaultUser` (`UT/TestDoubles/FakeGit.cs:15`,
  `:52`); `FeatureFolders.WriteFeature(…, phase, createdAt, issueUrl)` always writes profile `feature`, empty
  `completedSteps`, `planApproved` false (`UT/TestDoubles/FeatureFolders.cs:28`); `FeatureFolders.WritePointer`;
  `FaultyFileSystem.FailOnWriteTo(inner, fullPath)` (`UT/TestDoubles/FaultyFileSystem.cs:85`); `FileSystemSnapshot.Capture`.
  MockFileSystem supports symbolic links (`UT/Files/RepositoryFilesTests.cs:81`).
- Integration infrastructure: `FeatureFixtures.CreateInitializedRepositoryAsync()` sets the local git user
  `Jane Doe <jane@example.com>` (`IT/Infrastructure/FeatureFixtures.cs:40`); `FeatureFixtures.WriteFeatureAsync(…,
  phase, createdAt)` (`:78`) and `WritePointerAsync` (`:110`); an empty local `user.email` hides a global one
  (`IT/Feature/FeatureNewTests.cs:174`). `InProcessFeature` runs services with real git and file system and a
  `FakeTimeProvider` at 2026-11-29 14:15 in a fixed UTC+01:00 zone (`IT/Infrastructure/InProcessFeature.cs:21`).
  `ShadeKitProcess`, `GitStateSnapshot`, and `EnvelopeJson` (`ErrorCode()`) exist. `FeatureRunGuaranteeTests` is the
  template for the git-state and stdin checks (`IT/Feature/FeatureRunGuaranteeTests.cs:72`, `:128`).
- Text renderers are tested with Spectre `TestConsole` (`IT/Output/FeatureTextRendererTests.cs`); the shared
  warning/error rendering is `EnvelopeTextRenderer.RenderMessages` (`Cli/Output/EnvelopeTextRenderer.cs:24`).

**Mock boundaries:** `IGitClient`, `IFileSystem`, `TimeProvider`. No new seam is needed.

**Looked for and not found:** a phase/step/profile constants type (deferred suggestion "A `FeaturePhases` constants
type", `docs/implementation/cli-feature-commands.md:206`; #1 adds `WorkflowDefinition`), a feature update or file-size
API, a `Workflow` folder in Core.

**Noted, not in scope:** the deferred findings of `cli-feature-commands` (`docs/implementation/cli-feature-commands.md`
§9) stay deferred. The managed section already tells agents to run `shade-kit status`
(`Core/AgentFiles/ManagedSection.cs:31`); nothing changes there.

## 4. Scope

**Covered:** FR-1…FR-6, FR-10…FR-14, FR-20…FR-26, FR-30…FR-34, FR-40…FR-44, FR-50…FR-54, FR-60, FR-61,
FR-70…FR-72; NFR-1…NFR-8; AC-1…AC-25; IF-1…IF-5 (assigned by this plan, see Spec Feedback).

**Not in this plan:** nothing from the spec. The spec's own Out of Scope items (`version`, `install`, `update`,
`feature drop`, `--feature`, skill changes, DoR/DoD checks, atomic writes and locking) stay out.

## 5. File Structure

Paths below `src/` and `tests/` are abbreviated: `Core/` = `src/CreativeCoders.ShadeKit.Core/`, `Cli/` =
`src/CreativeCoders.ShadeKit.Cli/`, `UT/` = `tests/CreativeCoders.ShadeKit.Core.UnitTests/`, `IT/` =
`tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/`. New Core types live in the new folder and namespace
`Core/Workflow/` (`CreativeCoders.ShadeKit.Core.Workflow`).

| Path | Status | Responsibility | Tasks |
|---|---|---|---|
| `Core/Workflow/WorkflowDefinition.cs` | new | step IDs, phases, profiles, steps per profile, next phase, artifact and skill per step (NFR-6) | #1 |
| `Core/Output/ShadeKitCodes.cs` | changed | the seven new codes, remarks (IF-5) | #1 |
| `Core/Workflow/FeatureState.cs` | new | the workflow state of a feature | #2 |
| `Core/Workflow/FeatureStateReader.cs` | new | valid-state check of `feature.json` (FR-5) | #2 |
| `Core/Workflow/HistoryEntry.cs` | new | one `history` entry and its JSON shape (IF-2) | #3 |
| `Core/Workflow/WorkflowRules.cs` | new | preconditions and state change of `phase enter`, `step done`, `plan approve` | #3, #4, #5 |
| `Core/Features/FeaturePaths.cs` | changed | path of an artifact in a feature folder | #4 |
| `Core/Workflow/NextSkill.cs` | new | one `next` entry and its kinds | #6 |
| `Core/Workflow/NextSkills.cs` | new | the `next` rule (FR-52) | #6 |
| `Core/Files/RepositoryFiles.cs` | changed | size of a regular file | #7 |
| `Core/Features/FeatureStore.cs` | changed | replaces the `feature.json` of a feature | #7 |
| `Core/Workflow/FeatureStateUpdate.cs` | new | writes a new state and entries into the `feature.json` content (FR-10) | #7 |
| `Core/Workflow/WorkflowContextLoader.cs` | new | locate → argument check → current feature → valid state | #8 |
| `Core/Workflow/WorkflowFailures.cs` | new | maps IO and git-start failures to error envelopes | #8 |
| `Core/Workflow/PhaseEnterRequest.cs` | new | input of `phase enter` | #9 |
| `Core/Workflow/StepDoneRequest.cs` | new | input of `step done` | #10 |
| `Core/Workflow/WorkflowStateData.cs` | new | `data` of the writing commands (IF-3) | #9 |
| `Core/Workflow/WorkflowService.cs` | new | runs `phase enter`, `step done`, `plan approve` | #9, #10 |
| `Core/Workflow/StatusData.cs` | new | `data` of `status` (IF-4) | #13 |
| `Core/Workflow/StatusService.cs` | new | runs `status` | #13 |
| `Cli/Step/StepCommandGroup.cs` | new | command group `step` | #15 |
| `Cli/Step/StepDoneCommand.cs` | new | `step done` command | #15 |
| `Cli/Step/StepDoneOptions.cs` | new | options of `step done` | #15 |
| `Cli/Plan/PlanCommandGroup.cs` | new | command group `plan` | #15 |
| `Cli/Plan/PlanApproveCommand.cs` | new | `plan approve` command | #15 |
| `Cli/Plan/PlanApproveOptions.cs` | new | options of `plan approve` | #15 |
| `Cli/Phase/PhaseCommandGroup.cs` | new | command group `phase` | #15 |
| `Cli/Phase/PhaseEnterCommand.cs` | new | `phase enter` command | #15 |
| `Cli/Phase/PhaseEnterOptions.cs` | new | options of `phase enter` | #15 |
| `Cli/Status/StatusCommand.cs` | new | `status` command | #15 |
| `Cli/Status/StatusOptions.cs` | new | options of `status` | #15 |
| `Cli/ShadeKitApp.cs` | changed | registers `WorkflowService` and `StatusService` | #15 |
| `Cli/Output/WorkflowTextRenderer.cs` | new | text output of the four commands | #15, #16 |
| `README.md` | changed | Roadmap rows, section `shade-kit status` and workflow commands (FR-70) | #18 |
| `docs/shade-kit-initial-concept.md` | changed | §3.1, §4.4, §6.6, status line (FR-71) | #18 |
| `UT/Workflow/WorkflowDefinitionTests.cs` | new | tests of the definition | #1 |
| `UT/Output/ShadeKitCodesTests.cs` | changed | code table of this spec | #1 |
| `UT/Workflow/FeatureStateReaderTests.cs` | new | FR-5 | #2 |
| `UT/Workflow/HistoryEntryTests.cs` | new | IF-2 | #3 |
| `UT/Workflow/EnterPhaseRulesTests.cs` | new | FR-41…FR-44 | #3 |
| `UT/Workflow/StepDoneRulesTests.cs` | new | FR-21…FR-26 | #4 |
| `UT/Workflow/ApprovePlanRulesTests.cs` | new | FR-30…FR-34 | #5 |
| `UT/Workflow/NextSkillsTests.cs` | new | FR-52, AC-18 | #6 |
| `UT/Files/RepositoryFilesTests.cs` | changed | `GetFileLength` | #7 |
| `UT/Features/FeatureStoreTests.cs` | changed | `Replace` | #7 |
| `UT/Workflow/FeatureStateUpdateTests.cs` | new | FR-10 | #7 |
| `UT/TestDoubles/FeatureFolders.cs` | changed | `WriteFeature` with profile, steps, approval | #8 |
| `UT/Workflow/WorkflowContextLoaderTests.cs` | new | FR-1, FR-2, FR-3, FR-5 | #8 |
| `UT/Workflow/WorkflowFailuresTests.cs` | new | FR-11 mapping | #8 |
| `UT/Workflow/WorkflowServiceTests.cs` | new | service rules (FR-12, FR-13, FR-14, FR-20, FR-40, FR-60) | #9, #10 |
| `UT/Workflow/WorkflowDataJsonTests.cs` | new | IF-3, IF-4 | #9, #13 |
| `UT/Workflow/WorkflowServiceIoErrorTests.cs` | new | AC-20 | #10 |
| `UT/Workflow/StatusServiceTests.cs` | new | FR-50, FR-51, NFR-1 | #13 |
| `IT/Infrastructure/InProcessWorkflow.cs` | new | runs the services in process with a fixed clock | #11, #12, #13 |
| `IT/Infrastructure/FeatureFixtures.cs` | changed | `WriteFeatureAsync` with profile, steps, approval | #11 |
| `IT/Workflow/PhaseEnterTests.cs` | new | AC-1, AC-2, AC-7, AC-12, AC-13, AC-15 | #11 |
| `IT/Workflow/StepDoneTests.cs` | new | AC-4, AC-5, AC-6, AC-9, AC-10, AC-11 | #12 |
| `IT/Workflow/PlanApproveTests.cs` | new | AC-8 | #12 |
| `IT/Workflow/StatusTests.cs` | new | AC-17, AC-19 | #13 |
| `IT/Workflow/WorkflowPreconditionTests.cs` | new | AC-14, AC-16, AC-23 | #14 |
| `IT/Workflow/WorkflowCommandTests.cs` | new | CLI contract (IF-1, FR-4, AC-3, AC-21, AC-22) | #15, #16 |
| `IT/Output/WorkflowTextRendererTests.cs` | new | FR-6, FR-54, FR-61 | #16 |
| `IT/Workflow/WorkflowRunGuaranteeTests.cs` | new | AC-25, NFR-3 | #17 |

## 6. Tasks

### Task #1 — Workflow definition and codes

Goal: one place in Core that knows the step IDs, phases, profiles, steps per profile, next phase, artifact and skill
per step, and the new codes (FR-21, FR-23, FR-41, FR-53, IF-5, NFR-6).
Depends on: none
Parallel with: —
Status: done

Consumes: `ShadeKitCodes` (existing)

Provides:
- `internal static class WorkflowDefinition` with
  - phase constants `PhaseNew = "new"`, `PhaseSpec = "spec"`, `PhaseImplement = "implement"`, `PhaseDone = "done"`;
    profile constants `ProfileFeature = "feature"`, `ProfileBugfix = "bugfix"`; step constants `StepResearch`,
    `StepRefine`, `StepDiagnoseBug`, `StepCreateSpec`, `StepCreateDevPlan`, `StepImplementDevPlan`; gate-skill
    constants `PlanSkill = "shade-kit-plan"`, `DoneSkill = "shade-kit-done"`
  - `static IReadOnlyList<string> StepIds` (the six IDs, in the order of spec §3 Terms), `static IReadOnlyList<string> Phases`
    (`new`, `spec`, `implement`, `done`), `static IReadOnlyList<string> Profiles`
  - `static bool IsStepId(string? value)`, `static bool IsPhase(string? value)`, `static bool IsProfile(string? value)`,
    `static bool IsEnterablePhase(string? value)` (`spec`, `implement`, `done`)
  - `static IReadOnlyList<WorkflowStep> StepsOf(string profile)` — profile order; `ArgumentException` for an unknown profile
  - `static string? NextPhase(string phase)` — `null` for `done`
  - `static string? ArtifactOf(string step)` — `research.md`, `diagnosis.md`, `spec.md`, `plan.md`, `verification.md`; `null` for `refine`
  - `static string SkillOf(string step)` — FR-53
  — for #2–#6, #9, #13
- `internal sealed record WorkflowStep(string Step, string Phase, string Skill)` (declared in `WorkflowDefinition.cs`) — for #6, #13
- `ShadeKitCodes.StepNotAllowed`, `PlanNotApproved`, `ArtifactMissing`, `StepRequired`, `WrongPhase`,
  `PhaseTransitionInvalid` (errors), `PlanApprovalReset` (warning) — for #3–#5

Files: `Core/Workflow/WorkflowDefinition.cs`, `Core/Output/ShadeKitCodes.cs`, `UT/Workflow/WorkflowDefinitionTests.cs`,
`UT/Output/ShadeKitCodesTests.cs`

Verifies:
  FR-21 → unit       WorkflowDefinitionTests.StepsOf_Profile_ReturnsStepsWithPhaseInProfileOrder
  FR-23 → unit       WorkflowDefinitionTests.ArtifactOf_Step_ReturnsSpecifiedFileNameOrNull
  FR-41 → unit       WorkflowDefinitionTests.NextPhase_Phase_ReturnsFollowingPhaseOrNull
  FR-53 → unit       WorkflowDefinitionTests.SkillOf_Step_ReturnsSpecifiedSkill
  IF-5  → contract   ShadeKitCodesTests.Codes_PhaseCodeTable_MatchSpecifiedValues

Todos:
- [x] Test `WorkflowDefinitionTests.StepsOf_Profile_ReturnsStepsWithPhaseInProfileOrder` for FR-21 (both profiles, spec §3 table) — failing
- [x] Test `WorkflowDefinitionTests.ArtifactOf_Step_ReturnsSpecifiedFileNameOrNull` for FR-23 (decision Q-22) — failing
- [x] Test `WorkflowDefinitionTests.NextPhase_Phase_ReturnsFollowingPhaseOrNull` for FR-41 — failing
- [x] Test `WorkflowDefinitionTests.SkillOf_Step_ReturnsSpecifiedSkill` for FR-53 (six steps; gate constants) — failing
- [x] Test `ShadeKitCodesTests.Codes_PhaseCodeTable_MatchSpecifiedValues` for IF-5 (spec §6.5: code, kind, exit code via `ShadeKitExitCodes.For`) — failing
- [x] (implementation detail) Test `WorkflowDefinitionTests.IsStepIdIsPhaseIsEnterablePhase_Value_MatchSpecifiedSets`
- [x] Implement `WorkflowDefinition` and `WorkflowStep`
- [x] Add the seven codes to `ShadeKitCodes`; update its remarks (`plan-approval-reset` and `git-user-missing` in the writing commands are warnings; `feature-invalid` is an error in the four commands)
- [x] XML documentation

Done when: all five tests pass, build and full test run green.

### Task #2 — Valid workflow state

Goal: read the workflow state of a stored feature and refuse a state that is not valid, naming the field (FR-5).
Depends on: #1
Parallel with: —
Status: done

Consumes: `WorkflowDefinition.IsProfile`, `IsPhase`, `StepsOf` — from #1; `StoredFeature`, `ShadeKitCodes.FeatureInvalid` (existing)

Provides:
- `internal sealed record FeatureState(string Id, string Profile, string Phase, IReadOnlyList<string> CompletedSteps, bool PlanApproved)`
  with `bool IsDone(string step)` — for #3–#9, #13
- `internal static class FeatureStateReader` with `static FeatureStateResult Read(StoredFeature feature)` and
  `internal sealed record FeatureStateResult(FeatureState? State, ShadeKitError? Error)` (declared in
  `FeatureStateReader.cs`). The error is `feature-invalid` with the message
  `The feature '<id>' is not in a valid state: the field '<field>' <reason>.`; with several broken fields the first in
  the order `profile`, `phase`, `completedSteps`, `planApproved`, `history` is named (G-5) — for #8

Files: `Core/Workflow/FeatureState.cs`, `Core/Workflow/FeatureStateReader.cs`, `UT/Workflow/FeatureStateReaderTests.cs`

Verifies:
  FR-5 → unit   FeatureStateReaderTests.Read_InvalidStateField_ReturnsFeatureInvalidNamingFirstBrokenField

Todos:
- [x] Test `FeatureStateReaderTests.Read_InvalidStateField_ReturnsFeatureInvalidNamingFirstBrokenField` for FR-5 (rows: profile `quick`; phase `review`; `completedSteps` missing / not an array / non-string entry / unknown ID / `refine` in a `bugfix` feature; `planApproved` `"yes"`; `history` an object; two broken fields → the first is named) — failing
- [x] (implementation detail) Test `FeatureStateReaderTests.Read_ValidState_ReturnsStateAndIgnoresHistoryEntries`
- [x] Implement `FeatureState` and `FeatureStateReader`
- [x] XML documentation

Done when: both tests pass, build and full test run green.

### Task #3 — History entries and `phase enter` rules

Goal: the `history` entry shape and the preconditions and state change of `phase enter` (IF-2, FR-41–FR-44).
Depends on: #1, #2
Parallel with: #6, #7, #8
Status: done

Consumes: `WorkflowDefinition` — from #1; `FeatureState` — from #2; `FeatureActor` (existing, `Core/Features/FeatureDocument.cs:129`)

Provides:
- `internal sealed record HistoryEntry(string Action, string? From = null, string? To = null, string? Step = null, IReadOnlyList<string>? RemovedSteps = null)`
  with constants `ActionEnter = "enter"`, `ActionApprove = "approve"`, `ActionStep = "step"`,
  `ActionApprovePlan = "approve-plan"`, `ActionResetPlanApproval = "reset-plan-approval"`, and
  `JsonObject ToJson(DateTimeOffset at, FeatureActor? by)`: properties in the order `at`, `by`, `action`, then `from`
  and `to` (enter, approve), `step` (step), or `removedSteps` (reset); `at` cut to whole seconds with its offset;
  `by` `null` when `by` is `null` — for #4, #5, #9, #10
- `internal static class WorkflowRules` with `static WorkflowOutcome EnterPhase(FeatureState state, string phase)`
  (`ArgumentException` for a phase that is not enterable) — for #9
- `internal sealed record WorkflowOutcome(WorkflowChange? Change, ShadeKitError? Error)` and
  `internal sealed record WorkflowChange(FeatureState NewState, IReadOnlyList<HistoryEntry> Entries, IReadOnlyList<ShadeKitWarning> Warnings)`
  (declared in `WorkflowRules.cs`) — for #4, #5, #9, #10

Files: `Core/Workflow/HistoryEntry.cs`, `Core/Workflow/WorkflowRules.cs`, `UT/Workflow/HistoryEntryTests.cs`,
`UT/Workflow/EnterPhaseRulesTests.cs`

Verifies:
  IF-2  → contract   HistoryEntryTests.ToJson_EachAction_MatchesSpecifiedShape
  FR-41 → unit       EnterPhaseRulesTests.EnterPhase_NotNextPhase_FailsWithPhaseTransitionInvalidNamingCurrentPhase
  FR-42 → unit       EnterPhaseRulesTests.EnterPhase_RequiredStepMissing_FailsWithStepRequiredNamingStep
  FR-43 → unit       EnterPhaseRulesTests.EnterPhase_SpecFromNew_SucceedsWithoutFurtherChecks
  FR-44 → unit       EnterPhaseRulesTests.EnterPhase_Allowed_SetsPhaseAndAddsEnterOrApproveEntry

Todos:
- [x] Test `HistoryEntryTests.ToJson_EachAction_MatchesSpecifiedShape` for IF-2 (spec §6.3: five actions, property order, `by` object and `null`, `removedSteps` `[]` and `["implement-dev-plan"]`, `at` `2026-12-02T10:00:00+01:00` from a value with milliseconds) — failing
- [x] Test `EnterPhaseRulesTests.EnterPhase_NotNextPhase_FailsWithPhaseTransitionInvalidNamingCurrentPhase` for FR-41 (every phase × every enterable target that is not next, including the current phase and every call in `done`) — failing
- [x] Test `EnterPhaseRulesTests.EnterPhase_RequiredStepMissing_FailsWithStepRequiredNamingStep` for FR-42 (`implement` without `create-spec`, `done` without `implement-dev-plan`) — failing
- [x] Test `EnterPhaseRulesTests.EnterPhase_SpecFromNew_SucceedsWithoutFurtherChecks` for FR-43 — failing
- [x] Test `EnterPhaseRulesTests.EnterPhase_Allowed_SetsPhaseAndAddsEnterOrApproveEntry` for FR-44 (`enter` new→spec; `approve` spec→implement and implement→done; steps and approval unchanged) — failing
- [x] Implement `HistoryEntry`, `WorkflowOutcome`, `WorkflowChange`, `WorkflowRules.EnterPhase`
- [x] XML documentation

Done when: all five tests pass, build and full test run green.

### Task #4 — `step done` rules

Goal: the preconditions, check order, and state change of `step done`, including the reset by a new plan (FR-21–FR-26).
Depends on: #1, #2, #3
Parallel with: #6, #7, #8, #9
Status: done

Consumes: `WorkflowDefinition.StepsOf`, `ArtifactOf` — from #1; `FeatureState` — from #2; `HistoryEntry`,
`WorkflowRules`, `WorkflowOutcome`, `WorkflowChange` — from #3

Provides:
- `WorkflowRules.StepDone(FeatureState state, string step, Func<string, bool> isArtifactPresent)` → `WorkflowOutcome`;
  `isArtifactPresent` gets the artifact file name (for example `research.md`); `ArgumentException` for a value that is
  not a step ID — for #10
- `FeaturePaths.ArtifactFile(string id, string fileName)` → `.shadekit/features/<id>/<fileName>` (used in the
  `artifact-missing` message) — for #5, #9, #10

Files: `Core/Workflow/WorkflowRules.cs`, `Core/Features/FeaturePaths.cs`, `UT/Workflow/StepDoneRulesTests.cs`

Verifies:
  FR-21 → unit   StepDoneRulesTests.StepDone_StepNotInCurrentPhaseOfProfile_FailsWithStepNotAllowed
  FR-22 → unit   StepDoneRulesTests.StepDone_ImplementDevPlanWithoutApproval_FailsWithPlanNotApproved
  FR-23 → unit   StepDoneRulesTests.StepDone_ArtifactNotPresent_FailsWithArtifactMissingNamingPath
  FR-24 → unit   StepDoneRulesTests.StepDone_SeveralChecksFail_ReportsFirstInSpecifiedOrder
  FR-25 → unit   StepDoneRulesTests.StepDone_Allowed_AddsStepOnceAndAppendsStepEntry
  FR-26 → unit   StepDoneRulesTests.StepDone_CreateDevPlanAfterApprovalOrImplementation_ResetsApprovalWithWarning

Todos:
- [x] Test `StepDoneRulesTests.StepDone_StepNotInCurrentPhaseOfProfile_FailsWithStepNotAllowed` for FR-21 (every step in `new` and `done`; `research`/`refine` in `bugfix`; `diagnose-bug` in `feature`; spec steps in `implement`) — failing
- [x] Test `StepDoneRulesTests.StepDone_ImplementDevPlanWithoutApproval_FailsWithPlanNotApproved` for FR-22 — failing
- [x] Test `StepDoneRulesTests.StepDone_ArtifactNotPresent_FailsWithArtifactMissingNamingPath` for FR-23 (each step with artifact; `refine` succeeds without asking the predicate) — failing
- [x] Test `StepDoneRulesTests.StepDone_SeveralChecksFail_ReportsFirstInSpecifiedOrder` for FR-24 — failing
- [x] Test `StepDoneRulesTests.StepDone_Allowed_AddsStepOnceAndAppendsStepEntry` for FR-25 (first record appends; a repeat keeps the position and adds a second entry) — failing
- [x] Test `StepDoneRulesTests.StepDone_CreateDevPlanAfterApprovalOrImplementation_ResetsApprovalWithWarning` for FR-26 (approved only → `removedSteps` `[]`; approved + `implement-dev-plan` → `["implement-dev-plan"]`; `implement-dev-plan` without approval; first record → no reset, no warning; warning message names what was reset) — failing
- [x] Implement `WorkflowRules.StepDone` and `FeaturePaths.ArtifactFile`
- [x] XML documentation

Done when: all six tests pass, build and full test run green.

### Task #5 — `plan approve` rules

Goal: the preconditions, check order, and state change of `plan approve` (FR-30–FR-34).
Depends on: #1, #2, #3, #4
Parallel with: #6, #7, #8, #9
Status: done

Consumes: `WorkflowDefinition` — from #1; `FeatureState` — from #2; `HistoryEntry`, `WorkflowRules`,
`WorkflowOutcome` — from #3; `FeaturePaths.ArtifactFile` — from #4

Provides:
- `WorkflowRules.ApprovePlan(FeatureState state, Func<string, bool> isArtifactPresent)` → `WorkflowOutcome` — for #10

Files: `Core/Workflow/WorkflowRules.cs`, `UT/Workflow/ApprovePlanRulesTests.cs`

Verifies:
  FR-30 → unit   ApprovePlanRulesTests.ApprovePlan_PhaseNotImplement_FailsWithWrongPhase
  FR-31 → unit   ApprovePlanRulesTests.ApprovePlan_CreateDevPlanNotDone_FailsWithStepRequired
  FR-32 → unit   ApprovePlanRulesTests.ApprovePlan_PlanFileNotPresent_FailsWithArtifactMissing
  FR-33 → unit   ApprovePlanRulesTests.ApprovePlan_SeveralChecksFail_ReportsFirstInSpecifiedOrder
  FR-34 → unit   ApprovePlanRulesTests.ApprovePlan_Allowed_SetsApprovedAndAppendsApprovePlanEntry

Todos:
- [x] Test `ApprovePlanRulesTests.ApprovePlan_PhaseNotImplement_FailsWithWrongPhase` for FR-30 (`new`, `spec`, `done`) — failing
- [x] Test `ApprovePlanRulesTests.ApprovePlan_CreateDevPlanNotDone_FailsWithStepRequired` for FR-31 — failing
- [x] Test `ApprovePlanRulesTests.ApprovePlan_PlanFileNotPresent_FailsWithArtifactMissing` for FR-32 — failing
- [x] Test `ApprovePlanRulesTests.ApprovePlan_SeveralChecksFail_ReportsFirstInSpecifiedOrder` for FR-33 — failing
- [x] Test `ApprovePlanRulesTests.ApprovePlan_Allowed_SetsApprovedAndAppendsApprovePlanEntry` for FR-34 (also when already approved) — failing
- [x] Implement `WorkflowRules.ApprovePlan`
- [x] XML documentation

Done when: all five tests pass, build and full test run green.

### Task #6 — `next` rule

Goal: the skills the human can call next, by the table of FR-52, with the alternatives in profile order (FR-52, AC-18).
Depends on: #1, #2
Parallel with: #3, #4, #5, #7, #8, #9
Status: done

Consumes: `WorkflowDefinition` (`StepsOf`, `SkillOf`, `PlanSkill`, `DoneSkill`) — from #1; `FeatureState` — from #2

Provides:
- `public sealed record NextSkill(string Skill, string Kind, string? Step, bool Recommended)` and
  `public static class NextSkillKinds` with `Step = "step"`, `Gate = "gate"`, `PlanApproval = "plan-approval"`
  (both in `NextSkill.cs`) — for #13
- `internal static class NextSkills` with `static IReadOnlyList<NextSkill> For(FeatureState state)`: the first
  matching row of the FR-52 table wins (G-3); alternatives are `kind` `step` with their step ID (G-12), in profile
  order (C-1); a skill appears at most once — for #13

Files: `Core/Workflow/NextSkill.cs`, `Core/Workflow/NextSkills.cs`, `UT/Workflow/NextSkillsTests.cs`

Verifies:
  FR-52 → unit   NextSkillsTests.For_AnyState_FirstMatchingRowWinsWithOneRecommendationAndUniqueSkills
  AC-18 → unit   NextSkillsTests.For_EachTableRowAndProfile_MatchesSpecifiedEntries

Todos:
- [x] Test `NextSkillsTests.For_AnyState_FirstMatchingRowWinsWithOneRecommendationAndUniqueSkills` for FR-52 (exactly one `recommended` outside `done`; no skill twice; `implement` without `create-dev-plan` but approved by hand still gives the `create-dev-plan` row) — failing
- [x] Test `NextSkillsTests.For_EachTableRowAndProfile_MatchesSpecifiedEntries` for AC-18 (every FR-52 row × `feature` and `bugfix`, full entry lists in order; row "implement-dev-plan done" → `shade-kit-done` gate, then `shade-kit-plan`, `shade-kit-implement` per C-1; `done` → empty) — failing
- [x] Implement `NextSkill`, `NextSkillKinds`, `NextSkills.For`
- [x] XML documentation

Done when: both tests pass, build and full test run green.

### Task #7 — Feature folder IO

Goal: write a new state into `feature.json` without touching other fields, and tell whether an artifact is present
(FR-10, FR-11, FR-23, NFR-4, NFR-7).
Depends on: #2
Parallel with: #3, #4, #5, #6, #8
Status: done

Consumes: `FeatureState` — from #2; `RepositoryFiles`, `FeatureStore`, `FeaturePaths`, `ShadeKitJson`, `Utf8` (existing)

Provides:
- `RepositoryFiles.GetFileLength(string relativePath)` → `long?`: the length of a regular file; `null` if nothing
  exists there or it is a directory; through the link guard; `FileOperationException` on an IO failure or a link
  that leads outside the root (G-10) — for #10
- `FeatureStore.Replace(string id, JsonObject content)`: writes `ShadeKitJson.Serialize(content)` as UTF-8 without
  BOM to `feature.json` with `RepositoryFiles.WriteAllBytes`; `ArgumentException` for an invalid ID;
  `FileOperationException` naming the path — for #9, #10
- `internal static class FeatureStateUpdate` with
  `static void Apply(JsonObject content, FeatureState newState, IReadOnlyList<JsonObject> newEntries)`: sets `phase`,
  `completedSteps`, `planApproved` in place and appends the entries to `history` — for #9, #10

Files: `Core/Files/RepositoryFiles.cs`, `Core/Features/FeatureStore.cs`, `Core/Workflow/FeatureStateUpdate.cs`,
`UT/Files/RepositoryFilesTests.cs`, `UT/Features/FeatureStoreTests.cs`, `UT/Workflow/FeatureStateUpdateTests.cs`

Verifies:
  FR-10 → unit        FeatureStateUpdateTests.Apply_NewState_ChangesOnlyStateFieldsAndKeepsOthersInOrder
  FR-11 → unit        FeatureStoreTests.Replace_WriteFails_ThrowsFileOperationExceptionNamingPath
  FR-23 → unit        RepositoryFilesTests.GetFileLength_FileEmptyFileDirectoryOrMissing_ReturnsLengthOrNull
  NFR-4 → automated   FeatureStoreTests.Replace_Content_WritesUtf8WithoutBomTwoSpaceIndentAndTrailingNewline
  NFR-7 → automated   RepositoryFilesTests.GetFileLength_LinkOutsideRoot_ThrowsFileOperationException

Todos:
- [x] Test `FeatureStateUpdateTests.Apply_NewState_ChangesOnlyStateFieldsAndKeepsOthersInOrder` for FR-10 (unknown `x-team` between `title` and `profile`; existing entries stay) — failing
- [x] Test `FeatureStoreTests.Replace_WriteFails_ThrowsFileOperationExceptionNamingPath` for FR-11 (`FaultyFileSystem.FailOnWriteTo`) — failing
- [x] Test `RepositoryFilesTests.GetFileLength_FileEmptyFileDirectoryOrMissing_ReturnsLengthOrNull` for FR-23 — failing
- [x] Test `FeatureStoreTests.Replace_Content_WritesUtf8WithoutBomTwoSpaceIndentAndTrailingNewline` for NFR-4 (byte comparison) — failing
- [x] Test `RepositoryFilesTests.GetFileLength_LinkOutsideRoot_ThrowsFileOperationException` for NFR-7 (MockFileSystem symbolic link) — failing
- [x] Implement `RepositoryFiles.GetFileLength`, `FeatureStore.Replace`, `FeatureStateUpdate.Apply`
- [x] XML documentation (update the `FeatureStore` class summary: it now also replaces `feature.json`)

Done when: all five tests pass, build and full test run green.

### Task #8 — Current-feature context and failure mapping

Goal: the common part of all four commands: locate the initialised repository, check the argument, resolve the
current feature, check the valid state, and map IO and git-start failures (FR-1, FR-2, FR-3, FR-5, FR-11; C-2).
Depends on: #2
Parallel with: #3, #4, #5, #6, #7
Status: done

Consumes: `FeatureStateReader`, `FeatureState` — from #2; `InitializedRepositoryLocator`, `CurrentFeatureResolver`,
`FeatureStore`, `ResolvedBy` (existing)

Provides:
- `internal sealed record WorkflowContext(InitializedRepository Repository, StoredFeature Feature, FeatureState State, ResolvedBy ResolvedBy, IReadOnlyList<ShadeKitWarning> Warnings)`
  and `internal sealed record WorkflowContextResult(WorkflowContext? Context, ShadeKitError? Error, IReadOnlyList<ShadeKitWarning> Warnings)`
  (declared in `WorkflowContextLoader.cs`) — for #9, #10, #13
- `internal sealed class WorkflowContextLoader(IGitClient git, IFileSystem fileSystem)` with
  `Task<WorkflowContextResult> LoadAsync(string startDirectory, Func<ShadeKitError?> checkArguments, CancellationToken cancellationToken)`:
  locate (FR-1, FR-2; `config.json` not parsed) → `checkArguments` (C-2) → resolve (FR-3; `no-current-feature`,
  resolver warnings passed on also with the error) → `FeatureStateReader.Read` (FR-5). Throws
  `FileOperationException` / `GitNotFoundException` from the resolver — for #9, #10, #13
- `internal static class WorkflowFailures` with
  `static Task<Envelope<TData>> MapAsync<TData>(Func<Task<Envelope<TData>>> command)`: `FileOperationException` →
  `io-error` with the exception message (it ends with the path); `GitNotFoundException` → `git-not-found` — for #9, #10, #13
- `FeatureFolders.WriteFeature(MockFileSystem fileSystem, string root, string id, string phase = "new", string createdAt = "2026-11-29T14:15:00+01:00", string? issueUrl = null, string profile = "feature", IReadOnlyList<string>? completedSteps = null, bool planApproved = false)`
  (existing callers unchanged) — for #9, #10, #13

Files: `Core/Workflow/WorkflowContextLoader.cs`, `Core/Workflow/WorkflowFailures.cs`, `UT/TestDoubles/FeatureFolders.cs`,
`UT/Workflow/WorkflowContextLoaderTests.cs`, `UT/Workflow/WorkflowFailuresTests.cs`

Verifies:
  FR-1  → unit   WorkflowContextLoaderTests.LoadAsync_RepositoryCheckFails_ReturnsLocatorError
  FR-2  → unit   WorkflowContextLoaderTests.LoadAsync_ShadeKitFolderOrConfigMissing_ReturnsNotInitialized
  FR-3  → unit   WorkflowContextLoaderTests.LoadAsync_NoCurrentFeature_FailsWithNoCurrentFeatureAndPassesPointerWarning
  FR-5  → unit   WorkflowContextLoaderTests.LoadAsync_InvalidState_FailsWithFeatureInvalid
  FR-11 → unit   WorkflowFailuresTests.MapAsync_FileOperationOrGitNotFound_ReturnsIoErrorOrGitNotFound

Todos:
- [x] Test `WorkflowContextLoaderTests.LoadAsync_RepositoryCheckFails_ReturnsLocatorError` for FR-1 (`not-a-git-repo`, `bare-repo`, `inside-git-dir`, `git-not-found`) — failing
- [x] Test `WorkflowContextLoaderTests.LoadAsync_ShadeKitFolderOrConfigMissing_ReturnsNotInitialized` for FR-2 (also: an invalid `config.json` does not fail) — failing
- [x] Test `WorkflowContextLoaderTests.LoadAsync_NoCurrentFeature_FailsWithNoCurrentFeatureAndPassesPointerWarning` for FR-3 (no pointer; stale pointer → warning `stale-pointer`; branch resolution → `ResolvedBy.Branch`) — failing
- [x] Test `WorkflowContextLoaderTests.LoadAsync_InvalidState_FailsWithFeatureInvalid` for FR-5 — failing
- [x] Test `WorkflowFailuresTests.MapAsync_FileOperationOrGitNotFound_ReturnsIoErrorOrGitNotFound` for FR-11 — failing
- [x] (implementation detail, C-2) Test `WorkflowContextLoaderTests.LoadAsync_ArgumentCheckFails_ReportsItAfterLocateAndBeforeResolution`
- [x] Extend `FeatureFolders.WriteFeature` with `profile`, `completedSteps`, `planApproved`
- [x] Implement `WorkflowContextLoader`, `WorkflowContext`, `WorkflowContextResult`, `WorkflowFailures`
- [x] XML documentation

Done when: all six tests pass, build and full test run green.

### Task #9 — `WorkflowService`: `phase enter`

Goal: the first writing command end to end in Core: argument check, rules, git user, time, write, data (FR-12, FR-13,
FR-40, FR-60, IF-3).
Depends on: #3, #7, #8
Parallel with: #4, #5, #6
Status: done

Consumes: `WorkflowDefinition.IsEnterablePhase` — from #1; `WorkflowRules.EnterPhase`, `HistoryEntry.ToJson` — from #3;
`FeatureStore.Replace`, `FeatureStateUpdate.Apply` — from #7; `WorkflowContextLoader`, `WorkflowFailures` — from #8;
`IGitClient.GetUserAsync`, `TimeProvider.GetLocalNow` (existing)

Provides:
- `public sealed record PhaseEnterRequest(string StartDirectory, string Phase)` — for #11, #15
- `public sealed record WorkflowStateData(string Id, string Phase, IReadOnlyList<string> CompletedSteps, bool PlanApproved, IReadOnlyList<JsonObject> History)`
  (`History` holds only the entries of this call) — for #10, #15, #16
- `public sealed class WorkflowService(IGitClient git, IFileSystem fileSystem, TimeProvider timeProvider)` with
  `Task<Envelope<WorkflowStateData>> EnterPhaseAsync(PhaseEnterRequest request, CancellationToken cancellationToken = default)`.
  Warnings in the order: resolution warnings, `git-user-missing`, warnings of the rule (G-4) — for #10, #11, #15

Files: `Core/Workflow/PhaseEnterRequest.cs`, `Core/Workflow/WorkflowStateData.cs`, `Core/Workflow/WorkflowService.cs`,
`UT/Workflow/WorkflowServiceTests.cs`, `UT/Workflow/WorkflowDataJsonTests.cs`

Verifies:
  FR-12 → unit       WorkflowServiceTests.EnterPhaseAsync_Success_WritesAtAsLocalTimeWithOffsetInWholeSeconds
  FR-13 → unit       WorkflowServiceTests.EnterPhaseAsync_GitUserIncomplete_WritesByNullAndWarnsGitUserMissing
  FR-40 → unit       WorkflowServiceTests.EnterPhaseAsync_PhaseNotEnterable_FailsWithUsageErrorAfterRepositoryChecks
  FR-60 → unit       WorkflowServiceTests.EnterPhaseAsync_Success_ReturnsNewStateAndOnlyThisCallsEntries
  IF-3  → contract   WorkflowDataJsonTests.Serialize_WorkflowStateData_MatchesSpecifiedShape

Todos:
- [x] Test `WorkflowServiceTests.EnterPhaseAsync_Success_WritesAtAsLocalTimeWithOffsetInWholeSeconds` for FR-12 (`FakeTimeProvider` with milliseconds and a UTC+01:00 zone) — failing
- [x] Test `WorkflowServiceTests.EnterPhaseAsync_GitUserIncomplete_WritesByNullAndWarnsGitUserMissing` for FR-13 (name missing; email missing; both set → `by` object, no warning) — failing
- [x] Test `WorkflowServiceTests.EnterPhaseAsync_PhaseNotEnterable_FailsWithUsageErrorAfterRepositoryChecks` for FR-40 (`new`, `foo`, `""`; outside a repository → locator error; without a current feature → still `usage-error`) — failing
- [x] Test `WorkflowServiceTests.EnterPhaseAsync_Success_ReturnsNewStateAndOnlyThisCallsEntries` for FR-60 — failing
- [x] Test `WorkflowDataJsonTests.Serialize_WorkflowStateData_MatchesSpecifiedShape` for IF-3 (spec §6.4 first example) — failing
- [x] Implement `PhaseEnterRequest`, `WorkflowStateData`, `WorkflowService.EnterPhaseAsync` (run through `WorkflowFailures.MapAsync`)
- [x] XML documentation

Done when: all five tests pass, build and full test run green.

### Task #10 — `WorkflowService`: `step done` and `plan approve`

Goal: the other two writing commands in Core, with checks before the write and IO errors (FR-12, FR-14, FR-20, AC-20).
Depends on: #4, #5, #9
Parallel with: #11, #13
Status: done

Consumes: `WorkflowDefinition.IsStepId` — from #1; `WorkflowRules.StepDone` — from #4; `WorkflowRules.ApprovePlan` —
from #5; `RepositoryFiles.GetFileLength`, `FeatureStore.Replace`, `FeatureStateUpdate.Apply` — from #7;
`FeaturePaths.ArtifactFile` — from #4; `WorkflowService`, `WorkflowStateData` — from #9; `FaultyFileSystem`,
`FileSystemSnapshot` (existing)

Provides:
- `public sealed record StepDoneRequest(string StartDirectory, string Step)` — for #12, #15
- `WorkflowService.StepDoneAsync(StepDoneRequest request, CancellationToken cancellationToken = default)` and
  `WorkflowService.ApprovePlanAsync(string startDirectory, CancellationToken cancellationToken = default)`, both
  `Task<Envelope<WorkflowStateData>>`; an artifact is present when `GetFileLength(FeaturePaths.ArtifactFile(id, file)) > 0`
  — for #12, #15

Files: `Core/Workflow/StepDoneRequest.cs`, `Core/Workflow/WorkflowService.cs`, `UT/Workflow/WorkflowServiceTests.cs`,
`UT/Workflow/WorkflowServiceIoErrorTests.cs`

Verifies:
  FR-12 → unit         WorkflowServiceTests.StepDoneAsync_ResetsApproval_WritesBothEntriesWithSameAt
  FR-14 → unit         WorkflowServiceTests.WritingCommands_PreconditionFails_LeaveFilesUnchanged
  FR-20 → unit         WorkflowServiceTests.StepDoneAsync_UnknownStep_FailsWithUsageErrorAfterRepositoryChecks
  AC-20 → acceptance   WorkflowServiceIoErrorTests.WritingCommands_FeatureJsonWriteFails_ReturnIoErrorNamingPath

Todos:
- [x] Test `WorkflowServiceTests.StepDoneAsync_ResetsApproval_WritesBothEntriesWithSameAt` for FR-12 — failing
- [x] Test `WorkflowServiceTests.WritingCommands_PreconditionFails_LeaveFilesUnchanged` for FR-14 (one failing check per command, `FileSystemSnapshot` before and after) — failing
- [x] Test `WorkflowServiceTests.StepDoneAsync_UnknownStep_FailsWithUsageErrorAfterRepositoryChecks` for FR-20 (`foo`, `""`, `Research`) — failing
- [x] Test `WorkflowServiceIoErrorTests.WritingCommands_FeatureJsonWriteFails_ReturnIoErrorNamingPath` for AC-20 (all three writing commands, `FaultyFileSystem.FailOnWriteTo` on `feature.json`) — failing
- [x] Implement `StepDoneRequest`, `WorkflowService.StepDoneAsync`, `WorkflowService.ApprovePlanAsync`
- [x] XML documentation

Done when: all four tests pass, build and full test run green.

### Task #11 — `phase enter` acceptance

Goal: `phase enter` with real git and file system (AC-1, AC-2, AC-7, AC-12, AC-13, AC-15).
Depends on: #9
Parallel with: #10
Status: done

Consumes: `WorkflowService.EnterPhaseAsync`, `PhaseEnterRequest` — from #9; `FeatureFixtures`, `TempGitRepository`
(existing)

Provides:
- `internal static class InProcessWorkflow` with
  `Task<Envelope<WorkflowStateData>> EnterPhaseAsync(PhaseEnterRequest request, FakeTimeProvider? time = null)` (real
  `GitCliClient` and `FileSystem`; default clock 2026-12-02 10:00 in a fixed UTC+01:00 zone) — for #12, #13, #14
- `FeatureFixtures.WriteFeatureAsync(TempGitRepository repository, string id, string phase = "new", string createdAt = "2026-11-29T14:15:00+01:00", string profile = "feature", IReadOnlyList<string>? completedSteps = null, bool planApproved = false)`
  (existing callers unchanged) — for #12, #13, #14

Files: `IT/Infrastructure/InProcessWorkflow.cs`, `IT/Infrastructure/FeatureFixtures.cs`, `IT/Workflow/PhaseEnterTests.cs`

Verifies:
  AC-1  → acceptance   PhaseEnterTests.EnterSpec_FromNewWithGitUser_SetsPhaseAndAppendsEnterEntry
  AC-2  → acceptance   PhaseEnterTests.Enter_NotNextPhase_FailsWithPhaseTransitionInvalidAndLeavesFileUnchanged
  AC-7  → acceptance   PhaseEnterTests.EnterImplement_WithAndWithoutCreateSpec_FailsOrAppendsApproveEntry
  AC-12 → acceptance   PhaseEnterTests.EnterDone_ImplementDevPlanDone_SetsDoneAndAppendsApproveEntry
  AC-13 → acceptance   PhaseEnterTests.EnterSpec_UserEmailMissing_WritesByNullAndWarnsGitUserMissing
  AC-15 → acceptance   PhaseEnterTests.EnterSpec_UnknownField_KeepsFieldPositionAndFileFormat

Todos:
- [x] Test `PhaseEnterTests.EnterSpec_FromNewWithGitUser_SetsPhaseAndAppendsEnterEntry` for AC-1 — failing
- [x] Test `PhaseEnterTests.Enter_NotNextPhase_FailsWithPhaseTransitionInvalidAndLeavesFileUnchanged` for AC-2 — failing
- [x] Test `PhaseEnterTests.EnterImplement_WithAndWithoutCreateSpec_FailsOrAppendsApproveEntry` for AC-7 — failing
- [x] Test `PhaseEnterTests.EnterDone_ImplementDevPlanDone_SetsDoneAndAppendsApproveEntry` for AC-12 — failing
- [x] Test `PhaseEnterTests.EnterSpec_UserEmailMissing_WritesByNullAndWarnsGitUserMissing` for AC-13 (empty local `user.email`) — failing
- [x] Test `PhaseEnterTests.EnterSpec_UnknownField_KeepsFieldPositionAndFileFormat` for AC-15 (byte check: no BOM, 2 spaces, trailing LF) — failing
- [x] Implement `InProcessWorkflow.EnterPhaseAsync`; extend `FeatureFixtures.WriteFeatureAsync`
- [x] Fix whatever the tests reveal
- [x] XML documentation

Done when: all six tests pass, build and full test run green.

### Task #12 — `step done` and `plan approve` acceptance

Goal: `step done` and `plan approve` with real git and file system (AC-4, AC-5, AC-6, AC-8, AC-9, AC-10, AC-11).
Depends on: #10, #11
Parallel with: —
Status: done

Consumes: `WorkflowService.StepDoneAsync`, `ApprovePlanAsync`, `StepDoneRequest` — from #10; `InProcessWorkflow`,
`FeatureFixtures.WriteFeatureAsync` — from #11

Provides:
- `InProcessWorkflow.StepDoneAsync(StepDoneRequest request, FakeTimeProvider? time = null)` and
  `InProcessWorkflow.ApprovePlanAsync(string startDirectory, FakeTimeProvider? time = null)` — for #14

Files: `IT/Infrastructure/InProcessWorkflow.cs`, `IT/Workflow/StepDoneTests.cs`, `IT/Workflow/PlanApproveTests.cs`

Verifies:
  AC-4  → acceptance   StepDoneTests.StepDone_StepNotOfPhaseOrProfile_FailsWithStepNotAllowed
  AC-5  → acceptance   StepDoneTests.StepDoneResearch_MissingEmptyOrPresentArtifact_FailsOrRecordsStep
  AC-6  → acceptance   StepDoneTests.StepDoneRefine_Again_KeepsStepsAndAppendsSecondEntry
  AC-8  → acceptance   PlanApproveTests.PlanApprove_EachPrecondition_FailsWithCodeOrApprovesAgain
  AC-9  → acceptance   StepDoneTests.StepDoneImplementDevPlan_PlanNotApproved_FailsEvenWithVerification
  AC-10 → acceptance   StepDoneTests.StepDoneCreateDevPlan_AfterApprovalAndImplementation_ResetsAndBlocksDone
  AC-11 → acceptance   StepDoneTests.StepDoneCreateDevPlan_FirstTime_AppendsOnlyStepEntryWithoutWarning

Todos:
- [x] Test `StepDoneTests.StepDone_StepNotOfPhaseOrProfile_FailsWithStepNotAllowed` for AC-4 — failing
- [x] Test `StepDoneTests.StepDoneResearch_MissingEmptyOrPresentArtifact_FailsOrRecordsStep` for AC-5 — failing
- [x] Test `StepDoneTests.StepDoneRefine_Again_KeepsStepsAndAppendsSecondEntry` for AC-6 — failing
- [x] Test `PlanApproveTests.PlanApprove_EachPrecondition_FailsWithCodeOrApprovesAgain` for AC-8 — failing
- [x] Test `StepDoneTests.StepDoneImplementDevPlan_PlanNotApproved_FailsEvenWithVerification` for AC-9 — failing
- [x] Test `StepDoneTests.StepDoneCreateDevPlan_AfterApprovalAndImplementation_ResetsAndBlocksDone` for AC-10 (same `at`, `removedSteps`, warning, then `phase enter done` → `step-required`) — failing
- [x] Test `StepDoneTests.StepDoneCreateDevPlan_FirstTime_AppendsOnlyStepEntryWithoutWarning` for AC-11 — failing
- [x] Implement `InProcessWorkflow.StepDoneAsync` and `ApprovePlanAsync`
- [x] Fix whatever the tests reveal
- [x] XML documentation

Done when: all seven tests pass, build and full test run green.

### Task #13 — `StatusService`

Goal: the read-only `status` in Core with its data and acceptance tests (FR-50, FR-51, IF-4, NFR-1, AC-17, AC-19).
Depends on: #6, #8, #11
Parallel with: #10
Status: done

Consumes: `WorkflowDefinition.StepsOf` — from #1; `NextSkill`, `NextSkills.For` — from #6; `WorkflowContextLoader`,
`WorkflowFailures` — from #8; `InProcessWorkflow`, `FeatureFixtures.WriteFeatureAsync` — from #11;
`WorkflowDataJsonTests` — from #9; `FeatureSummary`, `ResolvedBy`, `RepositoryFiles.ListFiles` (existing)

Provides:
- `public sealed record StatusStep(string Step, string Phase, string Skill, bool Done)` and
  `public sealed record StatusData(FeatureSummary Feature, ResolvedBy ResolvedBy, bool PlanApproved, IReadOnlyList<StatusStep> Steps, IReadOnlyList<NextSkill> Next, IReadOnlyList<string> Files)`
  (both in `StatusData.cs`) — for #15, #16
- `public sealed class StatusService(IGitClient git, IFileSystem fileSystem)` with
  `Task<Envelope<StatusData>> GetStatusAsync(string startDirectory, CancellationToken cancellationToken = default)`;
  it never calls `GetUserAsync` and never writes — for #14, #15
- `InProcessWorkflow.StatusAsync(string startDirectory)` — for #14

Files: `Core/Workflow/StatusData.cs`, `Core/Workflow/StatusService.cs`, `UT/Workflow/StatusServiceTests.cs`,
`UT/Workflow/WorkflowDataJsonTests.cs`, `IT/Infrastructure/InProcessWorkflow.cs`, `IT/Workflow/StatusTests.cs`

Verifies:
  FR-50 → unit         StatusServiceTests.GetStatusAsync_AnyState_WritesNothingAndDoesNotReadGitUser
  FR-51 → unit         StatusServiceTests.GetStatusAsync_ValidFeature_ReturnsFeatureStepsNextAndSortedFiles
  IF-4  → contract     WorkflowDataJsonTests.Serialize_StatusData_MatchesSpecifiedShape
  NFR-1 → automated    StatusServiceTests.GetStatusAsync_NestedFiles_ReturnsRepositoryRelativeSlashPaths
  AC-17 → acceptance   StatusTests.Status_ResearchDone_ReturnsSpecifiedData
  AC-19 → acceptance   StatusTests.Status_WithoutGitUser_SucceedsAndLeavesFilesUnchanged

Todos:
- [x] Test `StatusServiceTests.GetStatusAsync_AnyState_WritesNothingAndDoesNotReadGitUser` for FR-50 (strict fake for `GetUserAsync`, `FileSystemSnapshot`) — failing
- [x] Test `StatusServiceTests.GetStatusAsync_ValidFeature_ReturnsFeatureStepsNextAndSortedFiles` for FR-51 — failing
- [x] Test `WorkflowDataJsonTests.Serialize_StatusData_MatchesSpecifiedShape` for IF-4 (spec §6.4 `status` example; `kind` `plan-approval` written as is) — failing
- [x] Test `StatusServiceTests.GetStatusAsync_NestedFiles_ReturnsRepositoryRelativeSlashPaths` for NFR-1 — failing
- [x] Test `StatusTests.Status_ResearchDone_ReturnsSpecifiedData` for AC-17 (branch `feature/20261129-1415-csv-export`, compares serialized `data` with spec §6.4) — failing
- [x] Test `StatusTests.Status_WithoutGitUser_SucceedsAndLeavesFilesUnchanged` for AC-19 — failing
- [x] Implement `StatusStep`, `StatusData`, `StatusService`; add `InProcessWorkflow.StatusAsync`
- [x] XML documentation

Done when: all six tests pass, build and full test run green.

### Task #14 — Common preconditions of the four commands

Goal: invalid state, no current feature, and a repository without `config.json` fail the same way in all four
commands and write nothing (AC-14, AC-16, AC-23).
Depends on: #12, #13
Parallel with: #15
Status: done

Consumes: `InProcessWorkflow` (all four methods) — from #11, #12, #13; `FeatureFixtures` — from #11

Provides: —

Files: `IT/Workflow/WorkflowPreconditionTests.cs`

Verifies:
  AC-14 → acceptance   WorkflowPreconditionTests.WorkflowCommands_InvalidState_FailWithFeatureInvalidAndWriteNothing
  AC-16 → acceptance   WorkflowPreconditionTests.WorkflowCommands_NoCurrentFeature_FailWithNoCurrentFeatureAndStalePointerWarning
  AC-23 → acceptance   WorkflowPreconditionTests.WorkflowCommands_NotInitialized_FailWithNotInitialized

Todos:
- [x] Test `WorkflowPreconditionTests.WorkflowCommands_InvalidState_FailWithFeatureInvalidAndWriteNothing` for AC-14 (three states × four commands) — failing
- [x] Test `WorkflowPreconditionTests.WorkflowCommands_NoCurrentFeature_FailWithNoCurrentFeatureAndStalePointerWarning` for AC-16 — failing
- [x] Test `WorkflowPreconditionTests.WorkflowCommands_NotInitialized_FailWithNotInitialized` for AC-23 — failing
- [x] Fix whatever the tests reveal (no new production files expected)

Done when: all three tests pass, build and full test run green.

### Task #15 — CLI commands and JSON contract

Goal: the four commands exist in the CLI, parse their arguments, and keep the envelope and exit-code contract
(IF-1, FR-4, AC-3, AC-21, NFR-6).
Depends on: #10, #13
Parallel with: #14
Status: done

Consumes: `WorkflowService`, `PhaseEnterRequest`, `StepDoneRequest`, `WorkflowStateData` — from #9, #10;
`StatusService`, `StatusData` — from #13; `ShadeKitExitCodes.For`, `IJsonOutput`, `IAnsiConsole`, `UsageErrorBoundary`,
`EnvelopeTextRenderer` (existing)

Provides:
- `[assembly: CliCommandGroup(["step"], "Records completed workflow steps of the current feature.")]`,
  `[assembly: CliCommandGroup(["plan"], "Records the approval of the development plan of the current feature.")]`,
  `[assembly: CliCommandGroup(["phase"], "Moves the current feature into its next phase.")]`
- `[CliCommand(["step", "done"])] StepDoneCommand` with `StepDoneOptions` (`[OptionValue(0, IsRequired = true)] string Step`, `--json`);
  `[CliCommand(["plan", "approve"])] PlanApproveCommand` with `PlanApproveOptions` (`--json`);
  `[CliCommand(["phase", "enter"])] PhaseEnterCommand` with `PhaseEnterOptions` (`[OptionValue(0, IsRequired = true)] string Phase`, `--json`);
  `[CliCommand(["status"])] StatusCommand` with `StatusOptions` (`--json`); all options with
  `[Options(AllArgsMustMatch = true)]`; the step and phase values are passed to Core unchanged (validation in Core,
  NFR-6) — for #16, #17
- `internal static class WorkflowTextRenderer` with `Render(Envelope<WorkflowStateData> envelope, IAnsiConsole console)`
  and `Render(Envelope<StatusData> envelope, IAnsiConsole console)` (warnings and errors only in this task) — for #16

Files: `Cli/Step/StepCommandGroup.cs`, `Cli/Step/StepDoneCommand.cs`, `Cli/Step/StepDoneOptions.cs`,
`Cli/Plan/PlanCommandGroup.cs`, `Cli/Plan/PlanApproveCommand.cs`, `Cli/Plan/PlanApproveOptions.cs`,
`Cli/Phase/PhaseCommandGroup.cs`, `Cli/Phase/PhaseEnterCommand.cs`, `Cli/Phase/PhaseEnterOptions.cs`,
`Cli/Status/StatusCommand.cs`, `Cli/Status/StatusOptions.cs`, `Cli/ShadeKitApp.cs`, `Cli/Output/WorkflowTextRenderer.cs`,
`IT/Workflow/WorkflowCommandTests.cs`

Verifies:
  IF-1  → contract     WorkflowCommandTests.WorkflowCommands_SpecifiedArguments_AreAccepted
  FR-4  → contract     WorkflowCommandTests.WorkflowCommands_DomainOrUsageErrors_ExitWithOneOrTwo
  AC-3  → acceptance   WorkflowCommandTests.StepDoneAndPhaseEnter_InvalidOrMissingArgument_ExitWithUsageErrorEnvelope
  AC-21 → acceptance   WorkflowCommandTests.WorkflowCommands_JsonOrUnknownOption_WriteExactlyOneEnvelope
  NFR-6 → manual       Search `src/` for the step IDs and skill names as string literals: they occur only in `Core/Workflow/WorkflowDefinition.cs`; `Cli/` holds no rule, only parsing and rendering — reviewer

Todos:
- [x] Test `WorkflowCommandTests.WorkflowCommands_SpecifiedArguments_AreAccepted` for IF-1 (every form of spec §6.1 via `ShadeKitProcess`, also `--json` before the value) — failing
- [x] Test `WorkflowCommandTests.WorkflowCommands_DomainOrUsageErrors_ExitWithOneOrTwo` for FR-4 (`step-not-allowed` → 1; `phase enter new` → 2; success with warning → 0) — failing
- [x] Test `WorkflowCommandTests.StepDoneAndPhaseEnter_InvalidOrMissingArgument_ExitWithUsageErrorEnvelope` for AC-3 (`phase enter new`, `phase enter foo`, `step done foo`, `step done`) — failing
- [x] Test `WorkflowCommandTests.WorkflowCommands_JsonOrUnknownOption_WriteExactlyOneEnvelope` for AC-21 (four commands with `--json`; `--feature x` and `--foo` → exit 2 and `usage-error` envelope) — failing
- [x] Manual check NFR-6 noted for the review
- [x] Add the three command groups, the four commands, and their options; exit code via `ShadeKitExitCodes.For(envelope.Error)`
- [x] Register `WorkflowService` and `StatusService` in `ShadeKitApp.CreateHost()`
- [x] Add `WorkflowTextRenderer` with warnings and errors only (through `EnvelopeTextRenderer.RenderMessages`)
- [x] XML documentation

Done when: all four automated tests pass, build and full test run green.

### Task #16 — Text output

Goal: human-readable output of the four commands (FR-6, FR-54, FR-61, AC-22).
Depends on: #15
Parallel with: #17, #18
Status: done

Consumes: `WorkflowTextRenderer`, the four commands — from #15

Provides: `WorkflowTextRenderer` complete. Lines of the writing commands are taken from the first entry of
`data.history` (G-6): `step` → `Step <step> recorded for <id>.`; `approve-plan` → `Plan approved for <id>.`;
`enter` / `approve` → `Phase <to> entered for <id>.` `status` prints the feature as key-value lines (ID, title,
profile, phase, resolved by, plan approved), a table of the steps (phase, step, done), the next skills as `/<skill>`
with the recommended one marked, and the file list.

Files: `Cli/Output/WorkflowTextRenderer.cs`, `IT/Output/WorkflowTextRendererTests.cs`, `IT/Workflow/WorkflowCommandTests.cs`

Verifies:
  FR-6  → contract     WorkflowTextRendererTests.Render_WarningsAndError_PrintsThemLikeInit
  FR-54 → contract     WorkflowTextRendererTests.Render_StatusData_PrintsFieldsStepTableNextSkillsAndFiles
  FR-61 → contract     WorkflowTextRendererTests.Render_WorkflowStateData_PrintsOneLineNamingWhatWasRecorded
  AC-22 → acceptance   WorkflowCommandTests.StatusAndStepDone_WithoutJson_PrintStepTableAndRecordedLine

Todos:
- [x] Test `WorkflowTextRendererTests.Render_WarningsAndError_PrintsThemLikeInit` for FR-6 (Spectre `TestConsole`) — failing
- [x] Test `WorkflowTextRendererTests.Render_StatusData_PrintsFieldsStepTableNextSkillsAndFiles` for FR-54 (markup characters in titles escaped; `done` → no next skill) — failing
- [x] Test `WorkflowTextRendererTests.Render_WorkflowStateData_PrintsOneLineNamingWhatWasRecorded` for FR-61 (all four actions; the reset warning follows the line) — failing
- [x] Test `WorkflowCommandTests.StatusAndStepDone_WithoutJson_PrintStepTableAndRecordedLine` for AC-22 — failing
- [x] Implement the data rendering of `WorkflowTextRenderer`
- [x] XML documentation

Done when: all four tests pass, build and full test run green.

### Task #17 — Run guarantees

Goal: the four commands leave git state untouched and never wait for input; manual platform, network, timing, and
test-strategy checks (AC-25, NFR-1, NFR-2, NFR-3, NFR-5, NFR-8).
Depends on: #15
Parallel with: #16, #18
Status: partial — manual NFR-1 (Windows and Linux test run) and the NFR-2 network-off run are open for the developer; NFR-5 measured, NFR-8 mapping recorded in the implementation report

Consumes: the four commands — from #15; `GitStateSnapshot`, `ShadeKitProcess`, `FeatureFixtures` (existing / from #11)

Provides: —

Files: `IT/Workflow/WorkflowRunGuaranteeTests.cs`

Verifies:
  AC-25 → acceptance   WorkflowRunGuaranteeTests.WorkflowCommands_AnyRun_LeaveGitStateUnchangedExceptShadeKitFiles
  NFR-3 → automated    WorkflowRunGuaranteeTests.WorkflowCommands_StandardInputOpen_CompleteWithoutReading
  NFR-1 → manual       Run `dotnet test ShadeKitCore.slnx` on Windows and on Linux; record the result in the implementation report — developer
  NFR-2 → manual       With the network off, run `phase enter spec --json` and `status --json` in a test repository; both succeed. Review: the new services take only `IGitClient`, `IFileSystem`, `TimeProvider` — developer
  NFR-5 → manual       Time `status --json` and `step done research --json` once on a feature with 20 files; record the values (no target) — developer
  NFR-8 → manual       Review the new tests against NFR-8: every precondition, the FR-26 reset, the `next` table, the valid-state check, and field preservation have unit tests; git user set/unset and branch resolution have integration tests; exit codes and usage errors have `ShadeKitProcess` tests — reviewer

Todos:
- [x] Test `WorkflowRunGuaranteeTests.WorkflowCommands_AnyRun_LeaveGitStateUnchangedExceptShadeKitFiles` for AC-25 (each command, success and failure; no new branch or commit; `git status --porcelain` lists only `.shadekit/`) — failing
- [x] Test `WorkflowRunGuaranteeTests.WorkflowCommands_StandardInputOpen_CompleteWithoutReading` for NFR-3 — failing
- [x] Manual checks NFR-1, NFR-2, NFR-5 noted for the developer
- [x] Manual check NFR-8 noted for the review
- [x] Fix whatever the tests reveal (no new production files expected)

Done when: both automated tests pass, the manual checks are recorded, build and full test run green.

### Task #18 — Documentation

Goal: README and concept match the spec; the skills stay unchanged (FR-70, FR-71, FR-72, AC-24).
Depends on: #15
Parallel with: #16, #17
Status: done

Consumes: the final command forms — from #15

Provides: —

Files: `README.md`, `docs/shade-kit-initial-concept.md`

Verifies:
  FR-70 → manual   README Roadmap rows `status` and `step done` / `plan approve` / `phase enter` are Available; a section in the style of `shade-kit feature` lists the four commands (spec §6.1), the new codes, and the `next` rule — reviewer
  FR-71 → manual   Concept §3.1 (`status` without `--feature`; command names and behaviour Decided; "Who is always the git user" with `by` `null` and warning), §4.4 (precondition of `plan approve`, artifact checks, reset by a new plan; repeat recording Decided), §6.6 (history entry shape Decided, including `reset-plan-approval` and `by` `null`), status line — reviewer
  FR-72 → manual   `git diff --stat -- skills/` is empty — reviewer
  AC-24 → manual   Walk README Roadmap and concept §3.1, §4.4, §6.6 against spec §4 and §6, item by item — reviewer

Todos:
- [x] Manual check FR-70 noted for the review
- [x] Manual check FR-71 noted for the review
- [x] Manual check FR-72 noted for the review
- [x] Manual check AC-24 noted for the review
- [x] Update README.md (Roadmap, new section for the workflow commands)
- [x] Update `docs/shade-kit-initial-concept.md` (§3.1, §4.4, §6.6; status line "updated 2026-12-02 for the spec `docs/specs/cli-phase-commands.md`")

Done when: the four manual checks are done and recorded, build and full test run green.

## 7. Traceability Matrix

| ID | Kind | Task | Test type | Test name / manual step | Automated |
|---|---|---|---|---|---|
| AC-1 | behaviour | #11 | acceptance | PhaseEnterTests.EnterSpec_FromNewWithGitUser_SetsPhaseAndAppendsEnterEntry | yes |
| AC-2 | behaviour | #11 | acceptance | PhaseEnterTests.Enter_NotNextPhase_FailsWithPhaseTransitionInvalidAndLeavesFileUnchanged | yes |
| AC-3 | behaviour | #15 | acceptance | WorkflowCommandTests.StepDoneAndPhaseEnter_InvalidOrMissingArgument_ExitWithUsageErrorEnvelope | yes |
| AC-4 | behaviour | #12 | acceptance | StepDoneTests.StepDone_StepNotOfPhaseOrProfile_FailsWithStepNotAllowed | yes |
| AC-5 | behaviour | #12 | acceptance | StepDoneTests.StepDoneResearch_MissingEmptyOrPresentArtifact_FailsOrRecordsStep | yes |
| AC-6 | behaviour | #12 | acceptance | StepDoneTests.StepDoneRefine_Again_KeepsStepsAndAppendsSecondEntry | yes |
| AC-7 | behaviour | #11 | acceptance | PhaseEnterTests.EnterImplement_WithAndWithoutCreateSpec_FailsOrAppendsApproveEntry | yes |
| AC-8 | behaviour | #12 | acceptance | PlanApproveTests.PlanApprove_EachPrecondition_FailsWithCodeOrApprovesAgain | yes |
| AC-9 | behaviour | #12 | acceptance | StepDoneTests.StepDoneImplementDevPlan_PlanNotApproved_FailsEvenWithVerification | yes |
| AC-10 | behaviour | #12 | acceptance | StepDoneTests.StepDoneCreateDevPlan_AfterApprovalAndImplementation_ResetsAndBlocksDone | yes |
| AC-11 | behaviour | #12 | acceptance | StepDoneTests.StepDoneCreateDevPlan_FirstTime_AppendsOnlyStepEntryWithoutWarning | yes |
| AC-12 | behaviour | #11 | acceptance | PhaseEnterTests.EnterDone_ImplementDevPlanDone_SetsDoneAndAppendsApproveEntry | yes |
| AC-13 | behaviour | #11 | acceptance | PhaseEnterTests.EnterSpec_UserEmailMissing_WritesByNullAndWarnsGitUserMissing | yes |
| AC-14 | behaviour | #14 | acceptance | WorkflowPreconditionTests.WorkflowCommands_InvalidState_FailWithFeatureInvalidAndWriteNothing | yes |
| AC-15 | behaviour | #11 | acceptance | PhaseEnterTests.EnterSpec_UnknownField_KeepsFieldPositionAndFileFormat | yes |
| AC-16 | behaviour | #14 | acceptance | WorkflowPreconditionTests.WorkflowCommands_NoCurrentFeature_FailWithNoCurrentFeatureAndStalePointerWarning | yes |
| AC-17 | behaviour | #13 | acceptance | StatusTests.Status_ResearchDone_ReturnsSpecifiedData | yes |
| AC-18 | rule | #6 | unit | NextSkillsTests.For_EachTableRowAndProfile_MatchesSpecifiedEntries | yes |
| AC-19 | behaviour | #13 | acceptance | StatusTests.Status_WithoutGitUser_SucceedsAndLeavesFilesUnchanged | yes |
| AC-20 | behaviour | #10 | acceptance | WorkflowServiceIoErrorTests.WritingCommands_FeatureJsonWriteFails_ReturnIoErrorNamingPath | yes |
| AC-21 | behaviour | #15 | acceptance | WorkflowCommandTests.WorkflowCommands_JsonOrUnknownOption_WriteExactlyOneEnvelope | yes |
| AC-22 | behaviour | #16 | acceptance | WorkflowCommandTests.StatusAndStepDone_WithoutJson_PrintStepTableAndRecordedLine | yes |
| AC-23 | behaviour | #14 | acceptance | WorkflowPreconditionTests.WorkflowCommands_NotInitialized_FailWithNotInitialized | yes |
| AC-24 | behaviour | #18 | manual | Walk README Roadmap and concept §3.1, §4.4, §6.6 against spec §4, §6 — reviewer | no |
| AC-25 | behaviour | #17 | acceptance | WorkflowRunGuaranteeTests.WorkflowCommands_AnyRun_LeaveGitStateUnchangedExceptShadeKitFiles | yes |
| FR-1 | rule | #8 | unit | WorkflowContextLoaderTests.LoadAsync_RepositoryCheckFails_ReturnsLocatorError | yes |
| FR-2 | rule | #8 | unit | WorkflowContextLoaderTests.LoadAsync_ShadeKitFolderOrConfigMissing_ReturnsNotInitialized | yes |
| FR-3 | rule | #8 | unit | WorkflowContextLoaderTests.LoadAsync_NoCurrentFeature_FailsWithNoCurrentFeatureAndPassesPointerWarning | yes |
| FR-4 | contract | #15 | contract | WorkflowCommandTests.WorkflowCommands_DomainOrUsageErrors_ExitWithOneOrTwo | yes |
| FR-5 | rule | #2 | unit | FeatureStateReaderTests.Read_InvalidStateField_ReturnsFeatureInvalidNamingFirstBrokenField | yes |
| FR-5 | rule | #8 | unit | WorkflowContextLoaderTests.LoadAsync_InvalidState_FailsWithFeatureInvalid | yes |
| FR-6 | contract | #16 | contract | WorkflowTextRendererTests.Render_WarningsAndError_PrintsThemLikeInit | yes |
| FR-10 | rule | #7 | unit | FeatureStateUpdateTests.Apply_NewState_ChangesOnlyStateFieldsAndKeepsOthersInOrder | yes |
| FR-11 | rule | #7 | unit | FeatureStoreTests.Replace_WriteFails_ThrowsFileOperationExceptionNamingPath | yes |
| FR-11 | rule | #8 | unit | WorkflowFailuresTests.MapAsync_FileOperationOrGitNotFound_ReturnsIoErrorOrGitNotFound | yes |
| FR-12 | rule | #9 | unit | WorkflowServiceTests.EnterPhaseAsync_Success_WritesAtAsLocalTimeWithOffsetInWholeSeconds | yes |
| FR-12 | rule | #10 | unit | WorkflowServiceTests.StepDoneAsync_ResetsApproval_WritesBothEntriesWithSameAt | yes |
| FR-13 | rule | #9 | unit | WorkflowServiceTests.EnterPhaseAsync_GitUserIncomplete_WritesByNullAndWarnsGitUserMissing | yes |
| FR-14 | rule | #10 | unit | WorkflowServiceTests.WritingCommands_PreconditionFails_LeaveFilesUnchanged | yes |
| FR-20 | rule | #10 | unit | WorkflowServiceTests.StepDoneAsync_UnknownStep_FailsWithUsageErrorAfterRepositoryChecks | yes |
| FR-21 | rule | #1 | unit | WorkflowDefinitionTests.StepsOf_Profile_ReturnsStepsWithPhaseInProfileOrder | yes |
| FR-21 | rule | #4 | unit | StepDoneRulesTests.StepDone_StepNotInCurrentPhaseOfProfile_FailsWithStepNotAllowed | yes |
| FR-22 | rule | #4 | unit | StepDoneRulesTests.StepDone_ImplementDevPlanWithoutApproval_FailsWithPlanNotApproved | yes |
| FR-23 | rule | #1 | unit | WorkflowDefinitionTests.ArtifactOf_Step_ReturnsSpecifiedFileNameOrNull | yes |
| FR-23 | rule | #4 | unit | StepDoneRulesTests.StepDone_ArtifactNotPresent_FailsWithArtifactMissingNamingPath | yes |
| FR-23 | rule | #7 | unit | RepositoryFilesTests.GetFileLength_FileEmptyFileDirectoryOrMissing_ReturnsLengthOrNull | yes |
| FR-24 | rule | #4 | unit | StepDoneRulesTests.StepDone_SeveralChecksFail_ReportsFirstInSpecifiedOrder | yes |
| FR-25 | rule | #4 | unit | StepDoneRulesTests.StepDone_Allowed_AddsStepOnceAndAppendsStepEntry | yes |
| FR-26 | rule | #4 | unit | StepDoneRulesTests.StepDone_CreateDevPlanAfterApprovalOrImplementation_ResetsApprovalWithWarning | yes |
| FR-30 | rule | #5 | unit | ApprovePlanRulesTests.ApprovePlan_PhaseNotImplement_FailsWithWrongPhase | yes |
| FR-31 | rule | #5 | unit | ApprovePlanRulesTests.ApprovePlan_CreateDevPlanNotDone_FailsWithStepRequired | yes |
| FR-32 | rule | #5 | unit | ApprovePlanRulesTests.ApprovePlan_PlanFileNotPresent_FailsWithArtifactMissing | yes |
| FR-33 | rule | #5 | unit | ApprovePlanRulesTests.ApprovePlan_SeveralChecksFail_ReportsFirstInSpecifiedOrder | yes |
| FR-34 | rule | #5 | unit | ApprovePlanRulesTests.ApprovePlan_Allowed_SetsApprovedAndAppendsApprovePlanEntry | yes |
| FR-40 | rule | #9 | unit | WorkflowServiceTests.EnterPhaseAsync_PhaseNotEnterable_FailsWithUsageErrorAfterRepositoryChecks | yes |
| FR-41 | rule | #1 | unit | WorkflowDefinitionTests.NextPhase_Phase_ReturnsFollowingPhaseOrNull | yes |
| FR-41 | rule | #3 | unit | EnterPhaseRulesTests.EnterPhase_NotNextPhase_FailsWithPhaseTransitionInvalidNamingCurrentPhase | yes |
| FR-42 | rule | #3 | unit | EnterPhaseRulesTests.EnterPhase_RequiredStepMissing_FailsWithStepRequiredNamingStep | yes |
| FR-43 | rule | #3 | unit | EnterPhaseRulesTests.EnterPhase_SpecFromNew_SucceedsWithoutFurtherChecks | yes |
| FR-44 | rule | #3 | unit | EnterPhaseRulesTests.EnterPhase_Allowed_SetsPhaseAndAddsEnterOrApproveEntry | yes |
| FR-50 | rule | #13 | unit | StatusServiceTests.GetStatusAsync_AnyState_WritesNothingAndDoesNotReadGitUser | yes |
| FR-51 | contract | #13 | unit | StatusServiceTests.GetStatusAsync_ValidFeature_ReturnsFeatureStepsNextAndSortedFiles | yes |
| FR-52 | rule | #6 | unit | NextSkillsTests.For_AnyState_FirstMatchingRowWinsWithOneRecommendationAndUniqueSkills | yes |
| FR-53 | rule | #1 | unit | WorkflowDefinitionTests.SkillOf_Step_ReturnsSpecifiedSkill | yes |
| FR-54 | contract | #16 | contract | WorkflowTextRendererTests.Render_StatusData_PrintsFieldsStepTableNextSkillsAndFiles | yes |
| FR-60 | contract | #9 | unit | WorkflowServiceTests.EnterPhaseAsync_Success_ReturnsNewStateAndOnlyThisCallsEntries | yes |
| FR-61 | contract | #16 | contract | WorkflowTextRendererTests.Render_WorkflowStateData_PrintsOneLineNamingWhatWasRecorded | yes |
| FR-70 | quality (docs) | #18 | manual | README Roadmap rows Available; section with the four commands, codes, `next` rule — reviewer | no |
| FR-71 | quality (docs) | #18 | manual | Concept §3.1, §4.4, §6.6, status line match the spec — reviewer | no |
| FR-72 | quality (docs) | #18 | manual | `git diff --stat -- skills/` is empty — reviewer | no |
| IF-1 | contract | #15 | contract | WorkflowCommandTests.WorkflowCommands_SpecifiedArguments_AreAccepted | yes |
| IF-2 | contract | #3 | contract | HistoryEntryTests.ToJson_EachAction_MatchesSpecifiedShape | yes |
| IF-3 | contract | #9 | contract | WorkflowDataJsonTests.Serialize_WorkflowStateData_MatchesSpecifiedShape | yes |
| IF-4 | contract | #13 | contract | WorkflowDataJsonTests.Serialize_StatusData_MatchesSpecifiedShape | yes |
| IF-5 | contract | #1 | contract | ShadeKitCodesTests.Codes_PhaseCodeTable_MatchSpecifiedValues | yes |
| NFR-1 | quality | #13 | automated | StatusServiceTests.GetStatusAsync_NestedFiles_ReturnsRepositoryRelativeSlashPaths | yes |
| NFR-1 | quality | #17 | manual | `dotnet test ShadeKitCore.slnx` on Windows and Linux, result in the implementation report — developer | no |
| NFR-2 | quality | #17 | manual | Network off: `phase enter spec --json`, `status --json` succeed; services take only `IGitClient`, `IFileSystem`, `TimeProvider` — developer | no |
| NFR-3 | quality | #17 | automated | WorkflowRunGuaranteeTests.WorkflowCommands_StandardInputOpen_CompleteWithoutReading | yes |
| NFR-4 | quality | #7 | automated | FeatureStoreTests.Replace_Content_WritesUtf8WithoutBomTwoSpaceIndentAndTrailingNewline | yes |
| NFR-5 | quality | #17 | manual | Time `status --json` and `step done research --json` once (20 files); record, no target — developer | no |
| NFR-6 | quality | #15 | manual | Step IDs and skill names as literals only in `Core/Workflow/WorkflowDefinition.cs`; `Cli/` holds no rule — reviewer | no |
| NFR-7 | quality | #7 | automated | RepositoryFilesTests.GetFileLength_LinkOutsideRoot_ThrowsFileOperationException | yes |
| NFR-8 | quality | #17 | manual | Review new tests against the NFR-8 list — reviewer | no |

## 8. Clarification Log

| ID | Question | Decision | Rationale | Origin |
|---|---|---|---|---|
| C-scope | One plan or several? | One plan with 18 tasks | The rule table, valid-state check, and writer are shared by all four commands; a cut would only move interfaces between plans | proposal |
| C-1 | FR-52 row "implement-dev-plan done" lists `shade-kit-implement, shade-kit-plan`, but alternatives are "listed in profile order" (G-1). Which wins? | Profile order: `shade-kit-plan`, then `shade-kit-implement` | One rule for every row; the table row is a typo | proposal |
| C-2 | Where does the argument check of FR-20 / FR-40 run relative to FR-1–FR-5? (G-2) | After FR-1 and FR-2 (repository located and initialised), before FR-3 and FR-5 | Same as `feature show <id>` (`Core/Features/FeatureShowService.cs:56`–`:71`) | user's choice (alternative) |

## 9. Open Questions

n/a — every blocking gap was answered (C-scope, C-1, C-2).

## 10. Spec Feedback

- IDs assigned by the plan:
  - `IF-1` → command forms, spec §6.1
  - `IF-2` → `history` entries, spec §6.3
  - `IF-3` → envelope `data` of the writing commands, spec §6.4 first example
  - `IF-4` → envelope `data` of `status`, spec §6.4 second example
  - `IF-5` → new codes, spec §6.5
- C-1 → FR-52 table, row "`implement`, `implement-dev-plan` done": alternatives `shade-kit-plan`, `shade-kit-implement`.
- C-2 → FR-14 / FR-20 / FR-40: "The argument check runs after FR-1 and FR-2 and before FR-3 and FR-5", so
  `step done foo` without a current feature is a usage error (exit 2).
- G-3 (note) → FR-52: the rows are checked from top to bottom and the first matching row wins.
- G-4 (note) → the order of warnings in one envelope: resolution warnings (`pointer-invalid`, `stale-pointer`), then
  `git-user-missing`, then `plan-approval-reset`.
- G-5 (note) → FR-5: with several broken fields, the first in the order `profile`, `phase`, `completedSteps`,
  `planApproved`, `history` is named.
- G-6 (note) → FR-61: the lines of `plan approve` and `phase enter` are `Plan approved for <id>.` and
  `Phase <phase> entered for <id>.`
- G-7 (note) → AC-25 names P7 but no FR; it is traced to the Non-Goal "No git side effects (P7)".
- G-8 (note) → NFR-5 has no target and NFR-1 (platforms) cannot be automated on one machine; both are planned as
  manual checks (#17). NFR-2 is planned as a manual check as well.
- G-9 (note, happy-path-only) → FR-6, FR-54, FR-61: AC-22 shows only the success path; text output of errors and
  warnings is covered by the FR-6 test, not by an AC.
- G-10 (note) → FR-23 "regular file": a symbolic link to a file inside the repository counts by its target's size;
  a link that leads outside the root fails with `io-error` (link guard, NFR-7); a directory is not present.
- G-11 (note) → FR-72 departs from the CLAUDE.md rule "When one is implemented, update the CLI calls tables of all
  skills that use it". The spec states this itself; the plan follows the spec.
- G-12 (note) → FR-52: the `kind` of an alternative is not stated; the plan uses `step` with its step ID.
- The spec still carries a "Review Notes" section, including "Please confirm or rename" for `wrong-phase` (FR-30). The
  plan treats `wrong-phase` as decided by the spec's approval; the section can be removed from the spec.

## 11. Change Log

Frozen on 2026-12-03 (approval). Test names and interfaces above are fixed; changes during
implementation are recorded here, not applied silently.

| Date | Task | Change | Reason | Origin |
|---|---|---|---|---|
| 2026-12-03 | #1 | `WorkflowDefinition.NextPhase`, `ArtifactOf`, `SkillOf` also throw `ArgumentException` for an unknown or `null` input (the plan named it only for `StepsOf`); nine extra implementation-detail tests without requirement traits | `null` would read as "done" / "no artifact" and `SkillOf` is non-nullable; callers validate with `IsPhase` / `IsStepId` first; no spec ID changes | implement-dev-plan |
| 2026-12-03 | #3 | `FeatureDocument.ToWholeSeconds` (`Core/Features/FeatureDocument.cs`, not in Files) changed from `private` to `internal` with XML docs; `HistoryEntry.ToJson` reuses it for `at`. Nine extra implementation-detail tests without requirement traits | One rule for cutting `createdAt` and `at` to whole seconds (FR-12), no duplicate; no spec ID changes | implement-dev-plan |
| 2026-12-03 | #8 | `WorkflowFailures.MapAsync<TData>` carries the constraint `where TData : class` | `Envelope<TData>` requires `TData : class`; without it the method does not compile | implement-dev-plan |
| 2026-12-03 | #15 | Assembly-level `[SuppressMessage("Naming", "CA1716", Scope = "namespace", Target = "~N:CreativeCoders.ShadeKit.Cli.Step")]` in `Cli/Step/StepCommandGroup.cs`, with a justification | CA1716 fails the build because `Step` is a Visual Basic keyword; the namespace follows the planned folder `Cli/Step/` and the command group `step`; the CLI is an executable that no other language consumes (reason recorded per Global Constraint 2) | implement-dev-plan |
| 2026-12-03 | #16 | `WorkflowTextRenderer` holds private constants for the history `action` values `enter`, `approve`, `step`, `approve-plan` (duplicates of the internal `HistoryEntry.Action…` constants); status marks the recommended skill as `/<skill> (recommended)` and prints `Next skills: none` for an empty `next` | `HistoryEntry` is internal to Core and InternalsVisibleTo covers only Core.UnitTests; action values are JSON contract values (§6.3), not step IDs or skill names, so NFR-6 is unaffected; FR-54 leaves the marking wording open | implement-dev-plan |
| 2026-12-03 | #4 | Three extra test methods with requirement traits: `StepDoneRulesTests.StepDone_RefineWithoutArtifact_SucceedsWithoutAskingPredicate` (FR-23) and `StepDone_CreateDevPlanFirstRecord_AppendsOnlyStepEntryWithoutWarning` (FR-26) take the `refine` case and the "first record" case out of the planned FR-23 and FR-26 tests; `StepDone_RepeatedStepArtifactNotPresent_FailsWithArtifactMissing` (FR-23) is new; four implementation-detail tests without traits | One scenario per test method; no spec ID changes; review F-1 | implement-dev-plan |
| 2026-12-03 | #4–#16 | Extra implementation-detail tests without requirement traits: #4 4, #5 3, #7 7, #8 9, #9 6, #10 4, #13 5, #16 1; extra theory rows in the planned tests of #15 and #17 | Guard clauses, error paths, and edge cases from the dotnet-tester gap analysis; no spec ID changes; review F-2 | implement-dev-plan |
| 2026-12-03 | #10 | `WorkflowServiceTests.StepDoneAsync_ResetsApproval_WritesBothEntriesWithSameAt` (FR-12) uses an advancing `FakeTimeProvider` (`AutoAdvanceAmount = 1s`) | A frozen clock could not catch two separate clock readings; review F-3 (R-1) | implement-dev-plan |
| 2026-12-03 | #10 | Three implementation-detail tests in `WorkflowServiceTests`: `StepDoneAsync_ArtifactLinkLeadsOutsideRoot_FailsWithIoErrorAndWritesNothing`, `StepDoneAsync_GitMissingWhileReadingUser_FailsWithGitNotFoundAndWritesNothing`, `ApprovePlanAsync_GitMissingWhileReadingUser_FailsWithGitNotFoundAndWritesNothing` | Service-level coverage of the io-error and git-not-found paths; review F-4 (R-2) | implement-dev-plan |
| 2026-12-03 | #9 | The `git-user-missing` warning of the writing commands no longer contains the absolute repository root ("The git user of the repository is incomplete, …"); the FR-13 test asserts the exact text and that the root is absent | NFR-1: paths in the envelope are repository-relative; `feature new` unchanged; review F-5 (R-3) | implement-dev-plan |
| 2026-12-03 | — | `CLAUDE.md` (not in File Structure): lines 7–12 and 84–87 now list the implemented commands and state that the skills' CLI calls tables stay unchanged until the skills get their own spec (FR-72) | CLAUDE.md contradicted the code; review F-6 (R-4), user decision D-5 | implement-dev-plan |
