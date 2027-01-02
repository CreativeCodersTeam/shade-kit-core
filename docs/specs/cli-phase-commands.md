# CLI commands `step done`, `plan approve`, `phase enter`, and `status` — record and show the workflow state

## 1. Summary

These four commands move a feature through **New → Spec → Implement → Done** and show where it stands. `step done`
records a completed step, `plan approve` records the human's approval of the dev plan, and `phase enter` moves the
feature into the next phase, recording the approval where the transition needs one. `status` is read-only: it shows
the phase, the steps of the profile, the files of the feature, and the skills the human can call next. All four work
on the current feature only. The step skills depend on these commands. Without them every feature stays in phase
`new`.

## 2. Goals / Non-Goals

**Goals**

- The step skills can record steps, the plan approval, and phase transitions with one `--json` call each (P2).
- The CLI enforces the preconditions of concept §4.4, plus the precondition of `plan approve` and the artifact checks
  of this spec, and refuses everything else without changing anything.
- Every state change leaves a `history` entry with time and git user. A re-planned feature needs a new plan approval
  and a new implementation before it can be done.
- `status` answers "where does the current feature stand and which skill do I call next?" for humans and skills.
- README Roadmap and concept reflect the decisions made here.

**Non-Goals**

- No `--feature <id>` option on any of the four commands, including `status` (decision Q-1). Another feature is
  selected with `feature set` or by its branch.
- No `version`, `install`, `update`, or `feature drop` (decision I-1).
- No reopen and no way back to an earlier phase (P4).
- No check of the DoR or DoD checklists by the CLI (decision I-4). The gates stay with the skills (concept §4.3).
- No check of artifact content beyond "exists and is larger than 0 bytes" (decisions Q-23, Q-25).
- No atomic write and no locking of `feature.json` (decision Q-16).
- No changes to the skills in `skills/` (decision Q-2).
- No git side effects (P7).

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`):
  - §3.1 lists `status [--feature <id>]` (Proposed), `step done <step>` and `plan approve` (command names Proposed),
    and `phase enter <spec|implement|done>` (name Decided, behaviour Proposed).
  - §4.1/§4.2 define the phases and the steps per profile.
  - §4.3 defines approvals and gates.
  - §4.4 defines the preconditions the CLI enforces. The CLI does not enforce the order of steps inside a phase
    (Decided).
  - §6.6 shows the extended `feature.json` with an example `history` (shape Proposed).
- **Code base (FACT, verified 2026-12-02):**
  - `feature new|list|current|show|set` are implemented (`src/CreativeCoders.ShadeKit.Cli/Feature/`).
  - `FeatureDocument` already has `Phase`, `CompletedSteps`, `PlanApproved`, and `History` (`IReadOnlyList<JsonElement>`).
    `feature new` writes them as `new`, `[]`, `false`, `[]`.
  - `FeatureStore` can list, find, and create features, but has no method that updates an existing `feature.json`.
    `RepositoryFiles.WriteAllBytes` replaces a file's content.
  - `StoredFeature.Content` holds the complete `feature.json` as a `JsonObject`, including unknown fields.
  - The validity check (`FeatureStore`) covers only `schemaVersion`, `id`, `title`, `profile`, `phase`, and
    `createdAt`. It does not check the values of `profile` and `phase`, nor `completedSteps`, `planApproved`, or
    `history`.
  - `CurrentFeatureResolver` resolves the current feature (branch, then pointer). `IGitClient` returns a `GitUser`
    whose `Name` and `Email` are `null` when not set.
  - `FeatureShowService` already builds the recursive, sorted file list of a feature folder (cli-feature-commands
    FR-44).
  - The skills call `shade-kit step done <step> --json`, `plan approve --json`, `phase enter <phase> --json`, and
    `status --json` without a feature ID. `shade-kit-plan` (A.4) and `shade-kit-done` (step 5) have the TODO "how the
    approval is passed to the CLI".
  - The managed section that `init` writes says: "Run `shade-kit status` to see where the current feature stands and
    which skill to call next." (`AgentFiles/ManagedSection.cs`).
- **Terms**
  - *Step IDs*: `research`, `refine`, `diagnose-bug`, `create-spec`, `create-dev-plan`, `implement-dev-plan`.
  - *Steps of a profile*, in this order:

    | Phase | `feature` | `bugfix` |
    |---|---|---|
    | `spec` | `research`, `refine`, `create-spec` | `diagnose-bug`, `create-spec` |
    | `implement` | `create-dev-plan`, `implement-dev-plan` | `create-dev-plan`, `implement-dev-plan` |

    Phases `new` and `done` have no steps.
  - *Artifact of a step* (decision Q-22): `research` → `research.md`, `diagnose-bug` → `diagnosis.md`,
    `create-spec` → `spec.md`, `create-dev-plan` → `plan.md`, `implement-dev-plan` → `verification.md`, each in the
    feature folder. `refine` has no artifact of its own.
  - *Present artifact* (decisions Q-23, Q-25, P-7): a regular file at that path whose size is larger than 0 bytes. A
    symbolic link to a file inside the repository counts by the size of its target. A link that leads outside the
    repository root fails with `io-error` (link guard, NFR-7). A directory is not present.
  - *Next phase*: `new` → `spec` → `implement` → `done`.
  - *Current feature*: as resolved by cli-feature-commands FR-30.

## 4. Functional Requirements

### 4.1 Common to all four commands

- **FR-1** Every command runs in the git repository of the current directory and fails with `not-a-git-repo`,
  `bare-repo`, `inside-git-dir`, or `git-not-found` like `init` does.
- **FR-2** Every command fails with `not-initialized` when `.shadekit/` or `.shadekit/config.json` does not exist.
  None of the four commands parses `config.json` (as cli-feature-commands R-3).
- **FR-3** Every command works on the current feature (cli-feature-commands FR-30, FR-31). There is no option to
  name another feature (decision Q-1). Without a current feature the command fails with `no-current-feature`
  (decision Q-12). The resolution warnings `pointer-invalid` and `stale-pointer` are passed on.
- **FR-4** Every command takes `--json`, writes exactly one envelope to stdout with `--json`, and ends with exit code
  `0` (also with warnings), `1` (domain or IO error), or `2` (usage error). Unknown options and arguments are usage
  errors (`[Options(AllArgsMustMatch = true)]`).
- **FR-5** The current feature must be a *valid state* (decision Q-14), otherwise the command fails with
  `feature-invalid` naming the field and changes nothing. A valid state means, in addition to a valid feature
  (cli-feature-commands §3):
  - `profile` is `feature` or `bugfix`;
  - `phase` is `new`, `spec`, `implement`, or `done`;
  - `completedSteps` is an array of strings, each one a step ID of the feature's profile;
  - `planApproved` is a boolean;
  - `history` is an array (its entries are not checked).

  The fields are checked in the order listed. With several broken fields, the first one is named (decision P-5). The
  message is `The feature '<id>' is not in a valid state: the field '<field>' <reason>.`
- **FR-6** Without `--json`, every command prints its result with Spectre.Console in the style of `init` (decision
  Q-18). Warnings and errors are printed like in `init`.
- **FR-7** The checks run in this order: FR-1 and FR-2 (repository located and initialised), then the argument check
  of FR-20 / FR-40, then FR-3 (current feature), then FR-5 (valid state), then the preconditions of the command
  (decision P-2). So `step done foo` without a current feature is a `usage-error` (exit 2), and `phase enter new`
  outside a git repository fails with the repository error.
- **FR-8** The warnings of one envelope are ordered: first the resolution warnings (`pointer-invalid`,
  `stale-pointer`), then `git-user-missing`, then `plan-approval-reset` (decision P-4). The resolution warnings are
  also passed on next to an error.

### 4.2 Writing `feature.json`

- **FR-10** The writing commands (`step done`, `plan approve`, `phase enter`) change only `phase`, `completedSteps`,
  `planApproved`, and `history`. All other fields, including unknown ones, keep their values and their order
  (decision Q-15). The file is written as UTF-8 without BOM, indented with 2 spaces, ending with a newline.
- **FR-11** The file is overwritten in place (decision Q-16). An IO error while reading or writing fails with
  `io-error` naming the path. There is no locking; parallel calls are not protected. Accepted risk: an IO error during
  the write can leave a truncated `feature.json`. The feature is then invalid (FR-5) until it is restored by hand, for
  example with git.
- **FR-12** Every successful writing call appends one or more `history` entries (§6.3). All entries of one call carry
  the same `at`: the local time with its offset, cut to whole seconds, in ISO 8601.
- **FR-13** `by` is `{ "name": <user.name>, "email": <user.email> }` from git. When `user.name` or `user.email` is
  not set, `by` is `null`, the command still succeeds, and it adds the warning `git-user-missing` (decisions Q-17,
  Q-26). An empty configured value counts as not set. The warning message names no absolute path (NFR-1, decision
  P-10).
- **FR-14** All checks (FR-1 to FR-5, and the preconditions of the command) run before the write. A refused call
  changes nothing.

### 4.3 `step done <step>`

- **FR-20** `<step>` is required and must be one of the six step IDs (ordinal, so `Research` is not one); otherwise
  the call is a `usage-error` (exit 2) (decision Q-7). The check runs at the position given by FR-7.
- **FR-21** The step must be a step of the current phase in the feature's profile (concept §4.4); otherwise
  `step-not-allowed`. This refuses every step in phases `new` and `done`, and `refine` / `research` in `bugfix`,
  `diagnose-bug` in `feature`.
- **FR-22** `step done implement-dev-plan` needs `planApproved` `true`; otherwise `plan-not-approved` (concept §4.4).
- **FR-23** When the step has an artifact, the artifact must be present (§3); otherwise `artifact-missing` naming the
  path (decision Q-22).
- **FR-24** The order of the checks is FR-21, FR-22, FR-23. The first failing check is reported.
- **FR-25** On success the step ID is added to `completedSteps` if it is not in there yet (it keeps the position of
  its first completion), and a `step` entry is appended to `history`. A step that is recorded again gets a new
  `history` entry each time (decision Q-6).
- **FR-26** `step done create-dev-plan`, when `planApproved` is `true` or `implement-dev-plan` is in
  `completedSteps`, also sets `planApproved` to `false`, removes `implement-dev-plan` from `completedSteps`, appends a
  `reset-plan-approval` entry after the `step` entry, and adds the warning `plan-approval-reset` (decisions I-2,
  Q-20). The warning names what was reset.

### 4.4 `plan approve`

- **FR-30** `plan approve` needs phase `implement`; otherwise `wrong-phase` (decision P-0).
- **FR-31** `plan approve` needs `create-dev-plan` in `completedSteps`; otherwise `step-required` (decisions Q-4,
  Q-19).
- **FR-32** `plan approve` needs `plan.md` to be present (§3); otherwise `artifact-missing` (decision Q-19).
- **FR-33** The order of the checks is FR-30, FR-31, FR-32.
- **FR-34** On success `planApproved` becomes `true` and an `approve-plan` entry is appended. A plan that is already
  approved can be approved again; that appends another entry (decision Q-5b).

### 4.5 `phase enter <phase>`

- **FR-40** `<phase>` is required and must be `spec`, `implement`, or `done`; any other value, including `new`, is a
  `usage-error` (exit 2) (decision Q-21). The check runs at the position given by FR-7.
- **FR-41** `<phase>` must be the next phase of the current one; otherwise `phase-transition-invalid`, whose message
  names the current phase (decision Q-5a). This also refuses entering the current phase again and every call in
  phase `done`.
- **FR-42** `phase enter implement` needs `create-spec` in `completedSteps`; `phase enter done` needs
  `implement-dev-plan` in `completedSteps`. Otherwise `step-required` naming the step (concept §4.4).
  `phase enter implement` does not check `spec.md` itself: `create-spec` cannot be recorded without it (FR-23), so the
  check is indirect.
- **FR-43** `phase enter spec` needs nothing else.
- **FR-44** On success `phase` becomes `<phase>`. The `history` entry is `enter` for `spec` and `approve` for
  `implement` and `done` (§6.3): the call itself is the record of the human's approval (decision Q-3, P3).

### 4.6 `status`

- **FR-50** `status` changes nothing and does not need a git user.
- **FR-51** `status` returns (decision Q-9, Q-10, Q-24):
  - the feature (`id`, `title`, `profile`, `phase`) and how it was resolved (`resolvedBy`);
  - `planApproved`;
  - `steps`: every step of the feature's profile in profile order, each with `step`, `phase`, `skill`, and `done`;
  - `next`: the skills the human can call next (FR-52);
  - `files`: every file in the feature folder, recursive, relative to the repository root, sorted ordinal (as
    cli-feature-commands FR-44).
- **FR-52** `next` is built by this rule (decision Q-11). Every entry has `skill`, `kind` (`step`, `gate`, or
  `plan-approval`), `step` (the step ID for `kind` `step`, else `null`), and `recommended` (exactly one entry is
  `true`, none in phase `done`):

  | State | Recommended | Alternatives |
  |---|---|---|
  | `new` | first step of `spec` in profile order (`research` / `diagnose-bug`), `step` | none |
  | `spec`, a step of `spec` not done | first such step in profile order, `step` | the done steps of `spec` |
  | `spec`, all steps of `spec` done | `shade-kit-plan`, `gate` | the steps of `spec` |
  | `implement`, `create-dev-plan` not done | `shade-kit-plan`, `step` `create-dev-plan` | none |
  | `implement`, plan not approved | `shade-kit-plan`, `plan-approval` | none |
  | `implement`, approved, `implement-dev-plan` not done | `shade-kit-implement`, `step` | `shade-kit-plan` (`step` `create-dev-plan`) |
  | `implement`, `implement-dev-plan` done | `shade-kit-done`, `gate` | `shade-kit-plan`, `shade-kit-implement` |
  | `done` | none | none |

  The rows are checked from top to bottom, and the first matching row wins (decision P-3). So a feature in
  `implement` without `create-dev-plan` gets the `create-dev-plan` row even when `planApproved` is `true`.
  Alternatives are listed in profile order (decision P-1) and are always `kind` `step` with their step ID (decision
  P-8). A skill appears at most once in `next`. `next` has no entry for `phase enter`: in phase `new` it recommends
  the first Spec step skill, which runs `phase enter spec` itself (concept §4.3).
- **FR-53** The skill of a step: `research` → `shade-kit-research`, `refine` → `shade-kit-refine`, `diagnose-bug` →
  `shade-kit-diagnose-bug`, `create-spec` → `shade-kit-spec`, `create-dev-plan` → `shade-kit-plan`,
  `implement-dev-plan` → `shade-kit-implement`. Gates: `spec` → `implement` is `shade-kit-plan`, `implement` →
  `done` is `shade-kit-done`.
- **FR-54** Without `--json`, `status` prints the feature as key-value lines (ID, title, profile, phase, resolved by,
  plan approved), a table of the steps (phase, step, done), the next skills as `/<skill>` with the recommended one
  marked `(recommended)` (`Next skills: none` when `next` is empty), and the file list (decision P-9). Markup
  characters in values are escaped.

### 4.7 Output of the writing commands

- **FR-60** The `data` of `step done`, `plan approve`, and `phase enter` holds the new state and the entries written
  by this call: `id`, `phase`, `completedSteps`, `planApproved`, and `history` (only the new entries)
  (decision Q-27).
- **FR-61** Without `--json`, the writing commands print one line naming what was recorded, followed by the warnings
  (decision P-6). The line follows from the first `history` entry of the call: `step` → `Step <step> recorded for
  <id>.`, `approve-plan` → `Plan approved for <id>.`, `enter` / `approve` → `Phase <phase> entered for <id>.`

### 4.8 Documentation

- **FR-70** README.md: the Roadmap rows `status` and `step done` / `plan approve` / `phase enter` become Available,
  and a section in the style of `shade-kit feature` describes the four commands.
- **FR-71** `docs/shade-kit-initial-concept.md` is updated to match this spec:
  - §3.1: `status` without `--feature`; the command names and the behaviour of the four commands become Decided.
  - §4.4: the precondition of `plan approve`, the artifact checks, and the reset by a new plan are added. That a step
    can be recorded again becomes Decided.
  - §6.6: the shape of the `history` entries becomes Decided, including `reset-plan-approval` and `by` `null`.
  - §3.1 "Who is always the git user": when it is not set, `by` is `null` with a warning.
- **FR-72** The skills in `skills/` are not changed (decision Q-2). This deliberately departs from the CLAUDE.md rule
  "When one is implemented, update the CLI calls tables of all skills that use it". The calls they already use stay
  valid. The approval TODOs in `shade-kit-plan` and `shade-kit-done` are answered by FR-44 and stay to be written into
  the skills with their own spec (resolved by the specs `skill-plan` and `skill-done`).

## 5. Non-Functional Requirements

As in cli-feature-commands §5 (decision Q-18):

- **NFR-1** Platforms: macOS, Linux, Windows. Paths in output and envelope are relative to the repository root and
  use `/`.
- **NFR-2** Network: none.
- **NFR-3** No command asks questions or waits for input.
- **NFR-4** `feature.json` is written as in FR-10.
- **NFR-5** Performance: no target, best effort.
- **NFR-6** Architecture: the logic lives in `CreativeCoders.ShadeKit.Core`; the CLI parses arguments and renders
  text or JSON only. The step table, the transition rules, and the `next` rule live in one place in Core.
- **NFR-7** Security: writes stay inside the feature folder (`RepositoryLinkGuard`); the CLI reads artifacts only for
  their size and does not interpret them (P5).
- **NFR-8** Tests: unit tests with `MockFileSystem` and FakeItEasy for every precondition, the reset of FR-26, the
  `next` table, the valid-state check, and field preservation; integration tests with real git in `TempDirectory`
  (git user set / not set, branch resolution); `ShadeKitProcess` tests for exit codes, stdout, and usage errors.
  Tests carry the ID they prove as `[Trait("Requirement", "cli-phase-commands:<ID>")]` (decision P-11); the
  interface IDs IF-1 to IF-5 name the contracts of §6.

## 6. Design / Data / API

### 6.1 Commands (IF-1)

```text
shade-kit step done <research|refine|diagnose-bug|create-spec|create-dev-plan|implement-dev-plan> [--json]
shade-kit plan approve [--json]
shade-kit phase enter <spec|implement|done> [--json]
shade-kit status [--json]
```

`step`, `plan`, and `phase` are command groups like `feature`. The step and phase arguments are positional
(`[OptionValue(0)]`).

### 6.2 State machine

```mermaid
stateDiagram-v2
    direction LR
    [*] --> new: feature new
    new --> spec: phase enter spec (enter)
    spec --> implement: phase enter implement (approve)\nneeds create-spec
    implement --> done: phase enter done (approve)\nneeds implement-dev-plan
    done --> [*]
```

Inside `implement`: `step done create-dev-plan` → `plan approve` → `step done implement-dev-plan`. A new
`step done create-dev-plan` resets the approval and removes `implement-dev-plan` (FR-26).

### 6.3 `history` entries (IF-2)

```json
{ "at": "2026-12-02T10:00:00+01:00", "by": { "name": "Jane Doe", "email": "jane@example.com" }, "action": "enter", "from": "new", "to": "spec" }
{ "at": "…", "by": { "…": "…" }, "action": "step", "step": "research" }
{ "at": "…", "by": { "…": "…" }, "action": "approve", "from": "spec", "to": "implement" }
{ "at": "…", "by": { "…": "…" }, "action": "approve-plan" }
{ "at": "…", "by": null, "action": "reset-plan-approval", "removedSteps": ["implement-dev-plan"] }
```

`removedSteps` is empty when only the approval was reset.

### 6.4 Envelope `data`

IF-3, the `data` of the writing commands; `step done create-dev-plan` after an approved plan:

```json
{
  "id": "20261129-1415-csv-export",
  "phase": "implement",
  "completedSteps": ["research", "refine", "create-spec", "create-dev-plan"],
  "planApproved": false,
  "history": [
    { "at": "…", "by": { "…": "…" }, "action": "step", "step": "create-dev-plan" },
    { "at": "…", "by": { "…": "…" }, "action": "reset-plan-approval", "removedSteps": ["implement-dev-plan"] }
  ]
}
```

IF-4, the `data` of `status`:

```json
{
  "feature": { "id": "20261129-1415-csv-export", "title": "CSV export", "profile": "feature", "phase": "spec" },
  "resolvedBy": "branch",
  "planApproved": false,
  "steps": [
    { "step": "research", "phase": "spec", "skill": "shade-kit-research", "done": true },
    { "step": "refine", "phase": "spec", "skill": "shade-kit-refine", "done": false },
    { "step": "create-spec", "phase": "spec", "skill": "shade-kit-spec", "done": false },
    { "step": "create-dev-plan", "phase": "implement", "skill": "shade-kit-plan", "done": false },
    { "step": "implement-dev-plan", "phase": "implement", "skill": "shade-kit-implement", "done": false }
  ],
  "next": [
    { "skill": "shade-kit-refine", "kind": "step", "step": "refine", "recommended": true },
    { "skill": "shade-kit-research", "kind": "step", "step": "research", "recommended": false }
  ],
  "files": [
    ".shadekit/features/20261129-1415-csv-export/feature.json",
    ".shadekit/features/20261129-1415-csv-export/request.md",
    ".shadekit/features/20261129-1415-csv-export/research.md"
  ]
}
```

### 6.5 Codes (new) (IF-5)

| Code | Kind | Exit | When |
|---|---|---|---|
| `step-not-allowed` | error | 1 | FR-21 |
| `plan-not-approved` | error | 1 | FR-22 |
| `artifact-missing` | error | 1 | FR-23, FR-32 |
| `step-required` | error | 1 | FR-31, FR-42 |
| `wrong-phase` | error | 1 | FR-30 |
| `phase-transition-invalid` | error | 1 | FR-41 |
| `plan-approval-reset` | warning | 0 | FR-26 |

Existing codes with a new use: `git-user-missing` is a warning (exit 0) in the writing commands (FR-13) and stays an
error in `feature new`; `feature-invalid` is an error in all four commands (FR-5); `no-current-feature` (FR-3).
`not-a-git-repo`, `bare-repo`, `inside-git-dir`, `git-not-found`, `not-initialized`, `io-error`, `usage-error`,
`pointer-invalid`, and `stale-pointer` keep their meaning.

## 7. Acceptance Criteria

- **AC-1** (FR-41, FR-43, FR-44, FR-12, FR-13) Given a feature in phase `new` and git user set, when
  `phase enter spec --json` runs, then `phase` is `spec`, `history` ends with an `enter` entry `new` → `spec` with
  `by` set, and the exit code is 0.
- **AC-2** (FR-41) Given a feature in phase `spec`, `phase enter spec` and `phase enter done` fail with
  `phase-transition-invalid` naming phase `spec`; given phase `done`, every `phase enter` fails the same way;
  `feature.json` is unchanged.
- **AC-3** (FR-40, FR-20) `phase enter new`, `phase enter foo`, `step done foo`, and `step done` without an argument
  end with exit 2 and a `usage-error` envelope.
- **AC-4** (FR-21) Given a `bugfix` feature in phase `spec`, `step done research` fails with `step-not-allowed`;
  given any feature in phase `new`, `step done create-spec` fails with `step-not-allowed`.
- **AC-5** (FR-23, FR-25) Given a `feature` feature in phase `spec` without `research.md`, `step done research` fails
  with `artifact-missing`; with a 0-byte `research.md` it fails the same way; with a non-empty `research.md` it adds
  `research` to `completedSteps` and a `step` entry to `history`.
- **AC-6** (FR-25) Given `refine` already in `completedSteps`, `step done refine` again leaves `completedSteps`
  unchanged and appends a second `step` entry for `refine`.
- **AC-7** (FR-42, FR-44) Given phase `spec` without `create-spec`, `phase enter implement` fails with
  `step-required`; with `create-spec` done, it sets phase `implement` and appends an `approve` entry
  `spec` → `implement`.
- **AC-8** (FR-30, FR-31, FR-32, FR-34) `plan approve` in phase `spec` fails with `wrong-phase`; in `implement`
  without `create-dev-plan` with `step-required`; with `create-dev-plan` done but `plan.md` missing or 0 bytes with
  `artifact-missing`; otherwise it sets `planApproved` `true` and appends `approve-plan`. A second `plan approve`
  appends a second `approve-plan` entry.
- **AC-9** (FR-22) Given phase `implement` with `planApproved` `false`, `step done implement-dev-plan` fails with
  `plan-not-approved` even when `verification.md` exists.
- **AC-10** (FR-26) Given an approved plan and `implement-dev-plan` done, `step done create-dev-plan` sets
  `planApproved` `false`, removes `implement-dev-plan`, appends `step` and `reset-plan-approval`
  (`removedSteps` `["implement-dev-plan"]`) with the same `at`, and returns the warning `plan-approval-reset`;
  afterwards `phase enter done` fails with `step-required`.
- **AC-11** (FR-26) The first `step done create-dev-plan` (no approval, no `implement-dev-plan`) appends only the
  `step` entry and no warning.
- **AC-12** (FR-42, FR-44) Given `implement-dev-plan` done, `phase enter done` sets phase `done` and appends an
  `approve` entry `implement` → `done`.
- **AC-13** (FR-13) Given a repository without `user.email`, `phase enter spec` succeeds, writes an entry with
  `by` `null`, and returns the warning `git-user-missing`.
- **AC-14** (FR-5) Given a current feature whose `planApproved` is `"yes"`, whose `completedSteps` contains `refine`
  in a `bugfix` feature, or whose `phase` is `review`, all four commands fail with `feature-invalid` naming the field
  and write nothing.
- **AC-15** (FR-10) Given a `feature.json` with an unknown field `"x-team": "a"` between `title` and `profile`, after
  `phase enter spec` the field is still there at the same position, and the file is UTF-8 without BOM, 2-space
  indented, with a trailing newline.
- **AC-16** (FR-3) Without a current feature, all four commands fail with `no-current-feature`; with a stale pointer
  they also return the warning `stale-pointer`.
- **AC-17** (FR-51, FR-52) Given the feature of §6.4 (`research` done), `status --json` returns `data` as in §6.4.
- **AC-18** (FR-52) The `next` entries match the table of FR-52 for each row, for both profiles, and phase `done`
  returns an empty `next`.
- **AC-19** (FR-50) `status` leaves every file unchanged and succeeds without a git user.
- **AC-20** (FR-11) Given a file system that fails when `feature.json` is written, a writing command fails with
  `io-error` naming the path.
- **AC-21** (FR-4) Every command with `--json` writes exactly one envelope to stdout; an unknown option gives exit 2
  and a `usage-error` envelope.
- **AC-22** (FR-6, FR-54, FR-61) Without `--json`, `status` prints the step table and the recommended skill as
  `/shade-kit-…`, and `step done` prints one line naming the step and the feature.
- **AC-23** (FR-2) In a git repository without `.shadekit/config.json`, all four commands fail with
  `not-initialized`.
- **AC-24** (FR-70, FR-71) README Roadmap and concept §3.1, §4.4, §6.6 match this spec.
- **AC-25** (P7; Non-Goal "No git side effects", decision P-12) No command changes git state: `git status --porcelain`
  lists only changes under `.shadekit/`, and no branch or commit is created.

## 8. Open Questions

n/a — every point was decided in the interview or by the dev plan (P-1 to P-12).

## 9. Out of Scope

- `version` (contract check of the skills): own spec, together with the contract version (I-1).
- `install`, `update`, `feature drop`.
- `--feature <id>` on any command (Q-1).
- Changes to the skills in `skills/`, including the answer to the approval TODOs in `shade-kit-plan` and
  `shade-kit-done` (Q-2).
- DoR and DoD checks by the CLI (I-4); who copies the checklists stays open in concept §9.
- Atomic writes and locking of `feature.json` (Q-16).
- Rejected during the interview, so not proposed again: a `--approved` flag or a separate approve command for phase
  transitions (Q-3); `status` without skill names (Q-10); `status` returning `ok: true` without a feature (Q-12); an
  `exists` flag list of expected artifacts (Q-24); refusing writes without a git user (Q-17).

## 10. Decisions Log

| ID | Question | Decision | Rationale | Origin |
|---|---|---|---|---|
| L-1 | Document language | English | Same language as concept, specs, and code docs | proposal |
| L-2 | Slug | `cli-phase-commands` | Matches the branch and the pattern of the other specs | proposal |
| Q-1 | Which feature the commands work on | Current feature only; no `--feature` on any command, also not on `status` | One way to choose a feature (`feature set` / branch) | user's choice (alternative) |
| Q-2 | Change the skills in this spec | No | As cli-feature-commands I-2; skills get their own spec | user's choice (alternative) |
| I-1 | Include `version` | No, own spec | Contract version belongs with install/update | proposal |
| Q-3 | How the approval reaches the CLI | The `phase enter implement\|done` call is the approval; history action `approve` | Simplest call; matches concept §6.6 | proposal |
| Q-6 | Meaning of `completedSteps` on repeats | Unique, first-completion order; every record gets a history entry | No duplication between fields | proposal |
| Q-7 | Invalid step ID | Unknown ID → `usage-error`; known but not allowed → domain error | A typo is not a workflow problem | proposal |
| Q-4 | Precondition of `plan approve` | A plan for the implementation must exist | — | user's own |
| Q-19 | What "a plan exists" means (raised by Q-4) | Phase `implement`, `create-dev-plan` done, and `plan.md` present | Strongest check | user's choice (alternative) |
| Q-5a | `phase enter` to a phase that is not the next | Always an error | Clear, P4 | proposal |
| Q-5b | `plan approve` on an approved plan | Allowed; new history entry | Re-approval is documented | proposal |
| I-2 | New `step done create-dev-plan` after approval | Resets `planApproved`, warning `plan-approval-reset` | A changed plan needs a new approval | proposal |
| Q-20 | `implement-dev-plan` on reset (raised by I-2) | Removed from `completedSteps` | Otherwise `phase enter done` passes with an unapproved plan | proposal |
| Q-21 | Argument check of `phase enter` | Only `spec\|implement\|done`; else `usage-error` | Same as Q-7 | proposal |
| Q-8 | Error codes | Specific codes per precondition | Skills can react without parsing messages | proposal |
| Q-22 | Artifact check on `step done` (raised by Q-19) | Every step with an artifact needs it present; `refine` has none | One rule for all steps | proposal |
| Q-23 | When an artifact is present | Regular file, not empty | Catches empty files; content is the checklists' job | user's choice (alternative) |
| Q-25 | What "not empty" means (raised by Q-23) | Size > 0 bytes | No content reading | user's choice (alternative) |
| Q-12 | `status` without a current feature | Error `no-current-feature` | Same as `feature show` without ID | user's choice (alternative) |
| Q-10 | Skill names in `status` | Yes, step ID and skill name | Human sees what to call | proposal |
| I-3 | Files in `status` | Yes | One call shows state and artifacts | user's choice (alternative) |
| Q-24 | Which files (raised by I-3) | All files of the feature folder, as `feature show` | Shows what exists | user's choice (alternative) |
| Q-11 | `next` rule | One recommendation plus alternatives (table FR-52) | Repeats like a second Refine round stay visible | proposal |
| Q-9 | Steps in `status` | All steps of the profile with phase and done | Shows the whole path | proposal |
| Q-13 | Shape of `history` entries | Concept §6.6 plus a separate `reset-plan-approval` entry | Reset is visible as its own event | proposal |
| Q-14 | Broken state fields | `feature-invalid`, nothing written | No guessing of workflow state | proposal |
| Q-15 | Rewriting `feature.json` | Keep unknown fields and order | No data loss on hand edits | proposal |
| Q-16 | Write strategy | Overwrite in place, no locking | Simplest; one human, one session | user's choice (alternative) |
| Q-17 | Git user missing in writing commands | Entry without person (`by` `null`) | Do not block the workflow | user's choice (alternative) |
| Q-26 | Shape and warning (raised by Q-17) | `by` `null` plus warning `git-user-missing` | Visible, can be fixed | proposal |
| I-4 | DoR/DoD check by the CLI | No | Gates stay with the skills; concept §9 open | proposal |
| Q-18 | NFRs, tests, text output | As cli-feature-commands | One contract for all commands | proposal |
| Q-27 | `data` of the writing commands | New state plus the entries of this call | Skill needs no extra `status` call | proposal |
| P-0 | Code for `plan approve` outside phase `implement` (FR-30) | A fifth code `wrong-phase` instead of overloading `step-not-allowed` | Not among the codes listed at Q-8; a separate code keeps the cause clear | proposal accepted (spec approval) |
| P-1 | FR-52 row "`implement-dev-plan` done": table order or profile order of the alternatives? | Profile order: `shade-kit-plan`, then `shade-kit-implement` | One rule for every row; the old table row was a typo | dev plan (C-1) |
| P-2 | Position of the argument check of FR-20 / FR-40 (FR-7) | After FR-1 and FR-2, before FR-3 and FR-5 | Same as `feature show <id>` | dev plan (C-2), user's choice (alternative) |
| P-3 | More than one FR-52 row matches | Rows are checked top to bottom; the first match wins | Deterministic `next` for hand-edited states | dev plan (G-3) |
| P-4 | Order of the warnings in one envelope (FR-8) | Resolution warnings, `git-user-missing`, `plan-approval-reset` | Follows the order of the checks | dev plan (G-4) |
| P-5 | Several broken state fields (FR-5) | The first in the order `profile`, `phase`, `completedSteps`, `planApproved`, `history` is named | Stable message | dev plan (G-5) |
| P-6 | Text line of `plan approve` and `phase enter` (FR-61) | `Plan approved for <id>.` / `Phase <phase> entered for <id>.` | Same form as the `step done` example | dev plan (G-6) |
| P-7 | "Regular file" for artifacts (§3) | A link inside the repository counts by its target; a link outside the root → `io-error`; a directory is not present | Link guard (NFR-7) | dev plan (G-10) |
| P-8 | `kind` of an alternative in `next` (FR-52) | `step` with its step ID | Alternatives are always step skills | dev plan (G-12) |
| P-9 | Marking in the `status` text output (FR-54) | `/<skill> (recommended)`; `Next skills: none` for an empty `next` | FR-54 left the wording open | implementation (plan change log #16) |
| P-10 | Text of the `git-user-missing` warning (FR-13) | Names no absolute path; `feature new` keeps its own error text | Paths in the envelope are repository-relative (NFR-1) | implementation review (F-5) |
| P-11 | How tests name the requirement they prove (NFR-8) | `[Trait("Requirement", "cli-phase-commands:<ID>")]` | IDs collide with those of other specs | dev plan (precedent cli-feature-commands C-3) |
| P-12 | AC-25 names P7 but no FR | Traced to the Non-Goal "No git side effects (P7)" | No FR is needed for a Non-Goal | dev plan (G-7) |

## 11. Implementation notes

As implemented on branch `feature/cli-phase-commands` (2026-12-03). Open manual checks (NFR-1 on Windows/Linux,
NFR-2) and the deferred review findings are listed in `docs/implementation/cli-phase-commands.md` §9.

- **One rule table (NFR-6):** `Core/Workflow/WorkflowDefinition.cs` holds the phases, profiles, step IDs, the steps
  per profile, the next phase, and the artifact and skill of each step. Step IDs and skill names occur as string
  literals nowhere else in `src/`. `WorkflowRules` (preconditions and state change of `phase enter`, `step done`,
  `plan approve`) and `NextSkills` (FR-52) build on it.
- **Shared run part:** `WorkflowContextLoader` runs locate → argument check → resolve → valid state (FR-7);
  `FeatureStateReader` is the valid-state check (FR-5); `WorkflowFailures` maps `FileOperationException` to
  `io-error` and `GitNotFoundException` to `git-not-found`. `WorkflowService` runs the three writing commands,
  `StatusService` runs `status` and never reads the git user.
- **Writing `feature.json` (FR-10):** `FeatureStateUpdate.Apply` changes `phase`, `completedSteps`, `planApproved` in
  the `JsonObject` in place and appends to `history`; assigning an existing key of a `JsonObject` keeps its position.
  `FeatureStore.Replace` writes the result with `ShadeKitJson` as UTF-8 without BOM. `RepositoryFiles.GetFileLength`
  gives the artifact size through the link guard.
- **Seams:** the clock only through `TimeProvider` (tests: `FakeTimeProvider`), the git user only through
  `IGitClient.GetUserAsync`. `FeatureDocument.ToWholeSeconds` cuts both `createdAt` and `at` to whole seconds.
- **CLI:** the namespace `CreativeCoders.ShadeKit.Cli.Step` needs a CA1716 suppression (Visual Basic keyword) in
  `Cli/Step/StepCommandGroup.cs`. The history action names are duplicated as private constants in
  `WorkflowTextRenderer`, because `HistoryEntry` is internal to Core.
- **Test helpers:** `InProcessWorkflow` (services with real git and file system, clock 2026-12-02 10:00 UTC+01:00),
  `FeatureFixtures.WriteFeatureAsync` and `FeatureFolders.WriteFeature` (with `profile`, `completedSteps`,
  `planApproved`), `FaultyFileSystem.FailOnWriteTo`, `FileSystemSnapshot`, `GitStateSnapshot`.
