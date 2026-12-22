# shade-kit

`shade-kit` is the command-line tool of SHADE Kit Core (Smart Harness for AI Driven Engineering). It leads an AI
coding agent through a fixed, gated workflow, **New → Spec → Implement → Done**, for a feature or a bug fix. The CLI
owns the repository setup and the workflow state, and it installs the agent skills of SHADE Kit Core, which call it for
every state change.

## Install

Requires the .NET 10 SDK and `git`.

```sh
dotnet tool install --global CreativeCoders.ShadeKitCore.Cli
dotnet tool update --global CreativeCoders.ShadeKitCore.Cli
```

## Quick start

Install the skills for the agents you use (`claude`, `copilot`, `codex`, `antigravity`; several as a comma-separated
list). This works in any directory:

```sh
shade-kit install --agent claude,codex
```

Run `shade-kit update` after every update of the tool to bring the installed skills to its version, and
`shade-kit uninstall --agent <agent>` to remove them. Skills that you changed by hand are never overwritten without
`--force`.

Run the other commands inside the git repository you want to set up:

```sh
shade-kit init
shade-kit feature new --source "Export customers as CSV"
shade-kit status
shade-kit version
```

Other commands: `feature list`, `feature current`, `feature show`, `feature set`, `feature drop`, `step done`,
`plan approve`, and `phase enter`. Agents add `--json`: the command then writes exactly one JSON envelope to standard
output and nothing else.

## Links

- [Documentation](https://github.com/CreativeCodersTeam/shade-kit-core#readme)
- [Releases with self-contained single-file binaries](https://github.com/CreativeCodersTeam/shade-kit-core/releases)
- [License (Apache-2.0)](https://github.com/CreativeCodersTeam/shade-kit-core/blob/main/LICENSE)
