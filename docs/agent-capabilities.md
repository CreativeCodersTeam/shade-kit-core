# Agent capabilities: Claude Code, GitHub Copilot CLI, OpenAI Codex CLI, Google Antigravity

| | |
|---|---|
| Status | Reference for work package A0 (`docs/work-packages.md`). Facts, not decisions. |
| Checked on | 2026-12-06; row 11 (code review) and its §2.1 bullet on 2026-12-12; the Google Antigravity column on 2026-12-21 (spec `agent-antigravity-support`); row 12 (simplify skill) and its §2.1 bullet on 2026-12-25, with a scenario run on 2026-12-26 (spec `skill-simplify`) |
| Versions | Claude Code 2.1.332 (installed locally; `claude plugin … --help` checked). Copilot CLI: newest changelog entry 1.0.121 (2026-12-04), not installed locally. Codex CLI: latest release `rust-v0.174.0` (2026-12-04), prerelease `rust-v0.176.0-alpha.25` (2026-12-06), source read on `main` the same day, not installed locally. Row 11 (2026-12-12): Claude Code 2.1.345 (installed locally); Copilot CLI newest changelog entry 1.0.125 (2026-12-11); Codex CLI latest release `rust-v0.177.3` (2026-12-11), source read on `main` at `640a5d9e24`. Google Antigravity (2026-12-21, [AG-CHANGELOG]): App v2.42.0 (2026-12-17), CLI `agy` v1.5.30 (2026-12-12), Antigravity IDE v2.10.0 (2026-12-04), IDE extensions v1.14.0 (2026-11-30); not installed locally. Row 12 (2026-12-25): Claude Code 2.1.358 (installed locally); Copilot CLI newest changelog entry 1.0.129 (2026-12-18); Codex CLI latest release `rust-v0.180.0` (2026-12-23), source read on `main` at `f8cc658d46`; Google Antigravity App v2.43.1 (2026-12-24, [AG-CHANGELOG]), not installed locally. |
| Method | Official sources only (vendor docs, vendor GitHub repositories, vendor blog). Every cell below was checked against the cited page on the date above (row 11: on 2026-12-12; the Google Antigravity column: on 2026-12-21, read from the static HTML of the doc pages; row 12: on 2026-12-25). None of the doc pages shows a publication date. Row 11 also records one local observation and two scenario runs, marked as such; row 12 records one local observation and one scenario run, marked as such. |
| Used by | P8 notes in the skills (A1, A2, A5, B-packages), skill locations of `install` / `update` / `uninstall` (row 2, spec `cli-skill-install`); concept P8 and §8. |

Products change quickly. Check row 2 again before the target table of `install` changes (spec `cli-skill-install`
FR-7), and update "Checked on" when you do.

"Google Antigravity" means all its surfaces: the Antigravity App, the Antigravity CLI (`agy`), and the standalone
Antigravity IDE (spec `agent-antigravity-support`). App and CLI share one agent harness ([GDB-TRANSITION]); where the
IDE differs, the cell says so. Gemini CLI is not a supported agent: Google replaces it with the Antigravity CLI, which
keeps "Agent Skills, Hooks, Subagents, and Extensions (now as Antigravity plugins)", and since 2026-06-18 Gemini CLI no
longer serves Google AI Pro, Ultra, and free users ([GDB-TRANSITION]).

## 1. Capability table

"Not documented" means the official docs and (for Codex) the source were searched and say nothing about it. The
references in brackets point to section 4.

| # | Capability | Claude Code | GitHub Copilot CLI | OpenAI Codex CLI | Google Antigravity |
|---|---|---|---|---|---|
| 1 | Skill format | Directory with `SKILL.md`: YAML frontmatter plus Markdown. No field is required; `description` is recommended, `name` defaults to the directory name. Many optional fields (`disable-model-invocation`, `user-invocable`, `allowed-tools`, `context`, …). Follows the Agent Skills open standard (agentskills.io) and extends it. [CC-SKILLS] | Directory with `SKILL.md` ("Skill files must be named `SKILL.md`"). Frontmatter `name` and `description` required; optional `argument-hint`, `allowed-tools`, `user-invocable`, `disable-model-invocation`, `license`. Follows the Agent Skills specification. [GH-CMD] [GH-ADD] | Directory with `SKILL.md`; "must include name and description". Optional `scripts/`, `references/`, `assets/`, and `agents/openai.yaml` (UI metadata, invocation policy, tool dependencies). Builds on the open agent skills standard. [CX-SKILLS] | Directory with `SKILL.md` ("Skills are an open standard"; adopted "In May 2026"). Frontmatter: `description` required; `name` optional, defaults to the folder name (the Claude Code migration page says both are required); optional `disable-slash-command` (hides the skill from the `/` menu, the agent can still use it). Optional `scripts/`, `references/`, `examples/`, `resources/`. A preloaded body is cut after 24,000 bytes; skills, subagents, workflows, and MCP tools share a 20,000-token customization budget. [AG-SKILLS] [AG-WF2SKILLS] [AG-MIG-CLAUDE] |
| 2 | Skill location | User: `~/.claude/skills/<name>/SKILL.md`. Project: `.claude/skills/<name>/SKILL.md`. Plugin: `<plugin>/skills/<name>/SKILL.md`. [CC-SKILLS] | User: `~/.copilot/skills/`, `~/.agents/skills/`. Project: `.github/skills/`, `.agents/skills/`, `.claude/skills/`. Plus plugins. `~/.claude/skills/` is not read. [GH-CMD] | User: `$HOME/.agents/skills`. Repository: `.agents/skills` in every directory from the working directory up to the repository root. Admin: `/etc/codex/skills`. Plus plugins. `$CODEX_HOME/skills` is still scanned but marked deprecated in the source. [CX-SKILLS] [CX-ROOTS] | Workspace: `.agents/skills/<name>/` in the workspace root and each parent folder up to the repository root (legacy `.agent/skills/` still read). User (App and CLI): `~/.gemini/config/skills/` ("takes precedence over `~/.agents/skills/`") and `~/.agents/skills/`; the CLI also reads `~/.gemini/antigravity-cli/skills/` and `~/.gemini/skills/`. Standalone IDE: only `.agents/skills/` and `~/.gemini/config/skills/` (legacy `~/.gemini/antigravity/skills/`). Plugin: `~/.gemini/config/plugins/<plugin>/skills/`. `.claude/skills/` and `~/.claude/skills/` are not among the documented locations; `/migrate-agent-settings` imports `~/.claude/` once. [AG-SKILLS] [AG-DISCOVERY] [AG-MIG-CLAUDE] |
| 3 | Call form (human) | `/<name>`; a plugin skill is `/<plugin-name>:<skill-name>`. [CC-SKILLS] | `/<name>`; plugin-qualified `/<plugin>/<name>` only when two plugins ship the same skill name. `/skills` lists skills; `copilot skill list` from the shell. [GH-CMD] | `$<name>` (mention), or pick it with `/skills`. Syntax for a plugin's skill: not documented. [CX-SKILLS] | `/<name>`: "Type `/<skill-name>` in the message box" (App); the CLI turns a skill into a slash command. A plugin skill: the docs conflict. [AG-SLASH]: "Plugin skills use their skill name directly (`/<skill-name>`), without a `/<plugin>:<skill>` prefix"; [AG-DISCOVERY]: "Skills from a plugin are named `<plugin>:<skill>`", and the [AG-MIG-CLAUDE] walkthrough calls `/release-tools:deploy-check`. Naming the skill in the prompt also works ("you can mention a skill by name"). `disable-slash-command: true` removes `/<name>`. [AG-SKILLS] [AG-SLASH] [AG-DISCOVERY] [AG-MIG-CLAUDE] |
| 4 | Model invocation; one skill loading another | The model loads skills by description. `disable-model-invocation: true` stops that, and Claude Code blocks a model call unless the user's message contains `/<name>`. `user-invocable: false` hides it from the `/` menu. A skill telling the agent to load another skill: not documented. [CC-SKILLS] | The model picks skills by description; built-in tool `skill` ("Invoke custom skills"). `disable-model-invocation: true` prevents automatic invocation. A skill loading another skill: not documented. [GH-ADD] [GH-CMD] | Implicit invocation by description. `policy.allow_implicit_invocation: false` in `agents/openai.yaml` stops it; explicit `$<name>` still works. `[[skills.config]] … enabled = false` in `~/.codex/config.toml` disables a skill. A skill loading another skill: not documented. [CX-SKILLS] | "On every turn, the agent sees a list of available skills with their names and descriptions" and reads a skill that looks relevant. A per-skill switch that stops this: not documented (`disable-slash-command` does the reverse); a whole plugin can be switched off (`agy plugin disable`). A skill loading another skill: not documented; the docs say skills can "delegate subtasks to custom subagents directly from the skill bundle". [AG-SKILLS] [AG-PLUGINS] [AG-WF2SKILLS] |
| 5 | Structured question tool | `AskUserQuestion`: multiple-choice questions, free text through "Other". [CC-TOOLS] | `ask_user` ("Ask the user a question"), with choice prompts that always offer a custom answer (changelog 1.0.71). Disabled by `--no-ask-user`. [GH-CMD] [GH-CL] | `request_user_input`: only in Plan collaboration mode by default (`allows_request_user_input` matches `Plan` only). Default mode needs the feature `default_mode_request_user_input` (stage UnderDevelopment, off by default). Not in the user docs. [CX-MODES] [CX-FEATURES] | `ask_question`: "Ask multiple-choice questions" (`questions` with `question`, `options`, `is_multi_select`). App: a card above the message box, own answer through "Other"; CLI: a numbered list in the terminal. Headless mode (`agy -p`) sends one prompt and exits; "There is no interactive prompt in headless mode", and what `ask_question` does there is not documented. Both pages that describe the tool are marked "Available on" the App, the CLI, IDE extensions, and the Antigravity IDE; how a question shows in the standalone IDE is not described. [AG-HOOKS] [AG-GRILL] [AG-HEADLESS] |
| 6 | Subagents (separate context) | `Agent` tool (renamed from `Task` in 2.1.63). Custom subagents in `~/.claude/agents/`, `.claude/agents/`, plugin `agents/`; each runs in its own context window. [CC-SUB] | `task` tool ("Run subagents"); built-in `general-purpose` agent "runs in a separate context window"; custom agents `*.agent.md` in `~/.copilot/agents/`, `.github/agents/`, `.claude/agents/`, plugin `agents/`. Subagents get no `AGENTS.md`/`CLAUDE.md` unless `include-custom-instructions: true`. `/fleet` runs subagents in parallel. [GH-CMD] | On by default ("Current Codex releases enable subagent workflows by default"). Codex delegates "when you ask directly or when applicable AGENTS.md or skill instructions request it". Custom agents: TOML in `~/.codex/agents/` or `.codex/agents/` with `name`, `description`, `developer_instructions`. `/subagents` switches threads. [CX-SUB] | `invoke_subagent` tool; a subagent "does not inherit the parent's existing conversation history (context window), starting with a clean slate". Built-in subagents include `research` and `browser`; custom subagents in `.agents/agents/<name>.md` and `~/.gemini/config/agents/<name>.md`. Subagents can run in parallel. Whether a subagent gets `AGENTS.md` or the rules: not documented. [AG-SUBAGENTS] [AG-HOOKS] |
| 7 | Plugin format | Manifest `.claude-plugin/plugin.json`, optional; `name` is the only required key. Skills at `<plugin-root>/skills/<name>/SKILL.md`. Marketplace `.claude-plugin/marketplace.json`; plugin sources: relative path, `github`, `url`, `git-subdir`, `npm`, and more. [CC-MAN] [CC-MKT] | Manifest `plugin.json`: Agent Plugins (v1.0.0/v1.1.0) at the plugin root, takes precedence; legacy `.plugin/plugin.json`, `.github/plugin/plugin.json`, `.claude-plugin/plugin.json`. Skills from `skills/`. Marketplace `marketplace.json` (`.github/plugin/` recommended); "also looks for the `marketplace.json` file in the `.claude-plugin/` directory". [GH-PLG] | Manifest `plugin.json` at the plugin root (Agent Plugins schema); `.codex-plugin/plugin.json` "remain[s] supported as a compatibility fallback". Skills from the root `skills/` directory. Marketplace `$REPO_ROOT/.agents/plugins/marketplace.json`, `~/.agents/plugins/marketplace.json`, or legacy-compatible `$REPO_ROOT/.claude-plugin/marketplace.json`. [CX-PLUGINS] | Manifest `<plugin-root>/plugin.json`, or `.antigravity-plugin/plugin.json` (takes precedence; meant for "multi-provider repositories that also ship `.claude-plugin/plugin.json`"); schema `https://antigravity.google/schemas/v1/plugin.json` or Agent Plugins (`agent-plugins.org` 1.0.0 from App v2.29.0 / CLI v1.5.9, 1.1.0 from App v2.39.0). Skills from `<plugin-root>/skills/<name>/SKILL.md`. Marketplaces `antigravity-plugins-official` and `antigravity-plugins-partners`; a third-party marketplace or a `marketplace.json`: not documented. [AG-BUILD-PLUGINS] [AG-PLUGINS] |
| 8 | Shell commands | `claude plugin marketplace add <source> [--scope] [--json]`, `… marketplace list \| update [name] \| remove <name>`; `claude plugin install <plugin>[@<marketplace>] [-s user\|project\|local] [--marketplace <source>] [--json]`; `claude plugin update <plugin> [--json]`; `claude plugin list [--json]`; `claude plugin uninstall <plugin> [-s] [--json]`; `enable` / `disable`; `validate`; `tag` (creates a `{name}--v{version}` git tag). [CC-CLI] [local `--help`] | `copilot plugin marketplace add <source> \| list [--json] \| browse <name> \| update [name] \| remove <name>`; `copilot plugin install <spec>` (spec: `plugin@marketplace`, `OWNER/REPO`, `OWNER/REPO:PATH`, git URL, local path); `copilot plugin update <name> \| --all`; `copilot plugin list [--json]`; `copilot plugin uninstall <name>`; `enable` / `disable`. In a session: `/plugin …`. [GH-PLG] | `codex plugin marketplace add <source> [--ref REF] [--sparse PATH] [--json]`, `… list \| upgrade [name] \| remove <name>`; `codex plugin add <plugin[@marketplace]> [-m NAME] [--json]`; `codex plugin list [--json]`; `codex plugin remove <plugin[@marketplace]> [--json]`. No `codex plugin update`. In the TUI: `/plugins`. [CX-CLI] | `agy plugin install <plugin>[@antigravity-plugins-official\|@antigravity-plugins-partners]`, `agy plugin install https://github.com/<owner>/<repo>`, `agy plugin install <local path>`; `agy plugin list [--json]`; `agy plugin uninstall <plugin>`; `enable` / `disable`; `validate [--strict] [--json] <path>`; `import gemini\|claude`. No marketplace and no update command. In a session: `/plugin`. [AG-PLUGINS] [AG-CLI-REF] [AG-SLASH] |
| 9 | Pin to a git tag | Marketplace: `owner/repo#ref` or `owner/repo@ref` (branch, tag, or SHA). Plugin entry: `ref` and/or `sha` (40 characters; `sha` wins). [CC-CLI] [CC-MKT] | Marketplace: `owner/repo#ref`. Plugin entry: `ref` or `sha` (full 40-character SHA). A ref on a direct `copilot plugin install OWNER/REPO`: not documented. [GH-PLG] | Marketplace: `--ref REF` or `owner/repo@ref`. Git-backed marketplace entries: `ref` or `sha`. `codex plugin add` has no ref option. [CX-CLI] [CX-PLUGINS] | Not documented: `agy plugin install https://github.com/<owner>/<repo>` shows no ref, tag, or SHA. `plugin.json` `version` is required for the Marketplace, SemVer recommended. [AG-PLUGINS] [AG-BUILD-PLUGINS] |
| 10 | Install scope | `user` (default), `project`, `local`; `--scope` names the settings file written (project: `.claude/settings.json`). [CC-CLI] | `copilot plugin install` has no scope option (only the deprecated `--config-dir`): user level, stored in `~/.copilot/installed-plugins/<marketplace>/<plugin>`. Project use only through `enabledPlugins` in repository settings. [GH-PLG] | No scope option documented: plugins go to `~/.codex/plugins/cache/<marketplace>/<plugin>/<version>/`. Project use through a repository marketplace and `.codex/config.toml` (trusted projects only). [CX-PLUGINS] | No scope option: the CLI stages plugins in `~/.gemini/config/plugins/<plugin_name>/` (all workspaces). Workspace use only by putting the plugin into `.agents/plugins/` by hand. The standalone IDE loads plugins from the same two folders, `.agents/plugins/` and `~/.gemini/config/plugins/` ("Standalone IDE plugin installation"). [AG-PLUGINS] |
| 11 | Code review skill (default for shade-kit-review) | **Skill.** Bundled skill `/code-review`, alias `/review`; "there is no `SKILL.md` file on disk". Model-invocable: "Claude can start `/code-review` on its own"; `skillOverrides` `"code-review": "user-invocable-only"` stops that. In a terminal session it runs "as a forked subagent". **Subagent:** subagents inherit the `Skill` tool (a background subagent keeps it too); the docs say a subagent can "invoke project, user, and plugin skills through the Skill tool". Bundled skills are not named there. Preloading with the `skills` field "draws from the same set of skills Claude can invoke"; only `disable-model-invocation` skills (example: bundled `/verify`) are excluded. A call from inside a subagent is not documented. No built-in code-review agent type (built-ins: Explore, Plan, general-purpose, claude, statusline-setup, claude-code-guide, web-fetch). Local observation, not documentation (2.1.345): the skill list of a subagent started with the Agent tool contains `code-review`. Proven in a scenario run on 2026-12-12 (Claude Code 2.1.345): in scenarios S2 and S3 of `tests/skills/shade-kit-review/evals.json` the subagent that `shade-kit-review` started with the Agent tool invoked `code-review` through the `Skill` tool and wrote the report (result block: `Review skill: code-review (chain step 3)`); the call form of that day had no explicit level. A re-run of S2 the same day with the level guard of spec `skill-review` FR-11 (before the path-target form) showed the guarded call form (`code-review high …`, none of `--fix`, `--comment`, `--post`, `max`, `ultra`), but `code-review` reviewed the session's working directory rather than the scenario repository, so the subagent fell back to chain step 4 (`Review skill: none (template rubric) (chain step 4)`). Not yet proven by a run: that `code-review` with path targets reviews exactly the change set of the target repository, with `.shadekit/` left out, for `uncommitted` and for a `branch-and-uncommitted` change set with committed and uncommitted parts and a deleted file; the A5 walk-through in a top-level session in the target repository must show it. [CC-CRL] [CC-CMD] [CC-SKILLS] [CC-SUB] [local skill listing] [scenario run S2/S3] [scenario re-run S2] | **Agent, not a skill.** `/review [PROMPT]`: "Run the code review agent to analyze changes." Built-in agent `code-review`: "High signal-to-noise code review. Analyzes diffs for bugs, security issues, and logic errors. Will not modify code." (Also agent `security-review` and `/security-review`.) No code-review skill documented: the CLI loads built-in skills "(bundled with CLI)", but the reference names none. **Subagent:** the `task` tool ("Run subagents") starts an agent by type, `task(agent_type=...)` (changelog 1.0.49), so `code-review` can run as the subagent itself. It is one of the "Built-in `explore`, `task`, and `code-review` subagents" that receive no repository instructions (`copilot-instructions.md`, `AGENTS.md`, `CLAUDE.md`). A subagent can start further subagents up to the depth limit (limits table: default 6; `COPILOT_SUBAGENT_MAX_DEPTH`: "default: 4"). `code-review` "never forward[s] a full review to another review agent". [GH-ACR] [GH-CMD] [GH-CL] | **Review mode, plus a skill in the source only.** `/review`: "Start code review mode to review uncommitted changes or compare against a base branch"; presets: base branch, uncommitted changes, a commit, custom instructions. "Codex starts a dedicated reviewer" and does not change the working tree. Non-interactive: `codex review [--uncommitted \| --base \| --commit \| PROMPT]`. The docs name no review skill (system skills: "Includes `skill-creator` and `skill-installer`"). The source embeds the system skill `review-agent` (installed into `CODEX_HOME/skills/.system`, present in `rust-v0.177.3`), added for "detached reviews" in PR #33156: "Use when another agent delegates review of uncommitted changes, a base-branch diff, a commit, or custom review instructions." It sets `allow_implicit_invocation: false`, so only an explicit `$review-agent` loads it. **Subagent:** "Skills inherit from the parent". Whether `$review-agent` in a delegation message counts as an explicit mention: not documented. A model tool that starts review mode: none in the docs, none among the tool handlers in the source. [CX-REVIEW] [CX-SLASH] [CX-CLI] [CX-SKILLS] [CX-SUB] [CX-REVAGENT] [CX-SYSSK] [CX-PR33156] [CX-HANDLERS] | **None documented.** No review skill, review agent type, or review command. `/diff` (CLI) shows the workspace changes to the human; `/teamwork` ("Multi-agent review pipeline") starts a team of agents, "Paid plans only". The docs show how to write an own `code-reviewer` subagent. [AG-SLASH] [AG-REVIEW-CHANGES] [AG-CLI-AGENTS] |
| 12 | Simplify skill (chain step 3 of shade-kit-simplify) | **Skill.** Bundled skill `/simplify [target]`: "Review the changed code for cleanup opportunities and apply the fixes. Four review agents run in parallel, covering reuse of existing helpers, simplification, efficiency, and whether the change is at the right level of abstraction. The review doesn't look for correctness bugs." "Pass a path or PR reference to review a specific target"; several paths in one call: not documented. It edits files: "`/simplify` reviews for cleanup only and applies its fixes". **Model invocation:** "Claude invokes some bundled skills automatically when relevant", but the docs do not say whether `/simplify` is one; the bundled-skill examples on the skills page do not name it. Whether it runs the tests, whether it keeps to exactly the named paths, and whether a subagent can call it: not documented. Local observation, not documentation (2.1.358): the skill list shown to a subagent started with the Agent tool contains `simplify` ("Review the changed code for reuse, simplification, efficiency, and altitude cleanups, then apply the fixes. Quality only — it does not hunt for bugs; use /code-review for that."). Scenario run, not documentation (2026-12-26): the main session of a `claude -p` run called `simplify <three changed paths>` through the `Skill` tool; the call works with several paths, started review agents of its own, and changed nothing. Not yet proven by a run: that it changes only the named paths. [CC-CMD] [CC-CRL] [CC-SKILLS] [local skill listing 2026-12-25] [scenario run 2026-12-26] | **None found.** The command reference lists no simplify, refactor, or cleanup command among the slash commands, and none among the built-in agents (`code-review`, `explore`, `general-purpose`, `research`, `rubber-duck`, `security-review`, `task`); `code-review` and `security-review` "Will not modify code". The CLI loads built-in skills "(bundled with CLI)" (changelog 1.0.17: "Built-in skills are now included with the CLI, starting with a guide for customizing Copilot cloud agent's environment"), but the reference names none, and the changelog up to 1.0.129 names no simplify skill. The page "Built-in skills for the GitHub Copilot app" covers the app, not the CLI, and lists none either. The docs offer a "Cleanup specialist" custom agent only as an example to copy ("intended for inspiration"), not as a built-in. [GH-CMD] [GH-CL] [GH-APP-SKILLS] [GH-CLEANUP] | **None found.** System skills are "Bundled with Codex by OpenAI. Includes `skill-creator` and `skill-installer`." The system skill samples in the source at `main` (`f8cc658d46`) are `create-statusline`, `imagegen`, `match-settings-to-the-task`, `openai-docs`, `review-agent`, `skill-creator`, and `skill-installer`; none simplifies code. The slash commands (docs and `slash_command.rs`) have no simplify, refactor, or cleanup command; `/review` finds issues and does not change the working tree (row 11). [CX-SKILLS] [CX-SLASH] [CX-SYSSAMPLES] [CX-SLASHSRC] | **None found.** The cheat sheet of "Every built-in slash command across the Antigravity App, CLI, and IDE extensions" has no simplify, refactor, or cleanup command. The skills page names the built-in `/env-setup` skill and the built-in customization guide `/agy-customizations`; neither simplifies code. The changelog (newest App entry v2.43.1, 2026-12-24) names no simplify skill or command. [AG-SLASH] [AG-SKILLS] [AG-CHANGELOG] |

## 2. Consequences for SHADE Kit

### 2.1 P8 notes in the skills

| Topic | Claude Code | Copilot CLI | Codex CLI | Google Antigravity |
|---|---|---|---|---|
| Question tool | `AskUserQuestion` | `ask_user`; if it is off (`--no-ask-user`), ask in plain text | `request_user_input` in Plan mode only; in Default mode ask in plain text, one topic per message, numbered options | `ask_question`; where it is not available, ask in plain text (headless `agy -p` has no interactive prompt; what `ask_question` does there is not documented) |
| Subagent | Agent tool | `task` tool (for example the `general-purpose` agent) | ask Codex to delegate to a subagent; the skill text itself can request it | `invoke_subagent`; the subagent starts with a clean context, so every rule goes into its prompt |
| Call form | `/<name>`, but `/<plugin>:<name>` when installed as a plugin (see 2.2) | `/<name>` | `$<name>` | `/<name>`; for a plugin skill the docs conflict between `/<name>` and `/<plugin>:<name>` (row 3, 2.2) |
| Keep a step skill human-only (P1) | `disable-model-invocation: true` | `disable-model-invocation: true` | `agents/openai.yaml`: `policy.allow_implicit_invocation: false` | no per-skill switch documented; P1 stays a text rule |

- The Codex question tool is the weak spot: in Default mode there is no structured question tool, so the interview
  helper (A2) needs a plain-text fallback that still keeps "one topic per question, own proposal, alternatives".
- Google Antigravity has a structured question tool, `ask_question`; the pages that describe it cover the App, the
  CLI, and the IDE. Headless mode (`agy -p`) has no interactive prompt, and the plain-text fallback covers any run
  without the tool.
- Google Antigravity has no per-skill switch that keeps a skill away from the model; `disable-slash-command` only hides
  it from the human. That does not matter today: no skill sets such a flag, and P1 is a rule in each step skill's
  description (concept §3.2).
- Google Antigravity reads `AGENTS.md` and `GEMINI.md` and keeps them "continuously active (`always_on`)"
  ([AG-RULES]). `CLAUDE.md` is not among its documented rule files, and the migration page says "Rename workspace
  `CLAUDE.md` files to `AGENTS.md`" ([AG-MIG-CLAUDE]). The managed section that `init` writes into `AGENTS.md`
  therefore reaches it without a change to `init` (spec `agent-antigravity-support`).
- `disable-model-invocation: true` must **not** be set on helper skills in Claude Code: it blocks a model call
  unless the human typed `/<name>`, so a step skill could no longer load the helper. For Copilot CLI and Codex CLI
  the docs do not say whether the flag also blocks loading by another skill. Decide in A1, and test in the A2/A5
  walk-throughs.
- None of the four agents documents how one skill loads another. Helper loading (interview, review, checklist)
  therefore has to be proved by the manual walk-through of each helper package on each agent.
- Step 3 of the shade-kit-review chain (the agent's own review skill, used only where a subagent can load it; row 11)
  resolves to:
  - Claude Code: the bundled skill `code-review`, invoked by the subagent through the `Skill` tool. The docs show it as
    model-invocable but name only project, user, and plugin skills for the subagent's `Skill` tool. Proven on 2026-12-12
    (Claude Code 2.1.345, row 11): scenarios S2 and S3 of `tests/skills/shade-kit-review/evals.json` showed that the
    subagent can invoke `code-review` through the `Skill` tool (call form of that day, without an explicit level); a
    re-run of S2 the same day, before the path-target form, showed the level guard of spec `skill-review` FR-11
    (`code-review high …`, none of `--fix`, `--comment`, `--post`, `max`, `ultra`), but there `code-review` reviewed the
    session's working directory rather than the scenario repository, and the subagent fell back to step 4 (FR-13). Not
    yet proven: that `code-review` with path targets reviews exactly the change set of the target repository, with
    `.shadekit/` left out, for `uncommitted` and for a `branch-and-uncommitted` change set with committed and
    uncommitted parts and a deleted file; the A5 walk-through in a top-level session in the target repository must
    show it. If a later version breaks it, step 3 is none and the subagent reviews along the template rubric.
  - Copilot CLI: no review skill. The equivalent is the built-in agent `code-review`, started as the subagent with the
    `task` tool (agent type `code-review`). It gets no `AGENTS.md` / `CLAUDE.md`, and the docs publish neither its
    prompt nor its output format, so the review rules and the output format have to go into the `task` prompt.
  - Codex CLI: the system skill `review-agent`, loaded by the subagent with an explicit `$review-agent` in the
    delegation message. This comes from the source only, and whether a delegation message counts as an explicit
    mention is not documented. Prove it in the A5 walk-through; if it fails, step 3 is none and the subagent reviews
    along the template rubric.
  - Google Antigravity: none (row 11). Step 3 is skipped, and an `invoke_subagent` subagent reviews along the template
    rubric (step 4). `/teamwork` is not used: it is for paid plans only, and nothing documents that a subagent can
    start it or that it writes a report file.
- Step 3 of the shade-kit-simplify chain (the agent's own simplify skill; row 12) resolves to:
  - Claude Code: the bundled skill `simplify`, invoked through the `Skill` tool as `simplify <changed path> …`, never
    without a target and never with a PR reference. It applies its fixes itself and runs four review agents of its own.
    The docs show a single path or PR target and do not say whether the model may invoke it; a scenario run on
    2026-12-26 showed that the call with several paths through the `Skill` tool works. It changed nothing there, so it
    is not yet proven that it changes only the named paths. The helper therefore checks which files changed after its go
    and undoes the go when a file outside the change set changed, then goes on with step 4 (spec `skill-simplify`
    FR-10). If a later version drops it, step 3 is none.
  - Copilot CLI, Codex CLI, Google Antigravity: none found (row 12). Step 3 is skipped, and the helper follows its own
    rules (step 4).

### 2.2 Packaging as plugins (C2)

`shade-kit install` copies the skills embedded in the CLI into the user folders of row 2 and uses no plugin mechanism
(spec `cli-skill-install`). §2.2 and §2.3 keep the plugin facts in case the skills are also to be offered as plugins.

- **One repository can serve all four agents.** `.claude-plugin/marketplace.json` is read by Claude Code (primary),
  Copilot CLI ("also looks for"), and Codex CLI ("legacy-compatible"); Google Antigravity documents no
  `marketplace.json` and installs the plugin straight from the GitHub repository or a local path instead. All four
  load skills from `<plugin-root>/skills/<name>/SKILL.md`, which is the existing `skills/` layout (P8: one source, no
  copies).
- **Manifest placement differs.** Claude Code reads `.claude-plugin/plugin.json`; Copilot CLI and Codex CLI prefer a
  root `plugin.json` in the Agent Plugins schema (Copilot also accepts `.claude-plugin/plugin.json`, Codex
  `.codex-plugin/plugin.json`). Whether Claude Code reads a root `plugin.json`, and whether one `marketplace.json`
  entry format satisfies all three (source types differ between the references), is not documented. C2 must test
  this with `claude plugin validate` and real installs on each agent. Google Antigravity reads a root `plugin.json`
  (its own schema or Agent Plugins 1.0.0/1.1.0) or `.antigravity-plugin/plugin.json`, which takes precedence and is
  meant for repositories that also ship `.claude-plugin/plugin.json`; `agy plugin validate --json` checks it.
- **Claude Code namespaces plugin skills; for Google Antigravity the docs conflict.** Installed as plugin
  `shade-kit`, the skill `shade-kit-new` is called `/shade-kit:shade-kit-new` in Claude Code, `/shade-kit-new` in
  Copilot CLI, and `$shade-kit-new` in Codex CLI. Google Antigravity documents both `/shade-kit-new` and
  `/shade-kit:shade-kit-new` (row 3); C2 must check which one a human types. The plugin name and the skill names
  should be decided together in A1, before anything is distributed.
- `claude plugin tag` creates release tags of the form `{name}--v{version}`. The kit's releases use `v<SemVer>` tags
  (`GitVersion.yml`); C2 decides whether the marketplace is pinned to the kit's `v<SemVer>` tag (works with plain
  `#ref`) or needs plugin-specific tags.

### 2.3 Plugin commands per agent (not used by `install`)

Per agent, the commands that would install the skills as a plugin (pin = a release tag of the kit):

| Step | Claude Code | Copilot CLI | Codex CLI | Google Antigravity |
|---|---|---|---|---|
| Add marketplace at tag | `claude plugin marketplace add <owner>/<repo>#v<version> --scope user --json` | `copilot plugin marketplace add <owner>/<repo>#v<version>` | `codex plugin marketplace add <owner>/<repo> --ref v<version> --json` | none: no marketplace command, and a ref is not documented |
| Install plugin | `claude plugin install <plugin>@<marketplace> --scope user --json` | `copilot plugin install <plugin>@<marketplace>` | `codex plugin add <plugin>@<marketplace> --json` | `agy plugin install https://github.com/<owner>/<repo>` (no ref) or `agy plugin install <local path>` |
| Read installed state | `claude plugin list --json` | `copilot plugin list --json` | `codex plugin list --json` | `agy plugin list --json` |
| Remove | `claude plugin uninstall <plugin> --json` | `copilot plugin uninstall <plugin>` | `codex plugin remove <plugin>@<marketplace> --json` | `agy plugin uninstall <plugin>` |

- Claude Code, Copilot CLI, and Codex CLI can pin a marketplace to a git tag. Google Antigravity documents no ref for
  `agy plugin install https://github.com/<owner>/<repo>`; whether fetching the tag and running
  `agy plugin install <local path>` works is not verified.
- All four install plugins at user level. Claude Code needs `--scope user` (the default); Copilot CLI,
  Codex CLI, and Google Antigravity have no scope option (Google Antigravity stages plugins in
  `~/.gemini/config/plugins/`).
- Only Claude Code and Codex CLI document `--json` for the plugin installation. For Copilot CLI and Google Antigravity,
  a caller has to parse text output or check `copilot plugin list --json` / `agy plugin list --json` afterwards.
- **Moving a plugin to a new tag is not documented for any agent.** `marketplace update` / `upgrade` refreshes from the
  configured source, but no agent documents how to move an added marketplace to another ref. The likely path is
  `marketplace remove` + `marketplace add` at the new tag + reinstall, not verified on any agent. Google
  Antigravity has no update command; the likely path is `agy plugin uninstall` + `agy plugin install` of the new tag.

## 3. Open points

- How one skill loads another (helper skills) on each agent: not documented anywhere; prove it in A2/A5.
- Whether `disable-model-invocation` (Copilot CLI) and `allow_implicit_invocation: false` (Codex CLI) also block
  loading by another skill.
- One `plugin.json` / `marketplace.json` that all four agents accept: not documented; test in C2.
- How a Codex CLI user calls a skill that comes from a plugin (namespace syntax): not documented.
- Moving an installed marketplace to another tag: not documented for any agent.
- Copilot CLI: `--json` on `plugin install`, and a ref on a direct `plugin install OWNER/REPO` (changelog: "Support
  owner/repo#ref syntax when adding plugins from the marketplace" is ambiguous).
- Copilot CLI and Codex CLI were not installed for this check; their command lines and skill
  folders come from the docs only.
- Google Antigravity:
  - Installing a plugin at a git tag (a ref on `agy plugin install https://github.com/<owner>/<repo>`): not
    documented; verify if C2 is taken up (§2.3).
  - The call form of a plugin skill (`/<skill>` or `/<plugin>:<skill>`): the docs conflict (row 3); verify in C2.
  - Whether a subagent started with `invoke_subagent` gets `AGENTS.md` and the rules: not documented.
  - A per-skill switch that keeps a skill away from the model (like `disable-model-invocation`): not documented.
  - Which shell the agent runs commands in (PowerShell or `cmd.exe` on Windows): not documented; the docs name `sh`
    and `cmd.exe` only for hooks.
  - Google Antigravity was not installed for this check; its command lines and skill folders come from the docs
    only.

## 4. Sources (accessed 2026-12-06; Google Antigravity 2026-12-21)

Claude Code (code.claude.com):

- [CC-SKILLS] https://code.claude.com/docs/en/skills
- [CC-TOOLS] https://code.claude.com/docs/en/tools-reference
- [CC-SUB] https://code.claude.com/docs/en/sub-agents
- [CC-MAN] https://code.claude.com/docs/en/plugins/manifest-reference
- [CC-MKT] https://code.claude.com/docs/en/plugins/marketplace-reference
- [CC-CLI] https://code.claude.com/docs/en/plugins/cli-reference
- [local `--help`] `claude plugin --help`, `claude plugin install|update|list|uninstall|tag --help`,
  `claude plugin marketplace [add] --help` on Claude Code 2.1.332
- [CC-CRL] https://code.claude.com/docs/en/code-review-local (accessed 2026-12-12)
- [CC-CMD] https://code.claude.com/docs/en/commands (accessed 2026-12-12)
- [CC-SKILLS] and [CC-SUB] accessed again on 2026-12-12 for row 11
- [local skill listing] the skill list shown to a subagent started with the Agent tool, Claude Code 2.1.345
  (2026-12-12); the skill was listed, not run
- [scenario run S2/S3] hand-run scenarios S2 and S3 of `tests/skills/shade-kit-review/evals.json`, Claude Code 2.1.345
  (2026-12-12); the subagent ran `code-review` through the `Skill` tool, without an explicit level (the call form of
  that day), and wrote the review report
- [scenario re-run S2] hand-run re-run of scenario S2 with the skill text that had the level guard but not yet the
  path-target form, Claude Code 2.1.345 (2026-12-12); the nested call was `code-review high …` without `--fix`,
  `--comment`, `--post`, `max`, or `ultra`; `code-review` reviewed the session's working directory instead of the
  scenario repository, the subagent discarded those findings and wrote the report along the template rubric
  (chain step 4)
- [CC-CMD], [CC-CRL], and [CC-SKILLS] accessed again on 2026-12-25 for row 12 (the `/simplify` row of the commands
  table; "`/simplify` reviews for cleanup only and applies its fixes"; section "Bundled skills")
- [local skill listing 2026-12-25] the skill list shown to a subagent started with the Agent tool, Claude Code
  2.1.358 (`claude --version` on the same machine; 2026-12-25); the skill `simplify` was listed, not run
- [scenario run 2026-12-26] scenario 1 of `tests/skills/shade-kit-implement/evals.json` with the skill, run by hand; the
  nested call was `simplify README.md src/order_summary.py tests/test_order_summary.py`

GitHub Copilot CLI (docs.github.com, github.com/github/copilot-cli):

- [GH-CMD] https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference
- [GH-PLG] https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference
- [GH-ADD] https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-skills
- [GH-CL] https://github.com/github/copilot-cli/blob/main/changelog.md
- [GH-ACR] https://docs.github.com/en/copilot/how-tos/copilot-cli/use-copilot-cli/agentic-code-review
  (accessed 2026-12-12)
- [GH-CMD] and [GH-CL] accessed again on 2026-12-12 for row 11 (sections "Built-in agents", "Skill locations",
  "Subagent limits"; changelog 1.0.49 and 1.0.125). The page "Built-in skills"
  (https://docs.github.com/en/copilot/reference/github-copilot-app-reference/built-in-skills) covers the Copilot app,
  not the CLI, and lists no review skill.
- [GH-CMD] and [GH-CL] accessed again on 2026-12-25 for row 12 (slash commands, "Built-in agents", skill locations;
  changelog 1.0.17 and 1.0.129)
- [GH-APP-SKILLS] https://docs.github.com/en/copilot/reference/github-copilot-app-reference/built-in-skills (accessed
  2026-12-25)
- [GH-CLEANUP] https://docs.github.com/en/copilot/tutorials/customization-library/custom-agents/cleanup-specialist
  (accessed 2026-12-25)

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
- [CX-REVIEW] https://developers.openai.com/codex/code-review (served at https://learn.chatgpt.com/docs/code-review;
  accessed 2026-12-12)
- [CX-SLASH] https://developers.openai.com/codex/reference/slash-commands (served at
  https://learn.chatgpt.com/docs/reference/slash-commands; accessed 2026-12-12)
- [CX-CLI], [CX-SKILLS], and [CX-SUB] accessed again on 2026-12-12 for row 11 (`codex review`; system skills; "Skills
  inherit from the parent")
- [CX-REVAGENT] https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md and
  `agents/openai.yaml` in the same directory (accessed 2026-12-12)
- [CX-SYSSK] https://github.com/openai/codex/blob/main/codex-rs/skills/src/lib.rs (`SYSTEM_SKILLS_DIR`,
  `install_system_skills`; accessed 2026-12-12)
- [CX-PR33156] https://github.com/openai/codex/pull/33156 ("Run detached reviews as review-agent turns", merged
  2026-07-14; accessed 2026-12-12)
- [CX-HANDLERS] https://github.com/openai/codex/tree/main/codex-rs/core/src/tools/handlers (file names checked;
  accessed 2026-12-12)
- [CX-SKILLS] and [CX-SLASH] accessed again on 2026-12-25 for row 12 (system skills; slash commands)
- [CX-SYSSAMPLES] https://github.com/openai/codex/tree/main/codex-rs/skills/src/assets/samples (directory listing at
  `f8cc658d46`; accessed 2026-12-25)
- [CX-SLASHSRC] https://github.com/openai/codex/blob/main/codex-rs/tui/src/slash_command.rs (at `f8cc658d46`;
  accessed 2026-12-25)

Google Antigravity (antigravity.google, developers.googleblog.com; accessed 2026-12-21):

- [AG-SKILLS] https://antigravity.google/docs/skills
- [AG-DISCOVERY] https://antigravity.google/docs/customization-discovery
- [AG-WF2SKILLS] https://antigravity.google/docs/migration/workflows-to-skills
- [AG-MIG-CLAUDE] https://antigravity.google/docs/migration/claude-code
- [AG-RULES] https://antigravity.google/docs/rules
- [AG-HOOKS] https://antigravity.google/docs/hooks (list of the built-in agent tools, including `ask_question` and
  `invoke_subagent`)
- [AG-GRILL] https://antigravity.google/docs/commands/grill-me
- [AG-HEADLESS] https://antigravity.google/docs/cli/headless
- [AG-SUBAGENTS] https://antigravity.google/docs/subagents
- [AG-CLI-AGENTS] https://antigravity.google/docs/cli/commands/agents
- [AG-PLUGINS] https://antigravity.google/docs/plugins
- [AG-BUILD-PLUGINS] https://antigravity.google/docs/build-plugins
- [AG-CLI-REF] https://antigravity.google/docs/cli/reference
- [AG-SLASH] https://antigravity.google/docs/slash-commands
- [AG-REVIEW-CHANGES] https://antigravity.google/docs/review-changes
- [AG-CHANGELOG] https://antigravity.google/docs/changelog (versions in the table at the top)
- [GDB-TRANSITION] https://developers.googleblog.com/an-important-update-transitioning-gemini-cli-to-antigravity-cli/
  (published 2026-05-19)
- [AG-SLASH], [AG-SKILLS], and [AG-CHANGELOG] accessed again on 2026-12-25 for row 12 (cheat sheet of the built-in
  slash commands; built-in skills; versions)
