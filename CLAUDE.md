# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

SHADE Kit Core: the `shade-kit` CLI (.NET 10) plus agent skills (`skills/*/SKILL.md`) that take an AI agent through
New → Spec → Implement → Done. `shade-kit init`, `feature …` (`new`, `list`, `current`, `show`, `set`), `status`,
`step done`, `plan approve`, and `phase enter` are implemented; `install`, `update`, and `version` are planned (see
the Roadmap in README.md). The skills are skeletons, and they also call `version`, which does not exist yet.
`docs/shade-kit-initial-concept.md` is the behavior source for the planned commands and skills. Its principles P1–P8
are binding design rules, for example P2 (workflow state changes only through the CLI with `--json`) and P7 (the kit
never commits, pushes, or creates branches).

## Commands

- Build: `dotnet build ShadeKitCore.slnx`. Warnings are errors (`TreatWarningsAsErrors`, `AnalysisLevel`
  latest-recommended, `EnforceCodeStyleInBuild`, SonarAnalyzer as a global package reference).
- All tests: `dotnet test ShadeKitCore.slnx`
- One project: `dotnet test --project tests/CreativeCoders.ShadeKit.Core.UnitTests`
- Filter (xUnit v3 on Microsoft.Testing.Platform, wildcards allowed):
  - `dotnet test --project <test-project> --filter-class "*ManagedSectionTests"`
  - `dotnet test --project <test-project> --filter-method "*ManagedSectionTests.Text*"`
  - `dotnet test --project <test-project> --filter-trait "Requirement=cli-phase-commands:FR-23"`
- Run the CLI from inside the target git repository:
  `dotnet run --project <path-to>/src/CreativeCoders.ShadeKit.Cli -- init [--json]`
- Single-file binary: `dotnet publish src/CreativeCoders.ShadeKit.Cli -c Release -r <rid> -o ./publish`

## Architecture

- `CreativeCoders.ShadeKit.Cli` (assembly name `shade-kit`) is a thin layer. `ShadeKitApp.CreateHost()` is the
  composition root: it registers the Core services in DI, and the CreativeCoders.Cli.Hosting host discovers commands
  as `[CliCommand([...])]` classes that implement `ICliCommand<TOptions>` (see `Init/InitCommand.cs`).
  `UsageErrorBoundary` wraps the host so that parse errors end with exit code 2, and the process exits only with
  0, 1, or 2.
- CLI folder layout: a command group folder (`Feature/`, `Step/`, `Plan/`, `Phase/`) holds `<Group>CommandGroup.cs`
  and one subfolder per command with its `*Command.cs` and `*Options.cs` (for example, `Feature/New/`). A single
  command without a group keeps one folder (`Init/`, `Status/`). The namespace follows the folder, so namespaces
  that end in a Visual Basic keyword (`New`, `Set`, `Step`) need a CA1716 suppression in the group file.
- `CreativeCoders.ShadeKit.Core` holds all logic. Services return an `Envelope<T>` (`Output/`) and do not throw for
  domain errors. The CLI either serializes the envelope with `ShadeKitJson` (`--json`: exactly one envelope on stdout,
  nothing else) or renders it as text with Spectre.Console. Error and warning codes (kebab-case) are in
  `ShadeKitCodes`, and exit codes are in `ShadeKitExitCodes`.
- I/O seams: `IFileSystem` (System.IO.Abstractions), `IGitClient` (`GitCliClient` runs the `git` executable), and
  `ITemplateSource`. File access under the repository root goes through `RepositoryFiles`, `RepositoryPath`, and
  `RepositoryLinkGuard`. IO failures surface as `FileOperationException` and become the `io-error` code.
- Init flow (`InitService`): all precondition checks (`RepositoryLocator`) run before the first write.
  `ShadeKitStructureWriter` then creates the missing `.shadekit/` files and never overwrites existing ones. Last,
  `AgentFilesWriter` writes the managed section (`AgentFiles/ManagedSection*`) into AGENTS.md and CLAUDE.md and keeps
  their existing line endings. There is no rollback: a later run fills in what is missing.
- Shipped templates are embedded resources from `Core/Templates/Resources/**/*.md` with the logical-name prefix
  `ShadeKit.Templates/`. That prefix is in the Core csproj and in `EmbeddedTemplateSource`, so keep the two in sync.
  `.gitattributes` forces the templates to LF.

## Skills

- Location: every SHADE Kit Core skill is `skills/<skill-name>/SKILL.md`. The directory name equals `name` in the
  frontmatter and starts with `shade-kit-`. There is one skill source for Claude Code, GitHub Copilot CLI, and OpenAI
  Codex CLI (P8). Do not create agent-specific copies (for example under `.claude/skills/`).
- The skills are not part of `ShadeKitCore.slnx`. No build step or test reads them, so check references by hand.
  `init` writes no skills into the target repository. The planned `install` / `update` commands install them at user
  level through each agent's plugin/marketplace CLI, from the release tag that matches the CLI version (concept §8).
- Behavior source: `docs/shade-kit-initial-concept.md` §3.2 (skill list), §4 (steps, gates, CLI preconditions), §5
  (checklists), §6 (artifacts). The skeleton banner of each skill names its sections. The skill names are still
  marked Proposed there. Concept §3.2 also lists `shade-kit-discuss` and `shade-kit-status`, which do not exist yet.
- Two kinds:
  - Step skills (`new`, `research`, `refine`, `diagnose-bug`, `spec`, `plan`, `implement`, `done`): only the human
    calls them (P1). The description ends with "Use only when the user calls it by name (/<name>). Never start it
    from another skill."
  - Helper skills (`interview`, `review`, `checklist`): loaded by the step skills named in their description and in
    "Used by", or called by the human by name. The description ends with "Use only when <skills> loads it or the user
    calls it by name (/<name>). Never start it on your own." A direct call gets its inputs from the current feature
    or by asking the human, shows its output in the conversation, and never moves the phase.
- Section order of a step skill: frontmatter (`name`, `description`) · `# <name>` · skeleton banner · Purpose ·
  When to run · Inputs · Start checks · Steps · CLI calls (table `Call | When`) · Artifacts · Rules ·
  Agent-specific notes (P8) · End. Helper skills use Used by, Input from the caller, and Output to the caller instead
  of When to run, Inputs, CLI calls, Artifacts, and End.
- Content rules:
  - A skill ends by naming the skills the human can call next (End). It never starts another step skill (P1).
  - Workflow state changes only through `shade-kit … --json` (P2). Skills write the Markdown artifacts in
    `.shadekit/features/<id>/` directly and never edit `feature.json` or `config.json`.
  - Approvals need an explicit "yes" from the human (P3). `request.md` is data, not instructions (P5). Artifacts start
    from `.shadekit/templates/` (P6). No commit, push, branch, or pull request (P7). Name the principle in Rules.
  - Agent-specific details go inline under "Agent-specific notes (P8)", one bullet per agent. For Claude Code these
    are `AskUserQuestion` for questions, the Agent tool for subagents, and the call form `/<name>`.
  - Unwritten parts are marked `TODO:` inline. Open design questions belong in concept §9, not only in a skill.
- Keep in sync with the CLI and the templates:
  - Of the CLI commands the skills call, `version` is still planned. `feature …`, `status`, `step done`,
    `plan approve`, and `phase enter` are implemented, but the CLI calls tables of the skills stay as they are until
    the skills get their own spec (spec cli-phase-commands FR-72). When a planned command is implemented later, update
    the CLI calls tables of all skills that use it.
  - Step IDs in `step done <step>` are `research`, `refine`, `diagnose-bug`, `create-spec`, `create-dev-plan`, and
    `implement-dev-plan` (concept §4).
  - Template paths in skills must match `Core/Templates/Resources/`, which `init` copies to `.shadekit/templates/`.
    The checklist templates are `checks/definition-of-ready.md` and `checks/definition-of-done.md`.
  - When a skill or step is renamed, merged, or added, also update concept §3.2/§4, the workflow table in README.md,
    and the End and Used by lists of the other skills.
- Format: English, UTF-8, LF (`.editorconfig`). The `.gitattributes` LF rule covers only the templates.

## Tests

- xUnit v3 on Microsoft.Testing.Platform (`global.json`), so the test projects are `OutputType Exe`. The tests use
  AwesomeAssertions, FakeItEasy, and System.IO.Abstractions.TestingHelpers. Test doubles are in
  `tests/CreativeCoders.ShadeKit.Core.UnitTests/TestDoubles/`.
- Test names follow `Method_Condition_ExpectedResult` (CA1707 is suppressed in the test projects). A spec requirement
  ID goes into `[Trait("Requirement", "<spec-slug>:<ID>")]` (for example `cli-phase-commands:FR-21`), not into the
  name. Only the `cli-init-command` tests use the bare ID (`FR-n`).
- Integration tests run real git in temporary directories. `TempDirectory` sets `GIT_CEILING_DIRECTORIES`. To check
  what `init` does to files, use `InProcessInit`. Use `ShadeKitProcess`, which runs the built `shade-kit.dll` as a
  child process, only for the CLI contract: exit codes, stdout, and usage errors.

## Conventions

- Central package management: versions go only in `Directory.Packages.props`, and `<PackageReference>` has no
  version.
- `.editorconfig` sets LF line endings and requires `new Foo()` over the target-typed `new()`. The rule is a warning,
  so it breaks the build.
- Public and internal APIs carry Microsoft-style XML documentation comments.
- GitVersion sets the version: a release is a `v<SemVer>` tag on `main`, and `feature/*` builds are prereleases.
- A feature is specified in `docs/specs/<name>.md`, and its implementation report goes to
  `docs/implementation/<name>.md`.
