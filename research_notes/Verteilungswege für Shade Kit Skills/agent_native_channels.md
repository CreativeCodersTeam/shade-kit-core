# Agent-native distribution channels for SHADE Kit skills (Claude Code, Copilot CLI, Codex CLI, Google Antigravity, Agent Skills standard)

Research date: 2026-12-21. Every bullet under "Cited Findings" was read on the cited official page on that date
(**FACT** = checked against that page; the docs pages carry no publication dates). Older facts from the repo's own
`docs/agent-capabilities.md` (checked 2026-12-06 / 2026-12-21) are cited as such where they were not re-read.
"Inferences" are my judgments for SHADE Kit, including the "biggest advantage / strongest counterargument" per mechanism.
SHADE Kit constraints used for the judgments: one skill source `skills/<name>/SKILL.md`; skills call the `shade-kit` CLI
(dotnet tool or single-file binary per OS) with `--json` and check contract `1`, so skill version and CLI version are
coupled; P7 (no commits/pushes); planned `shade-kit install`/`update` at user level from the tag `v<SemVer>` matching the
CLI version.

## 1. Claude Code: every official way to get skills onto a machine or into a repo

### Takeaway
Claude Code has the richest channel set: plain skill folders (user, project, nested, `--add-dir`, enterprise-managed),
plugins from git/URL/local/npm/archive/**command** marketplaces with tag/SHA pinning, user/project/local scopes,
managed `extraKnownMarketplaces` + `enabledPlugins` for fleets, seed directories for offline/CI, and claude.ai sync.
Two plugin features fit SHADE Kit unusually well: a plugin `bin/` directory is put on the Bash tool's PATH, and a
`command` plugin source lets a locally installed tool (i.e. `shade-kit`) print the plugin directory, so skills always
match the installed CLI.

### Cited Findings
**Plain skill directories**
- Locations: Enterprise = `.claude/skills/<skill-name>/SKILL.md` in the managed settings directory; Personal =
  `~/.claude/skills/<skill-name>/SKILL.md` ("All your projects on this machine"); Project = `.claude/skills/...`
  ("Commit it so your team gets it too"); Nested `<subdir>/.claude/skills/`; `--add-dir` directories; Plugin
  `<plugin>/skills/<skill-name>/SKILL.md` ("as `/plugin-name:skill-name`"); claude.ai account skills (Cowork, cloud, and
  terminal sessions signed in with that account) — [CC Skills](https://code.claude.com/docs/en/skills)
- Precedence: "Enterprise over personal, and personal over project"; plugin skills never collide because they are
  namespaced `/plugin-name:skill-name` — [CC Skills](https://code.claude.com/docs/en/skills)
- Project skills load from `.claude/skills/` in the start directory and every parent up to the repo root — [CC Skills](https://code.claude.com/docs/en/skills)
- Live reload: "Claude Code watches skill directories for file changes ... picks up the change within the current
  session. If a new skill doesn't appear, run `/reload-skills`." — [CC Skills](https://code.claude.com/docs/en/skills)
- "Claude Code skills follow the Agent Skills open standard ... Claude Code extends the standard" — [CC Skills](https://code.claude.com/docs/en/skills)
- `~/.agents/skills` / `.agents/skills`: not mentioned on the skills page, and a docs-site search for `.agents/skills`
  returned no Claude Code page that reads it — [CC Skills](https://code.claude.com/docs/en/skills); [CC docs search](https://code.claude.com/docs/.well-known/search?q=.agents/skills%20directory%20Agent%20Plugins%20root%20plugin.json)
- A folder under `~/.claude/skills/` or `.claude/skills/` that carries `.claude-plugin/plugin.json` loads as a whole
  "skills-directory plugin" (`<name>@skills-dir`), without any marketplace; a plain `SKILL.md` without that manifest is a
  plain skill — [CC Plugin loading](https://code.claude.com/docs/en/plugins/loading.md); [CC Org plugins](https://code.claude.com/docs/en/plugins/org.md)

**Plugins and marketplaces**
- Manifest `.claude-plugin/plugin.json` is optional; `name` is the only required key; skills from `skills/` — [CC Manifest reference](https://code.claude.com/docs/en/plugins-reference)
- **Executables:** "`bin/` — Files here are on the Bash tool's `PATH` while the plugin is enabled, so Claude runs them as
  bare commands. claude.ai and Cowork don't install a plugin that has this directory" — [CC Manifest reference](https://code.claude.com/docs/en/plugins-reference);
  explorer text: "`bin/` is how a plugin ships a command-line tool ... so Claude, or a skill's instructions, can run the
  tool by name without the user installing anything" — [CC Plugin components](https://code.claude.com/docs/en/plugins/components#explore-the-plugin-directory)
- A plugin can also ship hooks (`hooks/hooks.json`), MCP servers (`.mcp.json`, inline, or `.mcpb` bundles), LSP servers,
  agents, monitors, output styles, workflows, `userConfig` — [CC Manifest reference](https://code.claude.com/docs/en/plugins-reference)
- `${CLAUDE_PLUGIN_ROOT}` = "Absolute path of the plugin's installed version" (changes with every update);
  `${CLAUDE_PLUGIN_DATA}` = `~/.claude/plugins/data/<id>/`, kept across updates. These variables "aren't present in the
  environment of commands Claude runs through the Bash tool"; in skill Markdown the `${...}` reference is substituted
  inline — [CC Manifest reference](https://code.claude.com/docs/en/plugins-reference)
- `engines.claude-code` semver range (needs v2.1.323+); `dependencies` on other plugins — [CC Manifest reference](https://code.claude.com/docs/en/plugins-reference)
- Marketplace sources for `/plugin marketplace add` / `claude plugin marketplace add`: GitHub `owner/repo` ("Add `#ref`
  to pin a branch or tag", e.g. `your-org/plugins#v1.2.0`), any git URL `#ref`, local dir/file, hosted
  `marketplace.json` URL — [CC Install plugins](https://code.claude.com/docs/en/discover-plugins)
- Plugin sources in `marketplace.json`: relative path, `github` (`repo`, optional `ref`, `sha`), `git-subdir`, `url`,
  `archive` (HTTPS zip, optional `sha256` pin), `npm`, `command` — [CC Create marketplace](https://code.claude.com/docs/en/plugin-marketplaces); [CC Marketplace reference](https://code.claude.com/docs/en/plugins/marketplace-reference.md)
- **`command` source:** "Use a `command` source when a tool installed on the user's machine produces the plugin
  directory ... Claude Code runs the command when the user installs or updates the plugin, and again once per session";
  the command "prints the plugin directory's absolute path as one line and exits 0"; runs via `sh`, or `cmd.exe` on
  Windows, from the home directory; `mode: copy` (default; version = hash of copied files) or `link` ("Not on Windows:
  Claude Code refuses to install a link-mode plugin on Windows"); copy mode limit 256 MiB / 20,000 entries; admins can
  block it with `disableCommandPluginSources`; install from a script needs `--yes` to accept the command — [CC Marketplace reference](https://code.claude.com/docs/en/plugins/marketplace-reference.md); [CC Install plugins](https://code.claude.com/docs/en/discover-plugins)
- Command sources bypass `DISABLE_AUTOUPDATER`: "Claude Code re-runs each enabled one's command every session and
  installs the output when it changed" — [CC Org plugins](https://code.claude.com/docs/en/plugins/org.md); [CC Plugin loading](https://code.claude.com/docs/en/plugins/loading.md)
- One-step install: `claude plugin install deploy-helper --marketplace your-org/plugins` (v2.1.292+); direct
  `/plugin install your-org/deploy-helper` from a git address (v2.1.337+, user scope, no confirmation) — [CC Install plugins](https://code.claude.com/docs/en/discover-plugins)
- Scopes: user (`~/.claude/settings.json`), project (`.claude/settings.json`, committed; "doesn't download it to their
  machines. Each collaborator also runs `claude plugin install <name>@<marketplace> --scope project` once per clone"),
  local (`.claude/settings.local.json`) — [CC Install plugins](https://code.claude.com/docs/en/discover-plugins)
- Repository `extraKnownMarketplaces` applies only after the workspace-trust dialog — [CC Org plugins](https://code.claude.com/docs/en/plugins/org.md)
- Private marketplaces: cloned with the user's existing git credentials, never prompts — [CC Install plugins](https://code.claude.com/docs/en/discover-plugins)
- Cache: `~/.claude/plugins/cache/<marketplace>/<plugin>/<version>/`; old versions removed after 14 days — [CC Plugin loading](https://code.claude.com/docs/en/plugins/loading.md)

**Versioning and updates**
- Version resolution: manifest `version` > marketplace entry `version` > source-derived (github/url/git-subdir: 12-char
  commit SHA; archive: SHA-256; npm: `unknown`). "a manifest that pins `"version": "1.0.0"` keeps every user on the
  cached copy until its author changes the string, however many commits they push" — [CC Plugin loading](https://code.claude.com/docs/en/plugins/loading.md)
- Auto-update defaults: on for official Anthropic marketplaces and claude.ai marketplaces, "off for most other
  marketplaces, including ... third-party marketplaces"; users toggle per marketplace in `/plugin`; managed
  `extraKnownMarketplaces.<name>.autoUpdate` fixes it; runs after a random delay of up to 10 min in interactive
  sessions; new version loads after `/reload-plugins` or restart — [CC Install plugins](https://code.claude.com/docs/en/discover-plugins); [CC Plugin loading](https://code.claude.com/docs/en/plugins/loading.md)
- "There's no command that updates every plugin at once"; `claude plugin update <plugin>@<marketplace>`;
  `claude plugin marketplace update` without a name refreshes listings but "leaves your installed plugins at their
  current versions" — [CC Install plugins](https://code.claude.com/docs/en/discover-plugins)

**Official directory, org and offline**
- Anthropic's official marketplace `claude-plugins-official` is auto-registered on the first interactive terminal
  session (not for `-p`/fresh scripted machines); plugins can be submitted to "Anthropic's directory"; web catalog
  claude.com/marketplace — [CC Install plugins](https://code.claude.com/docs/en/discover-plugins); [CC Create marketplace](https://code.claude.com/docs/en/plugin-marketplaces)
- Reserved names: plugin names starting `claude-`, `anthropic-` etc. fail `claude plugin validate`; many marketplace
  names are reserved — [CC Manifest reference](https://code.claude.com/docs/en/plugins-reference); [CC Marketplace reference](https://code.claude.com/docs/en/plugins/marketplace-reference.md)
- Fleet: managed settings (claude.ai admin console, MDM plist/registry, or `managed-settings.json`) with
  `extraKnownMarketplaces` + `enabledPlugins` install and force-enable plugins at next session; allowlist
  `strictKnownMarketplaces`, `blockedMarketplaces`, `strictPluginOnlyCustomization`, `disableSideloadFlags`,
  `disableCommandPluginSources` — [CC Org plugins](https://code.claude.com/docs/en/plugins/org.md)
- Offline/CI: build a seed with `CLAUDE_CODE_PLUGIN_CACHE_DIR=/opt/claude-seed claude plugin install ...`, run with
  `CLAUDE_CODE_PLUGIN_SEED_DIR`; seeds are read-only, auto-update forced off; fully offline fleets combine seeds with
  `directory`/`file` marketplaces on a shared mount and `CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC=1` — [CC Org plugins](https://code.claude.com/docs/en/plugins/org.md)
- Release channels = two marketplaces pointing at different refs — [CC Org plugins](https://code.claude.com/docs/en/plugins/org.md)
- claude.ai sync: plugins/skills turned on for a claude.ai account (or by the org) sync into terminal sessions as
  `<name>@synced` (v2.1.273+), only when signed in with a claude.ai account (not with API keys/`apiKeyHelper`) — [CC Plugin loading](https://code.claude.com/docs/en/plugins/loading.md)
- Claude API: `POST /v1/skills` uploads a custom skill (a single top-level directory with `SKILL.md`), private to the
  API workspace — [Claude API Create Skill](https://platform.claude.com/docs/en/api/beta/skills/create)
- Windows: substituted plugin paths use forward slashes (`C:/Users/...`) except in exec-form or PowerShell hooks;
  PowerShell is the default hook shell when Git Bash is absent; component paths with backslashes don't load on
  macOS/Linux — [CC Manifest reference](https://code.claude.com/docs/en/plugins-reference); [CC Plugin loading](https://code.claude.com/docs/en/plugins/loading.md)

### Inferences
- **Mechanism A — copy into `~/.claude/skills/<name>/` (what `shade-kit install` would do today).** Advantage: no
  namespace, so the call form stays `/shade-kit-new` exactly as the skills document it; full control of the version
  (copy the tag that matches the CLI). Counterargument: no update channel at all; the kit must own update, removal,
  and drift detection itself, and enterprise `strictPluginOnlyCustomization` (skills) blocks user skills.
- **Mechanism B — git marketplace pinned to `v<SemVer>` (`claude plugin marketplace add owner/repo#vX.Y.Z`).**
  Advantage: native install/uninstall/list with `--json`, reaches fleets via managed `extraKnownMarketplaces`.
  Counterargument: skills become `/shade-kit:shade-kit-new` (namespace), and moving to a new tag means re-adding the
  marketplace — the auto-update channel works against the CLI-coupling (an auto-updated plugin can outrun the CLI).
- **Mechanism C — `command` plugin source (`"command": "shade-kit agent-plugin-path"`).** Advantage: the only official
  channel anywhere that makes the CLI itself the source of truth: Claude Code re-runs it every session, so skills
  follow the installed CLI version automatically, and copy mode works on Windows. Counterargument: Claude Code only;
  trust prompt/`--yes` on install, admins can disable command sources, and the CLI must expose a path command and keep
  the skill files on disk (embedded resources would need extraction).
- **Mechanism D — plugin with `bin/shade-kit`.** Advantage: removes the separate CLI install for Claude Code users
  (skills can call `shade-kit` by name). Counterargument: a .NET single-file binary is per-RID, so the plugin must carry
  several large binaries or one per OS-specific plugin; claude.ai/Cowork refuse plugins with `bin/`; and the binary
  would be on PATH only inside Claude Code, not for Copilot/Codex/Antigravity or the human's shell.
- **Mechanism E — project scope (`.claude/skills/` committed or `enabledPlugins` in `.claude/settings.json`).**
  Advantage: team-wide pinning per repository. Counterargument: violates concept §8 "nothing is installed into a
  repository" and P7-adjacent (repo writes); still needs per-clone install for marketplace plugins.
- **Mechanism F — Anthropic directory / claude.ai sync / API upload.** Advantage: discovery and zero-setup for claude.ai
  users. Counterargument: those surfaces run in sandboxes without the `shade-kit` CLI and git repo context, and `bin/`
  plugins are refused there, so SHADE Kit skills would fail their start check.

### Gaps
- Whether Claude Code reads a root `plugin.json` (Agent Plugins schema) or `.agents/skills`: not documented; docs search found nothing.
- Per-OS variants of `bin/` content or a per-platform plugin selection: not documented.
- Windows behaviour of `bin/` on PATH (Git Bash vs PowerShell, `.exe` resolution): not documented on the pages read.
- Size/download limits for `archive` sources were linked but not read.

## 2. GitHub Copilot CLI (and VS Code agent skills)

### Takeaway
Copilot CLI reads user skills from `~/.copilot/skills` and the shared `~/.agents/skills` (not `~/.claude/skills`),
project skills from `.github/skills`, `.agents/skills`, `.claude/skills`; it has its own plugin system that also reads
`.claude-plugin/marketplace.json` and `.claude-plugin/plugin.json`, supports direct `OWNER/REPO` installs, `#ref`/`sha`
pinning, `update --all`, and enterprise-managed plugin policy. `gh skill` (GitHub CLI) is an official cross-agent skill
installer with tag pinning.

### Cited Findings
- Skill locations: project `.github/skills`, `.claude/skills`, `.agents/skills`; personal `~/.copilot/skills` or
  `~/.agents/skills`; `~/.claude/skills` not mentioned — [GH Add skills](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-skills);
  the CLI reference says `~/.claude/skills/` is not read (repo note, checked 2026-12-06) — [GH CLI command reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference)
- Shell commands `copilot skill list | add <FILE|URL|DIRECTORY> | remove | disable | enable`; in session `/skills add
  SKILL-DIRECTORY`, `/skills reload` — [GH Add skills](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-skills)
- "You can also use `gh skill` in GitHub CLI to search for, install, update, and publish agent skills." — [GH Add skills](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-skills)
- Plugin manifests: root `plugin.json` in the Agent Plugins schema (only when `$schema` is the exact v1.0.0 or v1.1.0
  URL) takes precedence; legacy `.plugin/plugin.json`, `plugin.json`, `.github/plugin/plugin.json`,
  `.claude-plugin/plugin.json` — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference)
- Plugin contents: Agent Plugins 1.0 portable = `skills/` + `mcp.json`; Copilot-specific under `com.github.copilot/`
  agents, commands, rules, hooks, LSP; no `bin/` directory documented (bundled scripts only via `${PLUGIN_ROOT}` in
  MCP/LSP launchers) — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference)
- Install specs: `plugin@marketplace`, `OWNER/REPO`, `OWNER/REPO:PATH`, git URL, local path; stored in
  `~/.copilot/installed-plugins/MARKETPLACE/PLUGIN-NAME` or `.../_direct/SOURCE-ID/` — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference)
- `marketplace.json` looked up at `marketplace.json`, `.plugin/`, `.github/plugin/`, `.claude-plugin/`; entries with
  `github` (`repo`, `ref`, `sha`, `path`) or `url` sources; marketplace add `owner/repo#ref`; "Pin to a `sha` for
  reproducible installs" — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference)
- Updates: `copilot plugin update NAME` / `--all`; `awesome-copilot` (built-in, non-removable default marketplace)
  plugins auto-update per session in trusted dirs; third-party marketplaces opt in with `autoUpdate: true` in user or
  managed `extraKnownMarketplaces`; "A repository-level `autoUpdate` setting is ignored"; skipped in CI;
  `COPILOT_AUTO_UPDATE=false` — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference)
- `github/copilot-plugins` is no longer a default marketplace — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference)
- Precedence: "The plugin cannot override project-level or personal configurations" (first-found-wins for skills) — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference)
- Call form: plugin skills keep `/<name>`; plugin-qualified only on name clashes (repo note 2026-12-06) — [GH CLI command reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference)
- Enterprise: `managed-settings.json` with `extraKnownMarketplaces`, `enabledPlugins` (require/block),
  `strictKnownMarketplaces`, `strictPluginOnlyCustomization`; repository defaults in `.github/copilot/settings.json` — [GH Manage plugin marketplaces](https://docs.github.com/en/copilot/how-tos/administer-copilot/manage-for-enterprise/use-managed-settings/manage-plugin-marketplaces-and-plugins)
- Timeline (changelogs): enterprise-managed plugins in Copilot CLI public preview 2026-05-06 — [GitHub changelog](https://github.blog/changelog/2026-05-06-enterprise-managed-plugins-in-github-copilot-cli-are-now-in-public-preview/);
  `strictKnownMarketplaces` 2026-06-25 — [GitHub changelog](https://github.blog/changelog/2026-06-25-enterprise-managed-settings-now-support-strictknownmarketplaces-in-vs-code-and-the-cli/);
  managed-settings.json GA 2026-07-01 — [GitHub changelog](https://github.blog/changelog/2026-07-01-enterprise-managed-settings-json-is-generally-available/);
  repository plugin defaults and enterprise plugin controls GA 2026-10-28 — [GitHub changelog](https://github.blog/changelog/2026-10-28-repository-plugin-defaults-and-enterprise-plugin-controls-generally-available)
  (titles only read via search; the file path `.github-private` → `copilot/managed-settings.json` comes from search
  snippets, unverified on the docs page)
- Windows: only LSP guidance (`powershell` field, `pwsh -c`) documented — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference)
- VS Code (Copilot) skill locations: workspace `.github/skills/`, `.claude/skills/`, `.agents/skills/`; user
  `~/.copilot/skills/`, `~/.claude/skills/`, `~/.agents/skills/` (per harness); extensions contribute skills via the
  `chatSkills` contribution point in `package.json`; `chat.agentSkillsLocations` deprecated — [VS Code Agent Skills reference](https://code.visualstudio.com/docs/agents/reference/agent-skills-reference)

**`gh skill` (GitHub CLI, cross-agent)**
- `gh skill install <repository> [<skill[@version]>]`; `--agent` values include `github-copilot`, `claude-code`,
  `codex`, `antigravity`, `antigravity-cli`, `gemini-cli` and ~45 more; `--scope project|user` (default `project`);
  `--pin <tag-or-sha>` or `skill@vX.Y.Z`; without a version it uses "the latest tagged release, falling back to the
  default branch HEAD"; `--dir` overrides; `--from-local`; `--allow-hidden-dirs` — [gh skill install manual](https://cli.github.com/manual/gh_skill_install)
- At project scope, Copilot, Codex, Gemini CLI, Antigravity and others "share `.agents/skills`" — [gh skill install manual](https://cli.github.com/manual/gh_skill_install)
- "Installed skills get source-tracking metadata injected into their frontmatter", used by `gh skill update` — [gh skill install manual](https://cli.github.com/manual/gh_skill_install)
- Announced 2026-04-16, needs GitHub CLI v2.90.0+ — [GitHub changelog](https://github.blog/changelog/2026-04-16-manage-agent-skills-with-github-cli/)

### Inferences
- **Copy into `~/.agents/skills/` (covers Copilot CLI and Codex at once).** Advantage: no namespace, no plugin system,
  one directory for two agents. Counterargument: no update/version tracking; collides with whatever other tools
  (e.g. `gh skill --scope user`) put there.
- **Copilot plugin from the same repo (`copilot plugin marketplace add owner/repo#vX.Y.Z`).** Advantage: Copilot reads
  `.claude-plugin/marketplace.json`, so one marketplace file can serve Claude Code and Copilot. Counterargument: no
  `--json` on install (repo note), no scope option, and plugin skills lose to personal/project skills of the same name.
- **`gh skill install owner/shade-kit-core --pin vX.Y.Z --agent ... --scope user`.** Advantage: an official,
  cross-agent installer that already handles tag pinning and per-agent paths for all four target agents.
  Counterargument: an extra dependency (gh ≥ 2.90), defaults to project scope (against §8), and it rewrites the
  SKILL.md frontmatter (the repo's skill tests check skill text; injected metadata changes the installed copy).
- **Enterprise managed plugins.** Advantage: org admins can require SHADE Kit for every licensed seat. Counterargument:
  needs Copilot Business/Enterprise and admin buy-in; does not install the CLI.

### Gaps
- `--json` on `copilot plugin install` and a ref on direct `copilot plugin install OWNER/REPO`: not documented.
- `gh skill` user-scope target paths per agent and its preview status: not stated on the manual page.
- Exact managed-settings file location for Copilot (search snippets only).

## 3. OpenAI Codex CLI

### Takeaway
Codex's documented skill roots are repo `.agents/skills` (cwd up to repo root), user `$HOME/.agents/skills`, admin
`/etc/codex/skills`, and bundled system skills (`skill-creator`, `skill-installer`). OpenAI says plugins are the way to
distribute skills; plugins come from marketplaces (`.agents/plugins/marketplace.json`, `~/.agents/plugins/...`, or the
legacy `.claude-plugin/marketplace.json`) with `--ref` pinning, plus a "universal plugin directory shared by ChatGPT and
Codex".

### Cited Findings
- Skill roots: REPO `$CWD/.agents/skills`, parents, `$REPO_ROOT/.agents/skills`; USER `$HOME/.agents/skills`; ADMIN
  `/etc/codex/skills`; SYSTEM bundled ("Includes `skill-creator` and `skill-installer`") — [Codex Build skills](https://learn.chatgpt.com/docs/build-skills) (redirect target of developers.openai.com/codex/skills)
- "Codex supports symlinked skill folders and follows the symlink target" — [Codex Build skills](https://learn.chatgpt.com/docs/build-skills)
- Change detection: "Codex detects skill changes automatically"; restart if a new skill does not appear — [Codex Build skills](https://learn.chatgpt.com/docs/build-skills)
- Disable: `[[skills.config]]` with `path` or `name` and `enabled = false` in `~/.codex/config.toml` — [Codex Build skills](https://learn.chatgpt.com/docs/build-skills)
- Since Codex CLI 0.176.0 the initial skill list includes only names and locations (descriptions omitted) by default — [Codex Build skills](https://learn.chatgpt.com/docs/build-skills)
- Distribution guidance: `$skill-installer` is for "local setup and experimentation"; "prefer plugins for reusable
  distribution" — [Codex Build skills](https://learn.chatgpt.com/docs/build-skills)
- `skill-installer` installs from `openai/skills` `.curated` / `.experimental` or other GitHub repo paths/URLs (incl.
  private) "into `$CODEX_HOME/skills/<skill-name>` (defaults to `~/.codex/skills`)" — [skill-installer SKILL.md](https://raw.githubusercontent.com/openai/codex/main/codex-rs/skills/src/assets/samples/skill-installer/SKILL.md);
  conflict: the Codex source marks `$CODEX_HOME/skills` as deprecated but still scanned (repo note 2026-12-06) — [Codex host_roots.rs](https://github.com/openai/codex/blob/main/codex-rs/ext/skills/src/host_roots.rs)
- Plugin manifest: root `plugin.json` (portable, Agent Plugins) or fallback `.codex-plugin/plugin.json`; contents
  `skills/`, `mcp.json`, apps (`.app.json`), hooks (`hooks/hooks.json`, "only for plugins installed manually in Codex
  desktop"), assets/scripts; no `bin/` described — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins)
- Marketplaces: `$REPO_ROOT/.agents/plugins/marketplace.json`, `$REPO_ROOT/.claude-plugin/marketplace.json`
  (legacy-compatible), `~/.agents/plugins/marketplace.json`; entry `policy.installation` = `AVAILABLE`,
  `INSTALLED_BY_DEFAULT`, `NOT_AVAILABLE`; sources `local`, `url`, `git-subdir` (`ref`/`sha`), `npm` — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins)
- Install location `~/.codex/plugins/cache/$MARKETPLACE_NAME/$PLUGIN_NAME/$VERSION/`; refresh with
  `codex plugin marketplace upgrade [name]` — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins)
- CLI: `codex plugin marketplace add <source> [--ref REF] [--sparse PATH] [--json]`, `codex plugin add
  <plugin[@marketplace]> [--json]`, `list --json`, `remove`; no `codex plugin update`; `codex plugin add` has no ref
  option (repo note 2026-12-06) — [Codex CLI reference](https://developers.openai.com/codex/cli/reference)
- Official directory: "Public plugins are published once to the universal plugin directory shared by ChatGPT and
  Codex" via a submission portal; "Plugins with lifecycle hooks are not eligible for the public directory" — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins)
- Admin: marketplaces in system or cloud-managed configuration; `features.plugin_sharing = false` in
  `requirements.toml`; workspace publishing for admins; project `.codex/config.toml` only in trusted projects — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins)
- Windows: no Windows-specific guidance on the plugin page — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins)

### Inferences
- **Copy into `~/.agents/skills/`.** Advantage: Codex's primary user root, shared with Copilot CLI and Antigravity
  App/CLI, call form stays `$shade-kit-new`. Counterargument: no version tracking; the per-skill
  `agents/openai.yaml` (to block implicit invocation for P1) would have to ship inside the shared skill folder.
- **Codex marketplace from the same repo (`codex plugin marketplace add owner/repo --ref vX.Y.Z`).** Advantage:
  `--json` on add/install/list and tag pinning, reads the legacy `.claude-plugin/marketplace.json`. Counterargument:
  no `plugin update`; moving to a new tag needs remove + add; plugin-skill call syntax undocumented.
- **`$skill-installer`.** Advantage: built into every Codex, accepts any GitHub repo path. Counterargument: OpenAI calls
  it "local setup and experimentation", it is model-driven (not scriptable/deterministic), and it writes to the
  deprecated `$CODEX_HOME/skills` root.
- **Admin `/etc/codex/skills` / managed marketplaces.** Advantage: system-wide for shared machines. Counterargument:
  needs root/admin and is Unix-path-specific (no documented Windows equivalent).
- **Universal ChatGPT/Codex plugin directory.** Advantage: discovery. Counterargument: ChatGPT surfaces cannot run the
  local `shade-kit` CLI, and review/listing is outside the kit's release cadence.

### Gaps
- Windows equivalent of `/etc/codex/skills`: not documented.
- How a user calls a plugin-provided skill in Codex (namespace): not documented.
- Whether Codex auto-updates plugins: not documented beyond manual `marketplace upgrade`.

## 4. Google Antigravity (App, CLI `agy`, standalone IDE) and the Gemini CLI relation

### Takeaway
Antigravity reads workspace `.agents/skills` (legacy `.agent/skills`), user `~/.gemini/config/skills` and the shared
`~/.agents/skills` (App and CLI), plus CLI-only `~/.gemini/antigravity-cli/skills` and `~/.gemini/skills`; the standalone
IDE reads only `.agents/skills` and `~/.gemini/config/skills` (legacy `~/.gemini/antigravity/skills`). Plugins install via
`agy plugin install` from the two Google marketplaces, a GitHub URL, or a local path — no ref/tag, no third-party
marketplace file, no update command. Gemini CLI is being replaced by the Antigravity CLI; its extensions become
Antigravity plugins.

### Cited Findings
- Skill locations as above; extra directories via `.agents/skills.json` or `~/.gemini/config/skills.json`;
  "Global skills in `~/.gemini/config/skills/` take precedence over skills with the same name in `~/.agents/skills/`";
  versioned folders `<package>/<version>/SKILL.md` resolve to the `stable` channel or the highest SemVer; CLI `/skills
  reload`; remote sessions load repo skills and skills uploaded under Customizations > Skills — [Antigravity Skills](https://antigravity.google/docs/skills)
- Standalone IDE reads only `.agents/skills/` and `~/.gemini/config/skills/` (legacy `~/.gemini/antigravity/skills/`)
  (repo note 2026-12-21) — [Antigravity Customization discovery](https://antigravity.google/docs/customization-discovery)
- `agy plugin install <name>` (defaults to `antigravity-plugins-official`; also `@antigravity-plugins-partners`),
  `agy plugin install https://github.com/<owner>/<repo>`, `agy plugin install </path>`; marketplace installs need an
  `agy` sign-in; CLI installs to `~/.gemini/config/plugins/<plugin_name>/`; App/IDE workspace `.agents/plugins/`, global
  `~/.gemini/config/plugins/`; refs/tags not covered; third-party marketplaces not mentioned; "plugins installed in the
  App are automatically updated"; `agy plugin import [gemini|claude]` imports `~/.gemini/extensions/` or
  `~/.claude/plugins/` — [Antigravity Plugins](https://antigravity.google/docs/plugins)
- Plugin contents: skills, MCP servers, agents/subagents, rules, hooks, sidecars (App only); no `bin/` — [Antigravity Plugins](https://antigravity.google/docs/plugins);
  helper executables go in `scripts/` "so they retain `0755` permissions in Marketplace bundles" — [Antigravity Build plugins](https://antigravity.google/docs/build-plugins)
- Build: `plugin.json` required (`name`); Marketplace also requires `displayName`, `description`, `version`, `logo`,
  `author`; "Increment on every release so installed clients detect updates"; installed plugins live in a read-only
  directory "replaced when the plugin updates"; `.antigravity-plugin/plugin.json` takes precedence for multi-provider
  repos that also ship `.claude-plugin/plugin.json`; distribute "from a GitHub repository, or submit it to the
  Antigravity Marketplace" via a partner intake form; Windows tip: prefer remote HTTPS MCP or Node.js scripts — [Antigravity Build plugins](https://antigravity.google/docs/build-plugins)
- Gemini CLI transition (published 2026-05-19): Antigravity CLI keeps "Agent Skills, Hooks, Subagents, and Extensions
  (now as Antigravity plugins)"; from 2026-06-18 Gemini CLI no longer serves Google AI Pro, Ultra, and free users (repo
  note) — [Google Developers Blog](https://developers.googleblog.com/an-important-update-transitioning-gemini-cli-to-antigravity-cli/)

### Inferences
- **Copy into `~/.agents/skills/` + `~/.gemini/config/skills/`.** Advantage: no namespace and no sign-in; with the
  second path it also reaches the standalone IDE. Counterargument: the kit must manage two targets for one agent, and
  `~/.gemini/config/skills` shadows `~/.agents/skills` if an older copy remains.
- **Versioned skill folders (`<package>/<version>/SKILL.md`).** Advantage: an official Antigravity-only way to keep
  several SHADE Kit versions side by side and pick by SemVer/`stable`. Counterargument: no other agent understands this
  layout, so it breaks the "one source, same layout" rule.
- **`agy plugin install https://github.com/<owner>/<repo>`.** Advantage: one command, no marketplace needed.
  Counterargument: no ref/tag, so it cannot honour "skills from the tag that matches the CLI"; the workaround is for
  `shade-kit` to fetch/extract the tag and run `agy plugin install <local path>`.
- **Antigravity Marketplace / `gemini extensions install`.** Advantage: discovery. Counterargument: partner intake form
  only; Gemini CLI is being retired, so extensions are not a forward channel.

### Gaps
- Ref/tag on `agy plugin install <github-url>`, an `agy plugin update` command, enterprise/admin-managed skills: not documented.
- Windows path for `~/.gemini/config` (only `~\` expansion in manifests mentioned).

## 5. Agent Skills standard, Agent Plugins standard, and shared directories

### Takeaway
agentskills.io defines only the skill folder format; it recommends (does not mandate) scanning `.agents/skills/` at
project and user level for cross-client interoperability and defines no packaging or registry. Agent Plugins 1.0.0
(published 2026-08-06) packages skills + MCP servers portably but "defines no install mechanism, no distribution
protocol". No single directory is documented for all four agents: `~/.agents/skills` is read by Copilot CLI, Codex,
and Antigravity App/CLI, but not (documented) by Claude Code or the standalone Antigravity IDE.

### Cited Findings
- Spec frontmatter: `name` (1–64 chars, lowercase/digits/hyphens, "Must match the parent directory name"),
  `description` (≤1024), optional `license`, `compatibility` (≤500), `metadata` (string map, e.g. `version`),
  `allowed-tools` (experimental); optional `scripts/`, `references/`, `assets/`; validator `skills-ref validate` — [Agent Skills Specification](https://agentskills.io/specification)
- Client guide: scan project and user scope, client-specific dir plus `.agents/skills/`; "The `.agents/skills/` paths
  have emerged as a widely-adopted convention for cross-client skill sharing. While the Agent Skills specification does
  not mandate where skill directories live"; "Some implementations also scan `.claude/skills/`"; "project-level skills
  override user-level skills"; gate project skills on trust; cloud agents need "an API, a remote registry, or bundled
  assets" — [Agent Skills client implementation](https://agentskills.io/client-implementation/adding-skills-support.md)
- The agentskills.io site index has no page on packaging, distribution, or a registry — [agentskills.io llms.txt](https://agentskills.io/llms.txt)
- Agent Plugins 1.0.0: "an open, vendor-neutral specification for packaging Agent Skills and MCP servers into portable
  plugins"; published 2026-08-06 by a TSC with Amazon, Cursor, Microsoft, OpenAI, Vercel (Google joining); "defines no
  install mechanism, no distribution protocol" — [Google Developers Blog](https://developers.googleblog.com/agent-plugins-package-your-skills-tools-and-more/)
- Agent Plugins adoption: Copilot CLI (root `plugin.json` v1.0.0/1.1.0) — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference);
  Codex (root `plugin.json` "portable entry point") — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins);
  Antigravity (1.0.0 from App v2.29.0, 1.1.0 from App v2.39.0, repo note) — [Antigravity Build plugins](https://antigravity.google/docs/build-plugins);
  Claude Code: only `.claude-plugin/plugin.json` documented — [CC Manifest reference](https://code.claude.com/docs/en/plugins-reference)
- Shared-directory matrix (user level): `~/.agents/skills` — Copilot CLI yes [GH Add skills](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-skills),
  Codex yes [Codex Build skills](https://learn.chatgpt.com/docs/build-skills), Antigravity App/CLI yes [Antigravity Skills](https://antigravity.google/docs/skills),
  Claude Code not documented [CC Skills](https://code.claude.com/docs/en/skills). `~/.claude/skills` — Claude Code yes, VS Code Claude harness yes
  [VS Code reference](https://code.visualstudio.com/docs/agents/reference/agent-skills-reference), Copilot CLI no, Codex/Antigravity not documented.
- Shared marketplace file: `.claude-plugin/marketplace.json` is read by Claude Code, Copilot CLI ("checked in this
  order ... `.claude-plugin/marketplace.json`") and Codex ("legacy-compatible"); Antigravity documents none — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference); [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins); [Antigravity Plugins](https://antigravity.google/docs/plugins)

### Inferences
- Minimal user-level file set that reaches all four CLIs without plugins: `~/.agents/skills/<name>` (Copilot, Codex,
  Antigravity App/CLI) + `~/.claude/skills/<name>` (Claude Code) + `~/.gemini/config/skills/<name>` only if the
  standalone Antigravity IDE matters. Advantage: no namespace anywhere, identical call forms, no sign-in, works offline
  from the release archive. Counterargument: the kit becomes its own package manager (version stamp, update,
  uninstall, conflict with other installers like `gh skill`), and the duplicate copies in `~/.agents/skills` and
  `~/.claude/skills` may both appear in agents that read both (VS Code Local sessions; Copilot reads `.claude/skills` at
  project level).
- A symlink from one location to the other would avoid duplicate files (Codex documents symlink support), but symlink
  creation on Windows needs developer mode/admin — unverified for the other agents.
- One repository can carry `.claude-plugin/marketplace.json` + `.claude-plugin/plugin.json` (Claude, Copilot legacy) +
  root `plugin.json` Agent Plugins (Copilot, Codex, Antigravity) + `.antigravity-plugin/plugin.json` around the
  existing `skills/` folder, i.e. plugin distribution needs no skill copies.

### Gaps
- Agent Plugins 1.1.0 status (draft vs released) and whether Claude Code plans support: not confirmed.
- Whether Claude Code ignores or honours `~/.agents/skills`: not documented; needs a local test.

## 6. Cross-cutting: updates, versioning, CLI bundling, Windows, enterprise/offline

### Takeaway
Only Claude Code can ship an executable inside a plugin (`bin/` on PATH) and only Claude Code can make a locally
installed CLI the plugin source (`command` source). Tag pinning exists for marketplaces in Claude Code, Copilot CLI and
Codex, and via `gh skill --pin`; Antigravity has none. No agent documents moving an installed marketplace to a new tag.
Everything else (Copilot, Codex, Antigravity) requires the `shade-kit` CLI to be installed separately.

### Cited Findings
- Claude Code `bin/` on PATH; `command` source; `archive` with `sha256`; seeds for offline — [CC Manifest reference](https://code.claude.com/docs/en/plugins-reference); [CC Marketplace reference](https://code.claude.com/docs/en/plugins/marketplace-reference.md); [CC Org plugins](https://code.claude.com/docs/en/plugins/org.md)
- Copilot: no `bin/` documented — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference);
  Codex: no `bin/` described — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins);
  Antigravity: no `bin`, scripts in `scripts/` — [Antigravity Build plugins](https://antigravity.google/docs/build-plugins)
- Pinning: Claude `owner/repo#ref`, entry `ref`/`sha` — [CC Install plugins](https://code.claude.com/docs/en/discover-plugins);
  Copilot `owner/repo#ref`, `ref`/`sha` — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference);
  Codex `--ref`, `ref`/`sha` — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins);
  `gh skill --pin` — [gh skill install manual](https://cli.github.com/manual/gh_skill_install);
  Antigravity: not covered — [Antigravity Plugins](https://antigravity.google/docs/plugins)
- Update commands: Claude `claude plugin update <p>@<m>` (no update-all) — [CC Install plugins](https://code.claude.com/docs/en/discover-plugins);
  Copilot `copilot plugin update --all` — [GH Plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference);
  Codex `codex plugin marketplace upgrade` — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins);
  Antigravity: none in CLI, App auto-updates — [Antigravity Plugins](https://antigravity.google/docs/plugins);
  `gh skill update` via injected frontmatter metadata — [gh skill install manual](https://cli.github.com/manual/gh_skill_install)
- Enterprise: Claude managed settings/MDM/seed — [CC Org plugins](https://code.claude.com/docs/en/plugins/org.md);
  Copilot `managed-settings.json` — [GH Manage plugin marketplaces](https://docs.github.com/en/copilot/how-tos/administer-copilot/manage-for-enterprise/use-managed-settings/manage-plugin-marketplaces-and-plugins);
  Codex system/cloud-managed marketplaces, `/etc/codex/skills` — [OpenAI Build plugins](https://developers.openai.com/plugins/build/plugins); [Codex Build skills](https://learn.chatgpt.com/docs/build-skills);
  Antigravity: not covered on the pages read — [Antigravity Skills](https://antigravity.google/docs/skills)

### Inferences
- Version coupling (skills ↔ CLI contract) is best served by channels where the CLI decides what gets installed:
  (1) `shade-kit install` copying skills from its own release into the plain skill folders (all agents), or (2) the
  Claude Code `command` source (Claude only). Marketplace channels with auto-update can push skills ahead of the CLI
  (Copilot `awesome-copilot`-style auto-update is opt-in for third parties; Claude third-party default off), which the
  start check would then catch as a contract mismatch.
- Bundling the CLI: only the Claude `bin/` route bundles it, and only for Claude Code; for a four-agent kit the CLI
  install (dotnet tool / release binary) stays a separate step in every realistic design.
- Windows: Claude `command` source must use copy mode; no Windows notes exist for Copilot/Codex/Antigravity plugins
  beyond LSP/MCP tips, so Windows behaviour of every non-Claude channel is unverified.
- Offline/enterprise: plain folder copy from a release archive is the only channel that works identically offline for
  all four; Claude seeds and Copilot/Claude managed settings serve fleets but are vendor-specific.

### Gaps
- No agent documents re-pointing an added marketplace to a new tag (remove + add is the likely path; unverified).
- Windows path semantics for `~/.agents/skills`, `~/.copilot/skills`, `~/.gemini/config/skills` (presumably
  `%USERPROFILE%`): not stated on the pages read.
