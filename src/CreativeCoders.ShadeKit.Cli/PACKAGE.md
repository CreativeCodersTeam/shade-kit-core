# shade-kit

`shade-kit` is the command-line tool of SHADE Kit Core (Smart Harness for AI Driven Engineering). It leads an AI
coding agent through a fixed, gated workflow, **New → Spec → Implement → Done**, for a feature or a bug fix. The CLI
owns the repository setup and the workflow state; the agent skills of SHADE Kit Core call it for every state change.

## Install

Requires the .NET 10 SDK and `git`.

```sh
dotnet tool install --global CreativeCoders.ShadeKitCore.Cli
dotnet tool update --global CreativeCoders.ShadeKitCore.Cli
```

## Quick start

Run the commands inside the git repository you want to set up:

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
