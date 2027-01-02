# SHADE Kit Core

**Smart Harness for AI Driven Engineering** — a gated, traceable workflow that guides AI coding agents through a feature or a bug fix.

[![Build](https://img.shields.io/github/actions/workflow/status/CreativeCodersTeam/shade-kit-core/main.yml?branch=main&label=build)](https://github.com/CreativeCodersTeam/shade-kit-core/actions/workflows/main.yml)
[![Release build](https://img.shields.io/github/actions/workflow/status/CreativeCodersTeam/shade-kit-core/release.yml?label=release%20build)](https://github.com/CreativeCodersTeam/shade-kit-core/actions/workflows/release.yml)
[![Latest release](https://img.shields.io/github/v/release/CreativeCodersTeam/shade-kit-core)](https://github.com/CreativeCodersTeam/shade-kit-core/releases/latest)
[![NuGet version](https://img.shields.io/nuget/v/CreativeCoders.ShadeKitCore.Cli)](https://www.nuget.org/packages/CreativeCoders.ShadeKitCore.Cli)
[![License: Apache-2.0](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4.svg)](global.json)
[![Platforms: Linux, macOS, Windows](https://img.shields.io/badge/platforms-Linux%20%7C%20macOS%20%7C%20Windows-lightgrey.svg)](https://github.com/CreativeCodersTeam/shade-kit-core/releases/latest)

> [!WARNING]
> SHADE Kit Core is in early development. All CLI commands in the [Roadmap](#roadmap) work today, and all agent
> skills in [`skills/`](skills/) are finished. Names and formats may change.

## Overview

SHADE Kit Core leads an AI coding agent through a fixed flow, **New → Spec → Implement → Done**. It has two parts:
the `shade-kit` CLI, which owns repository setup and workflow state, and a set of agent skills, one per step. All
four supported agents (Claude Code, GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity) use one skill
source, which the CLI carries and installs.

- **Human in charge:** a step runs only when a human calls its skill. No skill starts another step.
- **Two approvals:** a human approves the spec before implementation starts and the result before it is done.
- **Traceable:** every requirement links to the test that proves it, and the evidence stays in the repository.
- **State through the CLI only:** skills change workflow state with `shade-kit … --json` and never edit state files directly.
- **Few git side effects:** the kit never commits, pushes, or opens pull requests. It creates no branch, except that
  `/shade-kit-new` offers to create the feature branch from the freshly pulled default branch.

## Workflow

```mermaid
stateDiagram-v2
    direction LR
    [*] --> New: feature new
    New --> Spec: first Spec step
    Spec --> Implement: Definition of Ready + approval
    Implement --> Done: Definition of Done + manual verification + approval
    Done --> [*]
```

Each feature has one of two profiles. The steps and the skills that run them:

| Phase     | `feature` profile                                         | `bugfix` profile                                                  |
|-----------|-----------------------------------------------------------|-------------------------------------------------------------------|
| New       | `/shade-kit-new`                                          | `/shade-kit-new`                                                  |
| Spec      | `/shade-kit-research` → `/shade-kit-refine` → `/shade-kit-spec` | `/shade-kit-diagnose-bug` → `/shade-kit-spec`               |
| Implement | `/shade-kit-plan` (plan approval) → `/shade-kit-implement` | same; the regression test comes first                            |
| Done      | `/shade-kit-done`                                         | `/shade-kit-done`                                                 |

`/shade-kit-status` shows at any time where the current feature stands (phase, steps, plan approval) and which skill
to call next. It only reads and never moves the phase.

`/shade-kit-implement` builds the approved plan task by task and then loops implement → simplify → independent review
until the newest review report does not block; after three blocking rounds in a row it asks the human how to go on.

`/shade-kit-done` checks the Definition of Done, has the human do the manual checks, shows what the human would
otherwise miss, and closes the feature after an explicit "yes". After that it writes the optional `report.md`, as
`report` in `.shadekit/config.json` says: `ask` (the default) asks first, `always` writes it without a question, and
`never` writes none. What you say about the report at the approval goes before this setting.

A skill is called by its name: `/<name>` in Claude Code, GitHub Copilot CLI, and Google Antigravity (the form in the
table), `$<name>` in OpenAI Codex CLI (for example `$shade-kit-new`). Every skill first checks with
`shade-kit version --json` that the CLI implements the contract the skill expects, and stops with a message that says
whether to update the CLI or the skills (with `shade-kit update`).

The steps write their artifacts (`spec.md`, `plan.md`, `reviews/review-<n>.md`, `verification.md`, …) into the
feature folder under `.shadekit/features/<feature-id>/`. These files are committed together with the code.

## Getting started

**Prerequisites:** `git`, and the [.NET SDK 10](https://dotnet.microsoft.com/download) for the .NET tool or a build from
source. The self-contained binaries need no .NET installation.

Install the [.NET tool](https://www.nuget.org/packages/CreativeCoders.ShadeKitCore.Cli), which provides the `shade-kit`
command:

```sh
dotnet tool install --global CreativeCoders.ShadeKitCore.Cli
```

Or download `shade-kit-<rid>.tar.gz` (`shade-kit-<rid>.zip` on Windows) for `linux-x64`, `linux-arm64`, `osx-arm64`,
`win-x64`, or `win-arm64` from the [latest release](https://github.com/CreativeCodersTeam/shade-kit-core/releases/latest)
and put the `shade-kit` binary on your `PATH`.

Then install the skills for the agents you use. This works in any directory and is needed once per user:

```sh
shade-kit install --agent claude,codex
```

The agents are `claude`, `copilot`, `codex`, and `antigravity`. After every update of the CLI, run `shade-kit update` to
bring the skills to the new version (see [the skill commands](#shade-kit-install-update-uninstall)).

Run `init` inside the git repository you want to set up:

```sh
cd /path/to/your/repo
shade-kit init
```

### Build from source

```sh
git clone https://github.com/CreativeCodersTeam/shade-kit-core.git
cd shade-kit-core
dotnet build
```

Run the CLI from any directory with `dotnet run`, and put its arguments after `--`:

```sh
dotnet run --project /path/to/shade-kit-core/src/CreativeCoders.ShadeKit.Cli -- init
```

To get a self-contained single-file binary named `shade-kit`, publish for your
[runtime identifier](https://learn.microsoft.com/dotnet/core/rid-catalog):

```sh
dotnet publish src/CreativeCoders.ShadeKit.Cli -c Release -r osx-arm64 -o ./publish
```

## `shade-kit init`

`init` sets up the git repository of the current directory:

```text
<repo-root>/
├── AGENTS.md          # managed section between <!-- shade-kit:begin --> and <!-- shade-kit:end -->
├── CLAUDE.md          # managed section, or only "@AGENTS.md" when init creates the file
└── .shadekit/
    ├── .gitignore     # ignores the local current-feature pointer
    ├── config.json
    ├── templates/     # team-owned copies of the shipped artifact and checklist templates
    ├── features/
    └── discussions/
```

You can run it again at any time. It adds only what is missing, never overwrites files the team owns, and refreshes
only its own managed section. It never runs `git init` and never changes git configuration.

```console
$ shade-kit init
Repository root: /path/to/your/repo
  created    .shadekit/config.json
  created    .shadekit/.gitignore
  created    .shadekit/templates/spec.md
  …
  created    AGENTS.md
  created    CLAUDE.md
```

> [!TIP]
> Agents should call `shade-kit init --json`. With `--json`, the command writes exactly one envelope to standard
> output and nothing else.

```json
{
  "ok": true,
  "data": {
    "root": "/path/to/your/repo",
    "entries": [
      { "path": ".shadekit/config.json", "result": "skipped" },
      { "path": "AGENTS.md", "result": "unchanged" }
    ]
  },
  "warnings": [],
  "error": null
}
```

Each entry's `result` is `created`, `skipped`, `updated`, or `unchanged`.

| Exit code | Meaning                         | Error codes                                                                 |
|-----------|---------------------------------|-----------------------------------------------------------------------------|
| `0`       | Success, also with warnings     | —                                                                           |
| `1`       | Domain or IO error              | `not-a-git-repo`, `bare-repo`, `inside-git-dir`, `git-not-found`, `io-error` |
| `2`       | Usage error, such as an unknown option | `usage-error`                                                        |

The only warning code is `managed-section-malformed`. It means the managed-section markers in `AGENTS.md` or
`CLAUDE.md` are broken.

## `shade-kit install`, `update`, `uninstall`

The CLI carries the skills. These commands copy them into the user-level skills folders of your agents, keep them at
the version of the CLI, and remove them. They need no network and no agent CLI, and they work in any directory, also
outside a git repository:

```text
shade-kit install --agent <a>[,<a>…] [--force] [--json]
shade-kit update [--force] [--json]
shade-kit uninstall --agent <a>[,<a>…] [--force] [--json]
```

| Agent                | `--agent`     | Skills folder             |
|----------------------|---------------|---------------------------|
| Claude Code          | `claude`      | `~/.claude/skills`        |
| GitHub Copilot CLI   | `copilot`     | `~/.agents/skills`        |
| OpenAI Codex CLI     | `codex`       | `~/.agents/skills`        |
| Google Antigravity   | `antigravity` | `~/.gemini/config/skills` |

- `install` writes every skill for the named agents. Running it again leaves equal skills alone and replaces outdated
  ones. GitHub Copilot CLI and OpenAI Codex CLI share one copy.
- `update` works for every agent the skills were installed for. It rewrites outdated skills, adds new ones, and removes
  skills that the CLI no longer ships. Run it after every update of the CLI.
- `uninstall` removes the skills of the named agents. Files that another agent still uses stay.
- `--agent` is required for `install` and `uninstall`; the CLI does not detect agents. Several agents are one
  comma-separated list without spaces (`--agent claude,codex`). Repeating the option is a usage error.
- The manifest `~/.shade-kit/skills-manifest.json` records which skill lies where, for which agents, with its version
  and hash. An invalid manifest stops every run with `manifest-invalid` and is never replaced, also not with `--force`.
- Your changes are protected: all skill folders are checked before the first write. If a skill was changed by hand
  (`skill-modified`), or the CLI did not install what stands in its place (`skill-not-managed`), such as other files at
  the paths of the skill or a symbolic link, the command changes nothing and fails with `skill-conflict`. Each conflict
  is one warning with the path of the skill folder.
- `--force` overwrites or deletes these skills **without a backup**. A symbolic link in the place of a skill folder is
  removed itself; its target is not touched.
- Files that you added to a skill folder are kept, also with `--force`, unless a file of the skill needs their path.

```console
$ shade-kit install --agent codex,copilot
Skills folder: /Users/me/.agents/skills (codex, copilot)
  created    shade-kit-checklist
  created    shade-kit-diagnose-bug
  …
  created    shade-kit-status
```

With `--json`, every one of these commands writes exactly one envelope to standard output, like `init`:

```json
{
  "ok": true,
  "data": {
    "version": "1.2.0",
    "directories": [
      {
        "directory": "/Users/me/.agents/skills",
        "agents": ["codex", "copilot"],
        "skills": [
          { "name": "shade-kit-checklist", "result": "unchanged" },
          { "name": "shade-kit-new", "result": "updated" }
        ]
      }
    ]
  },
  "warnings": [],
  "error": null
}
```

`agents` are the agents that still use the folder after the run. Each skill's `result` is `created`, `updated`,
`unchanged`, `moved` (from another skills folder of the agent), or `removed`.

| Exit code | Meaning                         | Error codes                                                                 |
|-----------|---------------------------------|-----------------------------------------------------------------------------|
| `0`       | Success, also with warnings     | —                                                                           |
| `1`       | Domain or IO error              | `skill-conflict`, `manifest-invalid`, `io-error`                            |
| `2`       | Usage error, such as a missing `--agent` or an unknown agent | `usage-error`                                  |

The warning codes are `skill-modified` and `skill-not-managed` (only together with `skill-conflict`), and
`nothing-installed` (`update` or `uninstall` found no installed skills for the agents; the exit code stays `0`).

Known limits:

- Do not run two of these commands at the same time: there is no lock.
- There is no rollback. After an `io-error`, run the command again with the same CLI version to complete the rest. A
  skill that was interrupted between two of its files can need `--force` at once, and so can one whose files were already
  deleted while a file of yours keeps its folder. A skill whose files were written, but not recorded in the manifest, can
  need `--force` when a newer CLI version runs next.
- Environment variables that move the configuration folder of an agent, such as `CLAUDE_CONFIG_DIR`, are ignored.

See the [specification](docs/specs/cli-skill-install.md).

## `shade-kit feature`

The `feature` commands create and delete features and choose the current one. They work in a repository that `init` has
set up:

```text
shade-kit feature new --source <text|file|issue-url> [--title <t>] [--slug <s>] [--profile feature|bugfix] [--json]
shade-kit feature list [--phase <p>[,<p>…] | --active] [--json]
shade-kit feature current [--json]
shade-kit feature show [<id>] [--json]
shade-kit feature set <id> [--json]
shade-kit feature drop <id> [--yes] [--json]
```

- `feature new` creates `.shadekit/features/<feature-id>/` with `request.md` and `feature.json`, and makes the new
  feature the current one. It suggests the branch `feature/<feature-id>` but creates no branch.
- `--source` is a GitHub issue URL (`https://github.com/<owner>/<repo>/issues/<number>`), an existing file (at most
  1 MiB, UTF-8), or free text. An issue is read with the [GitHub CLI](https://cli.github.com/) `gh`, which must be
  logged in to `github.com` (`gh auth login`). Any other URL is rejected, and so is a `.md` or `.txt` path that does
  not exist.
- `request.md` holds the source content unchanged: the text, a byte copy of the file, or the issue with its
  comments.
- The title is `--title`, otherwise the issue title, the first `# ` heading or first non-empty line of the file, or
  the first non-empty line of the text. The profile is `--profile`, otherwise `defaultProfile` from `config.json`.
- The feature ID is `<yyyymmdd>-<hhmm>-<slug>` (local time), or `<prefix>-<number>-<slug>` for an issue, where the
  prefix is `trackers["github.com"]` from `config.json` (`gh` by default). The slug is `--slug`, otherwise it is
  derived from the title: issue 142 titled "Login with SSO" becomes `gh-142-login-with-sso`.
- The current feature is the feature named by the current branch (the part after the last `/`, so
  `feature/gh-142-login-with-sso` selects `gh-142-login-with-sso`), otherwise the one in the local, gitignored pointer
  `.shadekit/features/current-feature.json`, otherwise none. `feature new` and `feature set <id>` write the pointer.
- `feature list` lists the features sorted by creation time. `--phase new,spec` keeps only the given phases
  (`new`, `spec`, `implement`, `done`), and `--active` keeps the features that are not `done`.
- `feature show` shows the full `feature.json` and the files of a feature, or of the current feature when `<id>` is
  left out.
- `feature drop <id>` deletes the folder of an unwanted feature, in any phase and also when its `feature.json` is
  broken. At a terminal it asks first; `--yes` skips the question. With `--json`, or without a terminal, it never
  asks: without `--yes` it deletes nothing and fails with `confirmation-required`. It deletes the pointer too when it
  names the feature, and it never changes branches, commits, or the index. Git can restore committed files; files
  that were never committed are gone.

```console
$ shade-kit feature new --source "Export customers as CSV"
ID: 20261129-1415-export-customers-as-csv
Title: Export customers as CSV
Profile: feature
Folder: .shadekit/features/20261129-1415-export-customers-as-csv
Suggested branch: feature/20261129-1415-export-customers-as-csv
```

With `--json`, every `feature` command writes exactly one envelope to standard output, like `init`. The exit codes
are the same as for `init`:

| Exit code | Meaning                         | Error codes                                                                 |
|-----------|---------------------------------|-----------------------------------------------------------------------------|
| `0`       | Success, also with warnings     | —                                                                           |
| `1`       | Domain or IO error              | `not-a-git-repo`, `bare-repo`, `inside-git-dir`, `git-not-found`, `io-error`, `not-initialized`, `config-invalid`, `unsupported-source`, `source-file-not-found`, `source-invalid`, `gh-not-found`, `gh-auth-required`, `issue-read-failed`, `git-user-missing`, `feature-exists`, `feature-not-found`, `feature-invalid`, `no-current-feature`, `confirmation-required` |
| `2`       | Usage error, such as an unknown option, an invalid `--slug`, or an unknown phase | `usage-error`                              |

The warning codes are `feature-invalid` (`feature list` skips a broken feature folder), `pointer-invalid` and
`stale-pointer` (the pointer is broken or names no valid feature), `branch-overrides-pointer` (the current branch
selects another feature than the pointer), `pointer-not-set` (`feature new` created the feature but could not write
the pointer), and `current-feature-dropped` (`feature drop` deleted the current feature).

## `shade-kit` workflow commands

The workflow commands record the progress of the current feature through **New → Spec → Implement → Done** and show
where it stands. The step skills call them; a human can call them too. Like the `feature` commands, they work in a
repository that `init` has set up:

```text
shade-kit step done <research|refine|diagnose-bug|create-spec|create-dev-plan|implement-dev-plan> [--json]
shade-kit plan approve [--json]
shade-kit phase enter <spec|implement|done> [--json]
shade-kit status [--json]
```

The steps of the two profiles, in profile order, with the skill that runs them and the artifact each one needs in the
feature folder:

| Step                 | Phase       | Profile             | Skill                    | Artifact          |
|----------------------|-------------|---------------------|--------------------------|-------------------|
| `research`           | `spec`      | `feature`           | `shade-kit-research`     | `research.md`     |
| `refine`             | `spec`      | `feature`           | `shade-kit-refine`       | —                 |
| `diagnose-bug`       | `spec`      | `bugfix`            | `shade-kit-diagnose-bug` | `diagnosis.md`    |
| `create-spec`        | `spec`      | `feature`, `bugfix` | `shade-kit-spec`         | `spec.md`         |
| `create-dev-plan`    | `implement` | `feature`, `bugfix` | `shade-kit-plan`         | `plan.md`         |
| `implement-dev-plan` | `implement` | `feature`, `bugfix` | `shade-kit-implement`    | `verification.md` |

- All four commands work on the current feature (see [`shade-kit feature`](#shade-kit-feature)). There is no option
  to name another feature: choose it with `feature set <id>` or with its branch. Without a current feature, they fail
  with `no-current-feature`.
- The current feature must have a valid state: `profile` is `feature` or `bugfix`, `phase` is `new`, `spec`,
  `implement`, or `done`, `completedSteps` holds only step IDs of the profile, `planApproved` is a boolean, and
  `history` is an array. Otherwise the command fails with `feature-invalid` and names the field.
- `step done <step>` records a step of the current phase in the feature's profile, otherwise it fails with
  `step-not-allowed`. `implement-dev-plan` also needs an approved plan (`plan-not-approved`). The step's artifact must
  be present: a regular file larger than 0 bytes (`artifact-missing`). The checks run in this order. The CLI does not
  enforce the order of the steps inside a phase, and a step can be recorded again: `completedSteps` keeps it once, at
  the position of its first completion, and every call adds a `history` entry.
- `step done create-dev-plan` after the plan was approved or after `implement-dev-plan` was recorded resets the plan:
  `planApproved` becomes `false`, `implement-dev-plan` is removed from `completedSteps`, and the warning
  `plan-approval-reset` names what was reset. A new plan needs a new approval and a new implementation.
- `plan approve` records the human's approval of the dev plan. It needs phase `implement` (`wrong-phase`), the step
  `create-dev-plan` (`step-required`), and a present `plan.md` (`artifact-missing`), checked in this order. An
  approved plan can be approved again, which adds another `history` entry.
- `phase enter <phase>` moves the feature into the next phase: `new` → `spec` → `implement` → `done`. Any other
  phase, also the current one, fails with `phase-transition-invalid`; there is no way back. `phase enter implement`
  needs the step `create-spec`, and `phase enter done` needs `implement-dev-plan` (`step-required`). Entering
  `implement` or `done` is the human's approval of the transition and is recorded as `approve`; entering `spec` is
  recorded as `enter`.
- An unknown step or phase, including `phase enter new`, is a usage error. The argument is checked after the
  repository checks and before the current feature is resolved.
- The writing commands (`step done`, `plan approve`, `phase enter`) change only `phase`, `completedSteps`,
  `planApproved`, and `history` in `feature.json`. All other fields, including unknown ones, keep their values and
  their order. Each call appends one or more `history` entries with the same time `at` and the git user `by`. When
  `user.name` or `user.email` is not set, `by` is `null` and the call adds the warning `git-user-missing`. A refused
  call changes nothing.
- `status` changes nothing and needs no git user. It shows the feature and how it was resolved, the plan approval,
  every step of the profile with its phase, skill, and whether it is done, the skills to call next, and the files of
  the feature folder.

`status` lists the skills to call next by this rule. The rows are checked from top to bottom, and the first matching
row wins:

| State                                                    | Recommended                                                  | Alternatives                            |
|----------------------------------------------------------|--------------------------------------------------------------|-----------------------------------------|
| `new`                                                    | the first `spec` step (`shade-kit-research` or `shade-kit-diagnose-bug`) | none                        |
| `spec`, a step of `spec` not done                        | the first such step                                          | the done steps of `spec`                |
| `spec`, all steps of `spec` done                         | `shade-kit-plan` (gate into Implement)                       | the steps of `spec`                     |
| `implement`, `create-dev-plan` not done                  | `shade-kit-plan` (step `create-dev-plan`)                    | none                                    |
| `implement`, plan not approved                           | `shade-kit-plan` (plan approval)                             | none                                    |
| `implement`, approved, `implement-dev-plan` not done     | `shade-kit-implement`                                        | `shade-kit-plan`                        |
| `implement`, `implement-dev-plan` done                   | `shade-kit-done` (gate into Done)                            | `shade-kit-plan`, `shade-kit-implement` |
| `done`                                                   | none                                                         | none                                    |

Each entry of `next` has `skill`, `kind` (`step`, `gate`, or `plan-approval`), `step` (the step ID for kind `step`,
otherwise `null`), and `recommended`. Exactly one entry is recommended, none in phase `done`. The alternatives have
kind `step` and are listed in profile order, and a skill appears at most once.

```console
$ shade-kit step done research
Step research recorded for 20261129-1415-csv-export.
$ shade-kit status
ID: 20261129-1415-csv-export
Title: CSV export
Profile: feature
Phase: spec
Resolved by: pointer
Plan approved: no
┌───────────┬────────────────────┬──────┐
│ Phase     │ Step               │ Done │
├───────────┼────────────────────┼──────┤
│ spec      │ research           │ yes  │
│ spec      │ refine             │ no   │
│ spec      │ create-spec        │ no   │
│ implement │ create-dev-plan    │ no   │
│ implement │ implement-dev-plan │ no   │
└───────────┴────────────────────┴──────┘
Next skills:
  /shade-kit-refine (recommended)
  /shade-kit-research
Files:
  .shadekit/features/20261129-1415-csv-export/feature.json
  .shadekit/features/20261129-1415-csv-export/request.md
  .shadekit/features/20261129-1415-csv-export/research.md
```

`plan approve` prints `Plan approved for <id>.`, and `phase enter` prints `Phase <phase> entered for <id>.`. With
`--json`, the `data` of a writing command holds `id`, `phase`, `completedSteps`, `planApproved`, and the `history`
entries written by this call. The entries have these shapes; `at` is the local time with its offset, cut to whole
seconds, and `removedSteps` is empty when only the approval was reset:

```json
{ "at": "2026-12-02T10:00:00+01:00", "by": { "name": "Jane Doe", "email": "jane@example.com" }, "action": "enter", "from": "new", "to": "spec" }
{ "at": "…", "by": { "…": "…" }, "action": "step", "step": "research" }
{ "at": "…", "by": { "…": "…" }, "action": "approve", "from": "spec", "to": "implement" }
{ "at": "…", "by": { "…": "…" }, "action": "approve-plan" }
{ "at": "…", "by": null, "action": "reset-plan-approval", "removedSteps": ["implement-dev-plan"] }
```

With `--json`, every workflow command writes exactly one envelope to standard output, like `init`. The exit codes
are the same as for `init`:

| Exit code | Meaning                         | Error codes                                                                 |
|-----------|---------------------------------|-----------------------------------------------------------------------------|
| `0`       | Success, also with warnings     | —                                                                           |
| `1`       | Domain or IO error              | `not-a-git-repo`, `bare-repo`, `inside-git-dir`, `git-not-found`, `io-error`, `not-initialized`, `no-current-feature`, `feature-invalid`, `step-not-allowed`, `plan-not-approved`, `artifact-missing`, `step-required`, `wrong-phase`, `phase-transition-invalid` |
| `2`       | Usage error, such as an unknown option, step, or phase | `usage-error`                                        |

The warning codes are `pointer-invalid` and `stale-pointer` (the pointer is broken or names no valid feature),
`git-user-missing` (a writing command recorded `by` as `null`), and `plan-approval-reset` (a new plan reset the
approval), in this order.

## `shade-kit version`

`version` shows the version of the CLI and the number of the CLI contract it implements. The CLI contract is the set
of commands, options, JSON envelopes, codes, and exit codes that the skills rely on; its current number is `1`. The
command works in any directory, also outside a git repository, and changes nothing:

```text
shade-kit version [--json]
```

```console
$ shade-kit version
shade-kit 1.2.0
CLI contract 1
```

The version is SemVer without build metadata (`1.2.0-beta.1`, not `1.2.0-beta.1+abc123`). If the CLI assembly has no
version before the build metadata, it reports `0.0.1`. With `--json`, the command writes exactly one envelope to standard output,
like `init`:

```json
{
  "ok": true,
  "data": {
    "version": "1.2.0",
    "contract": 1
  },
  "warnings": [],
  "error": null
}
```

| Exit code | Meaning                                                   | Error codes   |
|-----------|-----------------------------------------------------------|---------------|
| `0`       | Success                                                   | —             |
| `2`       | Usage error, such as an unknown option or an argument     | `usage-error` |

`version` has no domain error and never ends with exit code `1`. See the
[specification](docs/specs/cli-version-command.md).

## Repository layout

| Path                              | Contents                                                          |
|-----------------------------------|-------------------------------------------------------------------|
| `src/CreativeCoders.ShadeKit.Cli` | The `shade-kit` command-line application                          |
| `src/CreativeCoders.ShadeKit.Core`| Workflow logic, skill installation, git abstraction, JSON envelope |
| `skills/`                         | Step and helper skills, embedded in the CLI |
| `templates/`                      | Shipped artifact and checklist templates, embedded in the CLI |
| `tests/`                          | xUnit v3 unit tests and CLI integration tests                     |
| `tests/skills/<skill-name>/`      | Scenario tests of a skill (`evals.json`): a baseline run without the skill and runs with it |
| `tests/skills/_fixtures/`         | Fixtures shared by the scenario tests, for example a fake `shade-kit` CLI |
| `docs/`                           | Concept, specifications, and implementation reports               |
| `build/`                          | Cake Frosting build project, started by `build.sh`, `build.cmd`, or `build.ps1` |
| `.github/workflows/`              | GitHub Actions workflows for pull requests, branches, and releases |

## Development

```sh
dotnet build
dotnet test
```

- The build treats warnings as errors, including the .NET analyzers and SonarAnalyzer.
- Package versions are managed centrally in `Directory.Packages.props`.
- The build embeds the files of `skills/` in the CLI (hidden files excepted), so a changed skill needs a new build
  before `shade-kit install` or `update` writes it. The same applies to the Markdown files of `templates/`, which
  `shade-kit init` copies.
- The tests of a skill are in `tests/skills/<skill-name>/`. Every skill has at least one baseline test that runs the
  scenario without the skill, and tests that run it with the skill. They run by hand, not in CI; see
  `tests/skills/README.md`. The unit tests check that every skill carries the same start-check block as
  `docs/specs/skill-start-check.md`.
- GitVersion computes versions from the git history. A release is a `v<SemVer>` tag on `main`, and builds from
  `feature/*` branches are prereleases.

### Build

The packaging build is a [Cake Frosting](https://cakebuild.net/docs/running-builds/runners/cake-frosting) project in
`build/` based on `CreativeCoders.CakeBuild`. The bootstrappers build it and pass their arguments to Cake:

```sh
./build.sh -t pack                                # build, test, and pack the dotnet tool package
./build.sh -t smoketest -t createdistpackages     # publish the binaries, run them, and archive them
```

On Windows, use `build.cmd` or `build.ps1` with the same arguments.

| Target                | What it does                                                                                     |
|-----------------------|--------------------------------------------------------------------------------------------------|
| `build`               | Clean, restore, and build                                                                        |
| `test`                | Run `build`, then the tests with code coverage                                                   |
| `codecoverage`        | Run `test` and create the HTML coverage report                                                   |
| `pack`                | Run `codecoverage` and create the dotnet tool package `CreativeCoders.ShadeKitCore.Cli`          |
| `publish`             | Publish the self-contained single-file binary for each runtime of the host OS: `win-x64` and `win-arm64` on Windows, `osx-arm64` on macOS, `linux-x64` and `linux-arm64` otherwise; `--runtime=<rid>` overrides this |
| `smoketest`           | Run `publish`, then `shade-kit version --json` with the binary for the host runtime, and check that `data.version` equals the SemVer version GitVersion computed for the build |
| `createdistpackages`  | Archive each published binary as `shade-kit-<rid>.zip` (Windows) or `shade-kit-<rid>.tar.gz`; does not publish by itself |
| `nugetpush`           | Push the tool package (CI only)                                                                  |
| `creategithubrelease` | Create the GitHub release with the archives and the tool package (CI only)                       |

| Output                         | Contents                                   |
|--------------------------------|--------------------------------------------|
| `.artifacts/nuget/`            | Tool package                               |
| `.artifacts/published/<rid>/`  | Published binary per runtime               |
| `.artifacts/dist/`             | Release archives                           |
| `.tests/coverage-report/`      | HTML coverage report                       |

GitVersion needs the full git history, so do not build from a shallow clone (in CI, `fetch-depth: 0`).

### CI

| Workflow       | Trigger                          | What it does                                                                                              |
|----------------|----------------------------------|-----------------------------------------------------------------------------------------------------------|
| `build`        | Called by the next four workflows | The build matrix on Ubuntu, Windows, and macOS, without a token; the caller chooses the Cake targets and which artifacts are uploaded |
| `pull-request` | Pull request to `main`           | `pack` and `smoketest`; a new push to the pull request cancels the previous run                          |
| `integration`  | Push to `feature/**`, manual run | Also `createdistpackages`; after all three builds pass, a separate `nuget-push` job (the only one with `packages: write`) pushes the Ubuntu tool package to GitHub Packages; a new push to the branch cancels the previous run |
| `main`         | Push to `main`, manual run       | Same as `integration`, but a running build is never cancelled; a newer push waits                        |
| `release`      | Tag `v<SemVer>` on `main`        | Checks the tag, builds, smoke-tests, and archives on all three systems, pushes the tool package to nuget.org (NuGet trusted publishing), then creates the GitHub release with the archives and the tool package |
| `rerun-macos`  | One of the four workflows above failed | Re-runs the macOS job if it got no runner and nothing else failed, up to three attempts per run; skips a run that a newer run on the same branch replaced |

## Documentation

- [Concept: scope and workflow](docs/shade-kit-initial-concept.md)
- [Specification: `shade-kit init`](docs/specs/cli-init-command.md)
- [Implementation report: `shade-kit init`](docs/implementation/cli-init-command.md)
- [Specification: `shade-kit install`, `update`, `uninstall`](docs/specs/cli-skill-install.md)
- [Specification: `shade-kit feature`](docs/specs/cli-feature-commands.md)
- [Specification: `shade-kit feature drop`](docs/specs/cli-feature-drop.md)
- [Specification: workflow commands](docs/specs/cli-phase-commands.md)
- [Specification: `shade-kit version`](docs/specs/cli-version-command.md)

## Roadmap

| Command                                         | Purpose                                                  | Status    |
|-------------------------------------------------|----------------------------------------------------------|-----------|
| `init`                                          | Set up `.shadekit/` and the agent instruction files      | Available |
| `install` / `update` / `uninstall`              | Install, update, or remove the skills for the named agents (see [the skill commands](#shade-kit-install-update-uninstall)) | Available |
| `feature new` / `list` / `current` / `show` / `set` / `drop` | Create and delete features and choose the current one (see [`shade-kit feature`](#shade-kit-feature)) | Available |
| `status`                                        | Show the phase and the skills to call next (see [workflow commands](#shade-kit-workflow-commands)) | Available |
| `step done` / `plan approve` / `phase enter`    | Record steps and approvals, and move between phases (see [workflow commands](#shade-kit-workflow-commands)) | Available |
| `version`                                       | Show the CLI version and the contract the skills check (see [`shade-kit version`](#shade-kit-version)) | Available |

All skills in [`skills/`](skills/) are finished.
