# Agent capabilities: Claude Code, GitHub Copilot CLI, OpenAI Codex CLI

| | |
|---|---|
| Status | Reference for work package A0 (`docs/work-packages.md`). Facts, not decisions. |
| Checked on | 2026-12-06 |
| Versions | Claude Code 2.1.332 (installed locally; `claude plugin … --help` checked). Copilot CLI: newest changelog entry 1.0.121 (2026-12-04), not installed locally. Codex CLI: latest release `rust-v0.174.0` (2026-12-04), prerelease `rust-v0.176.0-alpha.25` (2026-12-06), source read on `main` the same day, not installed locally. |
| Method | Official sources only (vendor docs, vendor GitHub repositories). Every cell below was checked against the cited page on the date above. None of the doc pages shows a publication date. |
| Used by | P8 notes in the skills (A1, A2, A5, B-packages), plugin packaging (C2), `install` / `update` (C3, C4); concept P8 and §8. |

Products change quickly. Check this file again before C2 and C3 start, and update "Checked on" when you do.

## 1. Capability table

"Not documented" means the official docs and (for Codex) the source were searched and say nothing about it. The
references in brackets point to section 4.

| # | Capability | Claude Code | GitHub Copilot CLI | OpenAI Codex CLI |
|---|---|---|---|---|
| 1 | Skill format | Directory with `SKILL.md`: YAML frontmatter plus Markdown. No field is required; `description` is recommended, `name` defaults to the directory name. Many optional fields (`disable-model-invocation`, `user-invocable`, `allowed-tools`, `context`, …). Follows the Agent Skills open standard (agentskills.io) and extends it. [CC-SKILLS] | Directory with `SKILL.md` ("Skill files must be named `SKILL.md`"). Frontmatter `name` and `description` required; optional `argument-hint`, `allowed-tools`, `user-invocable`, `disable-model-invocation`, `license`. Follows the Agent Skills specification. [GH-CMD] [GH-ADD] | Directory with `SKILL.md`; "must include name and description". Optional `scripts/`, `references/`, `assets/`, and `agents/openai.yaml` (UI metadata, invocation policy, tool dependencies). Builds on the open agent skills standard. [CX-SKILLS] |
| 2 | Skill location | User: `~/.claude/skills/<name>/SKILL.md`. Project: `.claude/skills/<name>/SKILL.md`. Plugin: `<plugin>/skills/<name>/SKILL.md`. [CC-SKILLS] | User: `~/.copilot/skills/`, `~/.agents/skills/`. Project: `.github/skills/`, `.agents/skills/`, `.claude/skills/`. Plus plugins. `~/.claude/skills/` is not read. [GH-CMD] | User: `$HOME/.agents/skills`. Repository: `.agents/skills` in every directory from the working directory up to the repository root. Admin: `/etc/codex/skills`. Plus plugins. `$CODEX_HOME/skills` is still scanned but marked deprecated in the source. [CX-SKILLS] [CX-ROOTS] |
| 3 | Call form (human) | `/<name>`; a plugin skill is `/<plugin-name>:<skill-name>`. [CC-SKILLS] | `/<name>`; plugin-qualified `/<plugin>/<name>` only when two plugins ship the same skill name. `/skills` lists skills; `copilot skill list` from the shell. [GH-CMD] | `$<name>` (mention), or pick it with `/skills`. Syntax for a plugin's skill: not documented. [CX-SKILLS] |
| 4 | Model invocation; one skill loading another | The model loads skills by description. `disable-model-invocation: true` stops that, and Claude Code blocks a model call unless the user's message contains `/<name>`. `user-invocable: false` hides it from the `/` menu. A skill telling the agent to load another skill: not documented. [CC-SKILLS] | The model picks skills by description; built-in tool `skill` ("Invoke custom skills"). `disable-model-invocation: true` prevents automatic invocation. A skill loading another skill: not documented. [GH-ADD] [GH-CMD] | Implicit invocation by description. `policy.allow_implicit_invocation: false` in `agents/openai.yaml` stops it; explicit `$<name>` still works. `[[skills.config]] … enabled = false` in `~/.codex/config.toml` disables a skill. A skill loading another skill: not documented. [CX-SKILLS] |
| 5 | Structured question tool | `AskUserQuestion`: multiple-choice questions, free text through "Other". [CC-TOOLS] | `ask_user` ("Ask the user a question"), with choice prompts that always offer a custom answer (changelog 1.0.71). Disabled by `--no-ask-user`. [GH-CMD] [GH-CL] | `request_user_input`: only in Plan collaboration mode by default (`allows_request_user_input` matches `Plan` only). Default mode needs the feature `default_mode_request_user_input` (stage UnderDevelopment, off by default). Not in the user docs. [CX-MODES] [CX-FEATURES] |
| 6 | Subagents (separate context) | `Agent` tool (renamed from `Task` in 2.1.63). Custom subagents in `~/.claude/agents/`, `.claude/agents/`, plugin `agents/`; each runs in its own context window. [CC-SUB] | `task` tool ("Run subagents"); built-in `general-purpose` agent "runs in a separate context window"; custom agents `*.agent.md` in `~/.copilot/agents/`, `.github/agents/`, `.claude/agents/`, plugin `agents/`. Subagents get no `AGENTS.md`/`CLAUDE.md` unless `include-custom-instructions: true`. `/fleet` runs subagents in parallel. [GH-CMD] | On by default ("Current Codex releases enable subagent workflows by default"). Codex delegates "when you ask directly or when applicable AGENTS.md or skill instructions request it". Custom agents: TOML in `~/.codex/agents/` or `.codex/agents/` with `name`, `description`, `developer_instructions`. `/subagents` switches threads. [CX-SUB] |
| 7 | Plugin format | Manifest `.claude-plugin/plugin.json`, optional; `name` is the only required key. Skills at `<plugin-root>/skills/<name>/SKILL.md`. Marketplace `.claude-plugin/marketplace.json`; plugin sources: relative path, `github`, `url`, `git-subdir`, `npm`, and more. [CC-MAN] [CC-MKT] | Manifest `plugin.json`: Agent Plugins (v1.0.0/v1.1.0) at the plugin root, takes precedence; legacy `.plugin/plugin.json`, `.github/plugin/plugin.json`, `.claude-plugin/plugin.json`. Skills from `skills/`. Marketplace `marketplace.json` (`.github/plugin/` recommended); "also looks for the `marketplace.json` file in the `.claude-plugin/` directory". [GH-PLG] | Manifest `plugin.json` at the plugin root (Agent Plugins schema); `.codex-plugin/plugin.json` "remain[s] supported as a compatibility fallback". Skills from the root `skills/` directory. Marketplace `$REPO_ROOT/.agents/plugins/marketplace.json`, `~/.agents/plugins/marketplace.json`, or legacy-compatible `$REPO_ROOT/.claude-plugin/marketplace.json`. [CX-PLUGINS] |
| 8 | Shell commands | `claude plugin marketplace add <source> [--scope] [--json]`, `… marketplace list \| update [name] \| remove <name>`; `claude plugin install <plugin>[@<marketplace>] [-s user\|project\|local] [--marketplace <source>] [--json]`; `claude plugin update <plugin> [--json]`; `claude plugin list [--json]`; `claude plugin uninstall <plugin> [-s] [--json]`; `enable` / `disable`; `validate`; `tag` (creates a `{name}--v{version}` git tag). [CC-CLI] [local `--help`] | `copilot plugin marketplace add <source> \| list [--json] \| browse <name> \| update [name] \| remove <name>`; `copilot plugin install <spec>` (spec: `plugin@marketplace`, `OWNER/REPO`, `OWNER/REPO:PATH`, git URL, local path); `copilot plugin update <name> \| --all`; `copilot plugin list [--json]`; `copilot plugin uninstall <name>`; `enable` / `disable`. In a session: `/plugin …`. [GH-PLG] | `codex plugin marketplace add <source> [--ref REF] [--sparse PATH] [--json]`, `… list \| upgrade [name] \| remove <name>`; `codex plugin add <plugin[@marketplace]> [-m NAME] [--json]`; `codex plugin list [--json]`; `codex plugin remove <plugin[@marketplace]> [--json]`. No `codex plugin update`. In the TUI: `/plugins`. [CX-CLI] |
| 9 | Pin to a git tag | Marketplace: `owner/repo#ref` or `owner/repo@ref` (branch, tag, or SHA). Plugin entry: `ref` and/or `sha` (40 characters; `sha` wins). [CC-CLI] [CC-MKT] | Marketplace: `owner/repo#ref`. Plugin entry: `ref` or `sha` (full 40-character SHA). A ref on a direct `copilot plugin install OWNER/REPO`: not documented. [GH-PLG] | Marketplace: `--ref REF` or `owner/repo@ref`. Git-backed marketplace entries: `ref` or `sha`. `codex plugin add` has no ref option. [CX-CLI] [CX-PLUGINS] |
| 10 | Install scope | `user` (default), `project`, `local`; `--scope` names the settings file written (project: `.claude/settings.json`). [CC-CLI] | `copilot plugin install` has no scope option (only the deprecated `--config-dir`): user level, stored in `~/.copilot/installed-plugins/<marketplace>/<plugin>`. Project use only through `enabledPlugins` in repository settings. [GH-PLG] | No scope option documented: plugins go to `~/.codex/plugins/cache/<marketplace>/<plugin>/<version>/`. Project use through a repository marketplace and `.codex/config.toml` (trusted projects only). [CX-PLUGINS] |

## 2. Consequences for SHADE Kit

### 2.1 P8 notes in the skills

| Topic | Claude Code | Copilot CLI | Codex CLI |
|---|---|---|---|
| Question tool | `AskUserQuestion` | `ask_user`; if it is off (`--no-ask-user`), ask in plain text | `request_user_input` in Plan mode only; in Default mode ask in plain text, one topic per message, numbered options |
| Subagent | Agent tool | `task` tool (for example the `general-purpose` agent) | ask Codex to delegate to a subagent; the skill text itself can request it |
| Call form | `/<name>`, but `/<plugin>:<name>` when installed as a plugin (see 2.2) | `/<name>` | `$<name>` |
| Keep a step skill human-only (P1) | `disable-model-invocation: true` | `disable-model-invocation: true` | `agents/openai.yaml`: `policy.allow_implicit_invocation: false` |

- The Codex question tool is the weak spot: in Default mode there is no structured question tool, so the interview
  helper (A2) needs a plain-text fallback that still keeps "one topic per question, own proposal, alternatives".
- `disable-model-invocation: true` must **not** be set on helper skills in Claude Code: it blocks a model call
  unless the human typed `/<name>`, so a step skill could no longer load the helper. For Copilot CLI and Codex CLI
  the docs do not say whether the flag also blocks loading by another skill. Decide in A1, and test in the A2/A5
  walk-throughs.
- None of the three agents documents how one skill loads another. Helper loading (interview, review, checklist)
  therefore has to be proved by the manual walk-through of each helper package on each agent.

### 2.2 Packaging (C2)

- **One repository can serve all three agents.** `.claude-plugin/marketplace.json` is read by Claude Code (primary),
  Copilot CLI ("also looks for"), and Codex CLI ("legacy-compatible"). All three load skills from
  `<plugin-root>/skills/<name>/SKILL.md`, which is the existing `skills/` layout (P8: one source, no copies).
- **Manifest placement differs.** Claude Code reads `.claude-plugin/plugin.json`; Copilot CLI and Codex CLI prefer a
  root `plugin.json` in the Agent Plugins schema (Copilot also accepts `.claude-plugin/plugin.json`, Codex
  `.codex-plugin/plugin.json`). Whether Claude Code reads a root `plugin.json`, and whether one `marketplace.json`
  entry format satisfies all three (source types differ between the references), is not documented. C2 must test
  this with `claude plugin validate` and real installs on each agent.
- **Claude Code namespaces plugin skills.** Installed as plugin `shade-kit`, the skill `shade-kit-new` is called
  `/shade-kit:shade-kit-new`, while Copilot CLI calls it `/shade-kit-new` and Codex CLI `$shade-kit-new`. The
  plugin name and the skill names should be decided together in A1, before anything is distributed.
- `claude plugin tag` creates release tags of the form `{name}--v{version}`. The kit's releases use `v<SemVer>` tags
  (`GitVersion.yml`); C2 decides whether the marketplace is pinned to the kit's `v<SemVer>` tag (works with plain
  `#ref`) or needs plugin-specific tags.

### 2.3 `install` and `update` (C3, C4)

Per agent, the commands `install` would run (pin = the tag that matches the CLI version, concept §8):

| Step | Claude Code | Copilot CLI | Codex CLI |
|---|---|---|---|
| Add marketplace at tag | `claude plugin marketplace add <owner>/<repo>#v<version> --scope user --json` | `copilot plugin marketplace add <owner>/<repo>#v<version>` | `codex plugin marketplace add <owner>/<repo> --ref v<version> --json` |
| Install plugin | `claude plugin install <plugin>@<marketplace> --scope user --json` | `copilot plugin install <plugin>@<marketplace>` | `codex plugin add <plugin>@<marketplace> --json` |
| Read installed state | `claude plugin list --json` | `copilot plugin list --json` | `codex plugin list --json` |
| Remove | `claude plugin uninstall <plugin> --json` | `copilot plugin uninstall <plugin>` | `codex plugin remove <plugin>@<marketplace> --json` |

- All three can pin a marketplace to a git tag, so §8 "skills from the release tag that matches the CLI version"
  is possible for every agent.
- All three install at user level, which matches §8. Claude Code needs `--scope user` (the default); Copilot CLI and
  Codex CLI have no scope option.
- Only Claude Code and Codex CLI document `--json` for install. For Copilot CLI, `install` has to parse text output
  or check `copilot plugin list --json` afterwards.
- **`update` to a new tag is not documented for any agent.** `marketplace update` / `upgrade` refreshes from the
  configured source, but no agent documents how to move an added marketplace to another ref. The likely path is
  `marketplace remove` + `marketplace add` at the new tag + reinstall; C4 must verify it on each agent.

## 3. Open points

- How one skill loads another (helper skills) on each agent: not documented anywhere; prove it in A2/A5.
- Whether `disable-model-invocation` (Copilot CLI) and `allow_implicit_invocation: false` (Codex CLI) also block
  loading by another skill.
- One `plugin.json` / `marketplace.json` that all three agents accept: not documented; test in C2.
- How a Codex CLI user calls a skill that comes from a plugin (namespace syntax): not documented.
- Moving an installed marketplace to another tag (`update`): not documented for any agent.
- Copilot CLI: `--json` on `plugin install`, and a ref on a direct `plugin install OWNER/REPO` (changelog: "Support
  owner/repo#ref syntax when adding plugins from the marketplace" is ambiguous).
- Copilot CLI and Codex CLI were not installed for this check; their command lines come from the docs only. C3
  needs a test machine or CI job with both CLIs.

## 4. Sources (accessed 2026-12-06)

Claude Code (code.claude.com):

- [CC-SKILLS] https://code.claude.com/docs/en/skills
- [CC-TOOLS] https://code.claude.com/docs/en/tools-reference
- [CC-SUB] https://code.claude.com/docs/en/sub-agents
- [CC-MAN] https://code.claude.com/docs/en/plugins/manifest-reference
- [CC-MKT] https://code.claude.com/docs/en/plugins/marketplace-reference
- [CC-CLI] https://code.claude.com/docs/en/plugins/cli-reference
- [local `--help`] `claude plugin --help`, `claude plugin install|update|list|uninstall|tag --help`,
  `claude plugin marketplace [add] --help` on Claude Code 2.1.332

GitHub Copilot CLI (docs.github.com, github.com/github/copilot-cli):

- [GH-CMD] https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference
- [GH-PLG] https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference
- [GH-ADD] https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-skills
- [GH-CL] https://github.com/github/copilot-cli/blob/main/changelog.md

OpenAI Codex CLI (developers.openai.com redirects to learn.chatgpt.com; github.com/openai/codex):

- [CX-SKILLS] https://developers.openai.com/codex/skills (served at https://learn.chatgpt.com/docs/build-skills)
- [CX-SUB] https://developers.openai.com/codex/subagents (served at
  https://learn.chatgpt.com/docs/agent-configuration/subagents)
- [CX-CLI] https://developers.openai.com/codex/cli/reference (served at
  https://learn.chatgpt.com/docs/developer-commands?surface=cli)
- [CX-PLUGINS] https://developers.openai.com/plugins/build/plugins
- [CX-ROOTS] https://github.com/openai/codex/blob/main/codex-rs/ext/skills/src/host_roots.rs
- [CX-MODES] https://github.com/openai/codex/blob/main/codex-rs/protocol/src/config_types.rs
- [CX-FEATURES] https://github.com/openai/codex/blob/main/codex-rs/features/src/lib.rs
