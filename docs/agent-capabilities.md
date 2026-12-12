# Agent capabilities: Claude Code, GitHub Copilot CLI, OpenAI Codex CLI

| | |
|---|---|
| Status | Reference for work package A0 (`docs/work-packages.md`). Facts, not decisions. |
| Checked on | 2026-12-06; row 11 (code review) and its §2.1 bullet on 2026-12-12 |
| Versions | Claude Code 2.1.332 (installed locally; `claude plugin … --help` checked). Copilot CLI: newest changelog entry 1.0.121 (2026-12-04), not installed locally. Codex CLI: latest release `rust-v0.174.0` (2026-12-04), prerelease `rust-v0.176.0-alpha.25` (2026-12-06), source read on `main` the same day, not installed locally. Row 11 (2026-12-12): Claude Code 2.1.345 (installed locally); Copilot CLI newest changelog entry 1.0.125 (2026-12-11); Codex CLI latest release `rust-v0.177.3` (2026-12-11), source read on `main` at `640a5d9e24`. |
| Method | Official sources only (vendor docs, vendor GitHub repositories). Every cell below was checked against the cited page on the date above (row 11: on 2026-12-12). None of the doc pages shows a publication date. Row 11 also records one local observation and two scenario runs, marked as such. |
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
| 11 | Code review skill (default for shade-kit-review) | **Skill.** Bundled skill `/code-review`, alias `/review`; "there is no `SKILL.md` file on disk". Model-invocable: "Claude can start `/code-review` on its own"; `skillOverrides` `"code-review": "user-invocable-only"` stops that. In a terminal session it runs "as a forked subagent". **Subagent:** subagents inherit the `Skill` tool (a background subagent keeps it too); the docs say a subagent can "invoke project, user, and plugin skills through the Skill tool". Bundled skills are not named there. Preloading with the `skills` field "draws from the same set of skills Claude can invoke"; only `disable-model-invocation` skills (example: bundled `/verify`) are excluded. A call from inside a subagent is not documented. No built-in code-review agent type (built-ins: Explore, Plan, general-purpose, claude, statusline-setup, claude-code-guide, web-fetch). Local observation, not documentation (2.1.345): the skill list of a subagent started with the Agent tool contains `code-review`. Proven in a scenario run on 2026-12-12 (Claude Code 2.1.345): in scenarios S2 and S3 of `tests/skills/shade-kit-review/evals.json` the subagent that `shade-kit-review` started with the Agent tool invoked `code-review` through the `Skill` tool and wrote the report (result block: `Review skill: code-review (chain step 3)`); the call form of that day had no explicit level. A re-run of S2 the same day with the level guard of spec `skill-review` FR-11 (before the path-target form) showed the guarded call form (`code-review high …`, none of `--fix`, `--comment`, `--post`, `max`, `ultra`), but `code-review` reviewed the session's working directory rather than the scenario repository, so the subagent fell back to chain step 4 (`Review skill: none (template rubric) (chain step 4)`). Not yet proven by a run: that `code-review` with path targets reviews exactly the change set of the target repository, with `.shadekit/` left out, for `uncommitted` and for a `branch-and-uncommitted` change set with committed and uncommitted parts and a deleted file; the A5 walk-through in a top-level session in the target repository must show it. [CC-CRL] [CC-CMD] [CC-SKILLS] [CC-SUB] [local skill listing] [scenario run S2/S3] [scenario re-run S2] | **Agent, not a skill.** `/review [PROMPT]`: "Run the code review agent to analyze changes." Built-in agent `code-review`: "High signal-to-noise code review. Analyzes diffs for bugs, security issues, and logic errors. Will not modify code." (Also agent `security-review` and `/security-review`.) No code-review skill documented: the CLI loads built-in skills "(bundled with CLI)", but the reference names none. **Subagent:** the `task` tool ("Run subagents") starts an agent by type, `task(agent_type=...)` (changelog 1.0.49), so `code-review` can run as the subagent itself. It is one of the "Built-in `explore`, `task`, and `code-review` subagents" that receive no repository instructions (`copilot-instructions.md`, `AGENTS.md`, `CLAUDE.md`). A subagent can start further subagents up to the depth limit (limits table: default 6; `COPILOT_SUBAGENT_MAX_DEPTH`: "default: 4"). `code-review` "never forward[s] a full review to another review agent". [GH-ACR] [GH-CMD] [GH-CL] | **Review mode, plus a skill in the source only.** `/review`: "Start code review mode to review uncommitted changes or compare against a base branch"; presets: base branch, uncommitted changes, a commit, custom instructions. "Codex starts a dedicated reviewer" and does not change the working tree. Non-interactive: `codex review [--uncommitted \| --base \| --commit \| PROMPT]`. The docs name no review skill (system skills: "Includes `skill-creator` and `skill-installer`"). The source embeds the system skill `review-agent` (installed into `CODEX_HOME/skills/.system`, present in `rust-v0.177.3`), added for "detached reviews" in PR #33156: "Use when another agent delegates review of uncommitted changes, a base-branch diff, a commit, or custom review instructions." It sets `allow_implicit_invocation: false`, so only an explicit `$review-agent` loads it. **Subagent:** "Skills inherit from the parent". Whether `$review-agent` in a delegation message counts as an explicit mention: not documented. A model tool that starts review mode: none in the docs, none among the tool handlers in the source. [CX-REVIEW] [CX-SLASH] [CX-CLI] [CX-SKILLS] [CX-SUB] [CX-REVAGENT] [CX-SYSSK] [CX-PR33156] [CX-HANDLERS] |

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
