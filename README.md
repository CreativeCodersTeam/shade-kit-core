# SHADE Kit Core

**Smart Harness for AI Driven Engineering** — a gated, traceable workflow that guides AI coding agents through a feature or a bug fix.

[![License: Apache-2.0](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4.svg)](global.json)

> [!WARNING]
> SHADE Kit Core is in early development. The `shade-kit init` command works today. The agent skills are
> still skeletons, and the other commands are planned (see [Roadmap](#roadmap)). Names and formats may change.

## Overview

SHADE Kit Core leads an AI coding agent through a fixed flow, **New → Spec → Implement → Done**. It has two parts:
the `shade-kit` CLI, which owns repository setup and workflow state, and a set of agent skills, one per step. All
three supported agents (Claude Code, GitHub Copilot CLI, and OpenAI Codex CLI) use one skill source.

- **Human in charge:** a step runs only when a human calls its skill. No skill starts another step.
- **Two approvals:** a human approves the spec before implementation starts and the result before it is done.
- **Traceable:** every requirement links to the test that proves it, and the evidence stays in the repository.
- **State through the CLI only:** skills change workflow state with `shade-kit … --json` and never edit state files directly.
- **No git side effects:** the kit never commits, pushes, creates branches, or opens pull requests.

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

The steps write their artifacts (`spec.md`, `plan.md`, `review.md`, `verification.md`, …) into the feature folder
under `.shadekit/features/<feature-id>/`. These files are committed together with the code.

## Getting started

**Prerequisites:** [.NET SDK 10](https://dotnet.microsoft.com/download) and `git`.

> [!NOTE]
> There is no packaged release yet, so the CLI has to be built from source.

```sh
git clone https://github.com/CreativeCodersTeam/shade-kit-core.git
cd shade-kit-core
dotnet build
```

Run `init` inside the git repository you want to set up:

```sh
cd /path/to/your/repo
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

## Repository layout

| Path                              | Contents                                                          |
|-----------------------------------|-------------------------------------------------------------------|
| `src/CreativeCoders.ShadeKit.Cli` | The `shade-kit` command-line application                          |
| `src/CreativeCoders.ShadeKit.Core`| Workflow logic, git abstraction, JSON envelope, shipped templates |
| `skills/`                         | Agent skills, one per step, plus helper skills (skeletons)        |
| `tests/`                          | xUnit v3 unit tests and CLI integration tests                     |
| `docs/`                           | Concept, specifications, and implementation reports               |

## Development

```sh
dotnet build
dotnet test
```

- The build treats warnings as errors, including the .NET analyzers and SonarAnalyzer.
- Package versions are managed centrally in `Directory.Packages.props`.
- GitVersion computes versions from the git history. A release is a `v<SemVer>` tag on `main`, and builds from
  `feature/*` branches are prereleases.

## Documentation

- [Concept: scope and workflow](docs/shade-kit-initial-concept.md)
- [Specification: `shade-kit init`](docs/specs/cli-init-command.md)
- [Implementation report: `shade-kit init`](docs/implementation/cli-init-command.md)

## Roadmap

| Command                                         | Purpose                                                  | Status    |
|-------------------------------------------------|----------------------------------------------------------|-----------|
| `init`                                          | Set up `.shadekit/` and the agent instruction files      | Available |
| `install` / `update`                            | Install or update the skills for the detected agents     | Planned   |
| `feature new` / `list` / `current` / `show` / `set` | Create features and choose the current one           | Planned   |
| `status`                                        | Show the phase and the skills to call next               | Planned   |
| `step done` / `plan approve` / `phase advance`  | Record steps and approvals, and move between phases      | Planned   |
| `version`                                       | Show the CLI version and the contract the skills check   | Planned   |

The step skills in [`skills/`](skills/) are skeletons until the commands they depend on are in place.
