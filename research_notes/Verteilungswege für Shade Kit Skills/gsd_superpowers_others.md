# Distribution mechanisms of agent-workflow toolkits (GSD / GSD Core, Superpowers, Compound Engineering, wshobson/agents, Task Master, anthropics/skills) — state 2026-12-21

Scope note: every finding below was checked on 2026-12-21 against the cited primary source (GitHub repo file via `gh api`, npm registry via `npm view`, official docs via fetch, or local `gh` 2.107.0 help output). Treat cited findings as **FACT** as of that date. Anything not checked is marked *unverified* or listed under Gaps. Repo stats (from `gh api repos/...`, 2026-12-21): obra/superpowers 341,749 stars; anthropics/skills 210,518; gsd-build/get-shit-done 64,021 (archived); wshobson/agents 44,005; eyaltoledano/claude-task-master 28,642; EveryInc/compound-engineering-plugin 26,535; SuperClaude-Org/SuperClaude_Framework 24,024; open-gsd/gsd-core 12,465.

Toolkits picked for the most distinct distribution approaches:
- **GSD Core**: npx installer that converts and copies into each runtime, plus a secondary Claude plugin; ships a Node runtime CLI.
- **Superpowers**: one repo with a native plugin manifest per harness, distributed through many vendor and official marketplaces; no installer of its own.
- **Compound Engineering (Every)**: native manifests per host. Moved away from a Bun converter CLI.
- **wshobson/agents**: one Markdown source, generators per harness, clone + `make install-*` symlinks, plus generic skills installers (`gh skill`, `npx skills`).
- **Claude Task Master**: npm CLI + MCP server (`npx -y task-master-ai`), wrapped in a Claude plugin.
- **anthropics/skills**: a reference marketplace with no versions (commit-SHA versioning), plus claude.ai/API upload.
- SuperClaude is covered only briefly (pipx installer copying into Claude Code). Its approach resembles GSD's.

## Q1: What is the install path for each toolkit, and what gets written where?

### Takeaway
The kits use two main install patterns. The first is a package-manager installer that converts files and copies them into each agent's config directory: GSD Core via npx, SuperClaude via pipx, wshobson via make. The second is a native plugin manifest per agent, installed through that agent's own plugin/marketplace CLI: Superpowers and Compound Engineering. The trend through 2026 is away from converter CLIs and toward native per-host manifests. CE dropped its Bun converter, and GSD added a Claude plugin, but GSD still calls its npx installer "required".

### Cited Findings

**GSD → GSD Core (the "gsd-core" the user means)**
- The original repo `glittercowboy/get-shit-done` redirects to `gsd-build/get-shit-done`, which is **archived** (last push 2026-05-31). Its README says "GSD Has Moved… now continues as **GSD Core** in the Open GSD repository: https://github.com/open-gsd/gsd-core" — [gsd-build/get-shit-done README](https://github.com/gsd-build/get-shit-done)
- `open-gsd/gsd-core` was created 2026-05-22. Its default branch is `next` and its description is "Git. Ship. Done - Core". It is active (pushed 2026-12-21). `gsd-build/gsd-2` is also archived (2026-05-22). The open-gsd org also hosts `gsd-pi`, `gsd-path`, and `gsd-atlas` — [GitHub API open-gsd/gsd-core](https://github.com/open-gsd/gsd-core); [gsd-build org](https://github.com/gsd-build)
- npm: the current package is `@opengsd/gsd-core`, latest 1.25.0 (created 2026-05-30, modified 2026-12-12), `engines: node >=24, npm >=10`. Its bins are `gsd-core` (bin/install.js), `gsd-tools` (gsd-core/bin/gsd-tools.cjs), `gsd-mcp-server`, and `gsd_run` — [npm @opengsd/gsd-core](https://www.npmjs.com/package/@opengsd/gsd-core)
- Historic: `get-shit-done-cc` latest 1.42.3 (last modified 2026-05-23), bins `get-shit-done-cc` (install.js), `gsd-sdk`, `gsd-tools` — [npm get-shit-done-cc](https://www.npmjs.com/package/get-shit-done-cc)
- The unscoped npm name `gsd-core` is a 0.0.1 "Defensive placeholder — the real package is @opengsd/gsd-core. Held to prevent name-squatting and transferable to the OpenGSD maintainers on request". The maintainer is `nimbleneuron`, so the name is not held by OpenGSD itself — [npm gsd-core](https://www.npmjs.com/package/gsd-core)
- Install: `npx @opengsd/gsd-core@latest` "prompts for your runtime… and whether to install globally or locally. The installer is required for cross-runtime compatibility — do not copy files from `agents/` or `commands/` directly" — [GSD Core README](https://github.com/open-gsd/gsd-core/blob/next/README.md)
- Claude Code: `npx @opengsd/gsd-core@latest --claude --global` puts skills in `~/.claude/`, which then appear as `/gsd-*`. `--local` "writes into the `.claude/` directory at your project root". The installer also registers hooks in settings for SessionStart (update check), PostToolUse, PreToolUse, SubagentStop, Stop, PreCompact, and FileChanged, plus a statusline. `CLAUDE_CONFIG_DIR` overrides the target — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- When GSD is installed both global and local, the global skill always wins the `/gsd-<name>` trigger. GSD prints this and reports it as `/gsd-health` diagnostic W028 — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- A secondary Claude plugin path exists. It ships `.claude-plugin/plugin.json` (`"skills": "./skills/"`, version 1.25.0) and `.claude-plugin/marketplace.json`, whose entry has `source: {source: github, repo: open-gsd/gsd-core, ref: "plugin"}`. The `plugin` branch is force-updated by the release workflow with prebuilt `bin/lib/*.cjs`; it was last updated 2026-12-12. Plugin skills are namespaced `/gsd-core:gsd-<command>`, while the npm install uses `/gsd-*`. "Install-time config does not apply here" (`agent_tools`, `model_overrides`) — [.claude-plugin/marketplace.json](https://github.com/open-gsd/gsd-core/blob/next/.claude-plugin/marketplace.json); [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- A third path, the "zero-friction skills-dir load": put or symlink the package dir under `~/.claude/skills/gsd-core/`, and Claude Code loads it as `gsd-core@skills-dir` — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- Without Node: "Use a machine that has Node.js… then copy the output directory", or transform the source files by hand — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)

**Superpowers (obra/superpowers, v7.1.0, 2026-12-11)**
- The README says "Installation differs by harness. If you use more than one, install Superpowers separately for each one." — [Superpowers README](https://github.com/obra/superpowers/blob/main/README.md)
- Claude Code has two routes. The official Anthropic marketplace: `/plugin install superpowers@claude-plugins-official`. Or the author's own marketplace: `/plugin marketplace add obra/superpowers-marketplace` then `/plugin install superpowers@superpowers-marketplace`. The author marketplace entry is `source: {source: url, url: https://github.com/obra/superpowers.git}`, `version: 7.1.0`, `strict: true` — [README](https://github.com/obra/superpowers/blob/main/README.md); [superpowers-marketplace marketplace.json](https://github.com/obra/superpowers-marketplace/blob/main/.claude-plugin/marketplace.json)
- Other harnesses:
  - Codex App/CLI: via the official Codex plugin marketplace (`openai/plugins`), `/plugins`.
  - Copilot CLI: `copilot plugin marketplace add obra/superpowers-marketplace` + `copilot plugin install superpowers@superpowers-marketplace`.
  - Antigravity: `agy plugin install https://github.com/obra/superpowers` ("Reinstall with the same command to update").
  - Gemini CLI: `gemini extensions install https://github.com/obra/superpowers`.
  - Cursor: `/add-plugin superpowers`.
  - OpenCode: "Fetch and follow instructions from …/.opencode/INSTALL.md".
  - Also Pi (`pi install git:…`), Devin, Droid, Grok, Kimi, Qwen, Hermes, Muse.
  - Source: [README](https://github.com/obra/superpowers/blob/main/README.md)
- Repo root carries one manifest per host: `.claude-plugin/`, `.codex-plugin/`, `.cursor-plugin/`, `.antigravity-plugin/`, `.devin-plugin/`, `.kimi-plugin/`, `.hermes-plugin/`, `.muse-plugin/`, `.agents/plugins/` (Codex marketplace), `.opencode/`, `.pi/`, `gemini-extension.json`, and `package.json` (with a `pi` key) — [repo root listing](https://github.com/obra/superpowers)
- Historic: v2.0 (Oct 2025) made the plugin "a lightweight shim that manages a local clone of the skills repository". It cloned `obra/superpowers-skills` to `~/.config/superpowers/skills/`, auto-updated on session start, and offered to fork. v3.0.1 (2025-10-16) dropped this: "We now use Anthropic's first-party skills system!" — [RELEASE-NOTES.md](https://github.com/obra/superpowers/blob/main/RELEASE-NOTES.md)

**Compound Engineering (EveryInc/compound-engineering-plugin, v3.41.0, 2026-12-15)**
- Claude Code: `/plugin marketplace add EveryInc/compound-engineering-plugin` + `/plugin install compound-engineering`. The marketplace entry is `source: "./"` with no `version` field. Codex CLI: `codex plugin marketplace add EveryInc/compound-engineering-plugin` + `codex plugin add compound-engineering@compound-engineering-plugin` — [CE README](https://github.com/EveryInc/compound-engineering-plugin/blob/main/README.md); [marketplace.json](https://github.com/EveryInc/compound-engineering-plugin/blob/main/.claude-plugin/marketplace.json)
- Copilot CLI reads "the existing Claude-compatible plugin manifests directly" (`copilot plugin marketplace add …`). Antigravity: `agy plugin install https://github.com/EveryInc/compound-engineering-plugin` "stages the plugin into `~/.gemini/config/plugins/compound-engineering/`". OpenCode: a git URL in the `plugins` array of `opencode.json`. Cline: clone + `.cline/scripts/install-skills.sh --global|--project`. CE claims 14 hosts — [CE README](https://github.com/EveryInc/compound-engineering-plugin/blob/main/README.md)
- Historic: a Bun converter CLI `@every-env/compound-plugin` (npm, last 3.8.3, modified 2026-05-18; `bunx … install --to codex|opencode`). It inserted a managed block `<!-- BEGIN COMPOUND CODEX TOOL MAP -->` into the global `~/.codex/AGENTS.md`. It is now superseded by native manifests ("root-native, skills-only layout"), and the repo ships `bun run cleanup --target all` to remove Bun-installed copies that shadow native plugin skills — [npm @every-env/compound-plugin](https://www.npmjs.com/package/@every-env/compound-plugin); [docs/install/upgrading.md](https://github.com/EveryInc/compound-engineering-plugin/blob/main/docs/install/upgrading.md)

**wshobson/agents**
- Claude Code: `/plugin marketplace add wshobson/agents` + `/plugin install python-development@claude-code-workflows`. The marketplace lists 94 plugins (92 local, 2 external), each with its own `version`. Codex: `codex plugin marketplace add wshobson/agents`. Cursor: committed `.cursor-plugin/marketplace.json` — [README](https://github.com/wshobson/agents/blob/main/README.md); [marketplace.json](https://github.com/wshobson/agents/blob/main/.claude-plugin/marketplace.json)
- OpenCode, Antigravity, Copilot, and Pi: "clone the repository… Install uv, Python 3.12 or later", then `make install-opencode|install-antigravity|install-copilot|install-pi`. These "generate the artifacts and link all local plugins into that tool's user configuration", for example by symlinking `.copilot/` → `~/.copilot/` or each `.antigravity/plugins/<p>/` → `~/.gemini/config/plugins/<p>/`. Matching `make uninstall-*` targets exist; `FORCE=1` replaces conflicting symlinks — [README](https://github.com/wshobson/agents/blob/main/README.md); [docs/harnesses.md](https://github.com/wshobson/agents/blob/main/docs/harnesses.md)
- Skills only: `gh skill install wshobson/agents <skill>` (GitHub CLI 2.90+) or `npx skills add wshobson/agents --skill <skill>` (vercel-labs/skills) — [docs/harnesses.md](https://github.com/wshobson/agents/blob/main/docs/harnesses.md)

**Claude Task Master (task-master-ai)**
- npm package `task-master-ai` 0.43.1 (2026-03-31), `node >=20`, bins `task-master`, `task-master-mcp`, `task-master-ai`. Install with `npm install -g task-master-ai` or locally, then `task-master init --rules cursor,windsurf,vscode` (per-repo rule files) and `task-master rules add …` — [npm](https://www.npmjs.com/package/task-master-ai); [README](https://github.com/eyaltoledano/claude-task-master/blob/main/README.md)
- MCP path: `claude mcp add taskmaster-ai -- npx -y task-master-ai`, or a JSON entry in `~/.cursor/mcp.json`, `.vscode/mcp.json`, etc. Cursor also has a one-click deeplink — [README](https://github.com/eyaltoledano/claude-task-master/blob/main/README.md)
- Claude plugin: `/plugin marketplace add eyaltoledano/claude-task-master` + `/plugin install taskmaster@taskmaster`. The source is `./packages/claude-code-plugin`, which ships commands, agents, and an MCP config `{"command":"npx","args":["-y","task-master-ai"]}` — [CLAUDE_CODE_PLUGIN.md](https://github.com/eyaltoledano/claude-task-master/blob/main/CLAUDE_CODE_PLUGIN.md); [packages/claude-code-plugin/mcp.json](https://github.com/eyaltoledano/claude-task-master/blob/main/packages/claude-code-plugin/mcp.json)
- Activity: the last commit on main is 2026-04-23; the last release is 0.43.1 on 2026-03-31 — [commits](https://github.com/eyaltoledano/claude-task-master/commits/main); [releases](https://github.com/eyaltoledano/claude-task-master/releases)

**anthropics/skills**
- `/plugin marketplace add anthropics/skills` then `/plugin install document-skills@anthropic-agent-skills` (also `example-skills`, `claude-api`, …). Skills can also be used and uploaded on Claude.ai (paid plans) and via the Claude API Skills endpoints. The repo also hosts the Agent Skills spec (`./spec`, agentskills.io) — [anthropics/skills README](https://github.com/anthropics/skills/blob/main/README.md)
- Marketplace `anthropic-agent-skills`: 5 plugin entries, all with `source: "./"`, `strict: false`, an explicit `skills` list, and **no `version`** — [marketplace.json](https://github.com/anthropics/skills/blob/main/.claude-plugin/marketplace.json)

**SuperClaude (brief)**
- `pipx install superclaude` then `superclaude install` ("installs all 30 slash commands"), plus `superclaude mcp` for MCP servers. The README states the plugin system "is not yet available (planned for v5.0)". Latest release v4.3.1 is from 2026-11-27. The exact target paths were not checked (*unverified*) — [SuperClaude README](https://github.com/SuperClaude-Org/SuperClaude_Framework/blob/master/README.md)

### Inferences
- GSD is the only large kit in this set that still treats its own installer as the primary path. Superpowers and CE have no installer of their own and lean entirely on each host's plugin CLI.
- GSD's dual paths (npx vs plugin) give different command namespaces and different feature sets: the plugin lacks install-time config, the statusline, and opt-in hooks. Running two paths in parallel costs user confusion and documentation weight.

### Gaps
- Why GSD moved from gsd-build to open-gsd (governance, maintainer change) was not found in primary sources.
- SuperClaude's exact write paths and update/uninstall behavior were not checked.

## Q2: How does each toolkit support multiple agents (Claude Code, Codex CLI, Copilot CLI, Gemini CLI/Antigravity, OpenCode, Cursor)? Is there conversion from one source?

### Takeaway
All kits keep one source tree. They differ in where the per-agent adaptation happens:
- **GSD Core**: at install time, in a JS installer that converts files per runtime (`convert*Frontmatter`).
- **wshobson**: at build time, in Python adapters that generate per-harness trees, validated in CI.
- **Superpowers and CE**: no conversion. They ship native manifests per host that point at the same `skills/` root, and keep the skill prose vendor-neutral.

### Cited Findings
- GSD: "GSD Core ships agent and command files in Claude Code's native frontmatter format… The installer performs the necessary transformations — for example, converting tool lists and colour values for OpenCode and writing TOML agent entries for Codex." Codex output: `~/.codex/skills/gsd-*/SKILL.md` + `~/.codex/agents/gsd-*.toml`, minimum Codex CLI 0.130.0. Copilot: `~/.copilot/`, plus at local scope an `AGENTS.md` at the repo root and a hook in `.github/hooks/gsd-session.json`. Antigravity: `~/.gemini/config/skills/` and `~/.gemini/config/agents/` — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- The GSD README lists Claude Code, OpenCode, Antigravity CLI, Kimi CLI, Kilo, Codex, Copilot, Cursor, Windsurf "and more". The install doc also covers Cline, CodeBuddy, Qwen Code, Augment, Trae, ZCode, Hermes, and pi — [README](https://github.com/open-gsd/gsd-core/blob/next/README.md); [install doc](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- Superpowers keeps the version in 12 files via `.version-bump.json`: package.json, the plugin.json of each host, the marketplace.json files, and gemini-extension.json. `scripts/bump-version.sh` keeps them in sync — [.version-bump.json](https://github.com/obra/superpowers/blob/main/.version-bump.json)
- Superpowers v6.0.0: "rewrites a number of skills' tool calls to be significantly more vendor-neutral". It keeps a per-harness tool reference under `skills/using-superpowers/references/`. The Codex manifest declares `hooks: {}` to stop Codex from auto-discovering the Claude `hooks/hooks.json` — [RELEASE-NOTES.md](https://github.com/obra/superpowers/blob/main/RELEASE-NOTES.md)
- Superpowers bootstraps differently per harness. Hook-based hosts use a SessionStart hook. Antigravity "has no session-start hook event", so the `using-superpowers` description triggers it instead, which was verified on agy 1.3.1 in 12 runs (v7.0.0) — [RELEASE-NOTES.md](https://github.com/obra/superpowers/blob/main/RELEASE-NOTES.md)
- CE: Copilot CLI, Droid, and Qwen Code read the Claude manifests directly; Grok reads the Claude-compatible manifests too. The repo also ships `.codex-plugin`, `.cursor-plugin`, `.antigravity-plugin`, `.kimi-plugin`, `.devin-plugin`, `.grok-plugin`, `.omp-plugin`, `.opencode`, `.pi`, and `.cline`. In Codex, skills are invoked as `$skill-name` — [CE README](https://github.com/EveryInc/compound-engineering-plugin/blob/main/README.md)
- wshobson: "Contributors write each component once, in Markdown, in the Claude Code plugin format. Adapters under `tools/adapters/` generate the format each harness reads, map model aliases… and translate tool permissions… CI regenerates the artifacts for every harness, validates them, and runs the OpenCode, Antigravity CLI, and Pi artifacts through their installed CLIs." Codex has an 8 KB skill-body cap, so the generated copies split oversized bodies into reference files — [README](https://github.com/wshobson/agents/blob/main/README.md); [docs/harnesses.md](https://github.com/wshobson/agents/blob/main/docs/harnesses.md)
- Task Master reaches agents through MCP (any MCP client) plus per-repo rule-profile files (`--rules cursor,windsurf,vscode,…`) — [README](https://github.com/eyaltoledano/claude-task-master/blob/main/README.md)
- `gh skill install` (preview) supports about 50 `--agent` values, including `github-copilot`, `claude-code`, `codex`, `gemini-cli`, `antigravity`, `antigravity-cli`, `cursor`, and `opencode`. "At project scope, several agents (including GitHub Copilot, Cursor, Codex, Gemini CLI, Antigravity, Amp, Cline, OpenCode, and Warp) share the `.agents/skills` directory." — local `gh skill install --help`, gh 2.107.0 (2026-12-10); [GitHub CLI manual](https://cli.github.com/manual/gh_skill_install)

### Inferences
- SHADE Kit already keeps one vendor-neutral `skills/` source with nothing plugin-specific (P8). That matches the Superpowers/CE model, which needs no conversion step. The GSD/wshobson conversion model would only be needed if SHADE Kit shipped agent definitions, hooks, or commands in per-host formats.
- For the four SHADE Kit targets, the native-manifest approach needs at least `.claude-plugin/` (Claude Code and Copilot CLI both read it, per CE's README), `.codex-plugin/` + `.agents/plugins/marketplace.json` (Codex), and `.antigravity-plugin/` (Antigravity).

### Gaps
- No evidence was found on whether the Copilot CLI's reading of Claude manifests covers `ref`-pinned marketplace sources the same way Claude Code does.

## Q3: How do updates work (auto-update, `@latest`, update commands, changelog notices, user-modified files, uninstall)?

### Takeaway
- **Installer kits** must build update, uninstall, and local-modification handling themselves. GSD does so: a manifest with hashes, backups to `gsd-local-patches/`, `--reapply`, and an update check on SessionStart.
- **Plugin kits** inherit each host's lifecycle and its flaws. Claude Code computes the version from `plugin.json` version, then the entry version, then the commit SHA. Third-party marketplaces do not auto-update by default. A stale marketplace clone left CE users "silently stuck". Curated marketplaces (Codex official) lag the upstream releases by months.

### Cited Findings
**GSD Core**
- `/gsd-update` does the following:
  - detects version and scope;
  - checks npm `@latest`;
  - shows the changelog diff and asks for confirmation;
  - backs up user-added files to `gsd-user-files-backup/`;
  - re-runs `npx @opengsd/gsd-core@latest --<runtime> --<scope>`;
  - "detects the modification via a hash comparison against its manifest, backs the file up to `gsd-local-patches/`", where `/gsd-update --reapply` merges it back;
  - offers `--next`/`--rc` channels.
  - Source: [update-gsd.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/update-gsd.md)
- Failure handling differs per runtime: "For Codex, this reverts config.toml/hooks.json… For Cursor, Windsurf, Kimi, and Cline, the runtime's config file is already written earlier in the update… left in place, broken — reported as 'NOT reverted'" — [update-gsd.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/update-gsd.md)
- SessionStart hook `gsd-check-update.js` runs the update check on Claude Code, Codex, and others. `--uninstall` removes GSD-managed hooks and blocks, which are marked e.g. `# GSD Hooks BEGIN/END` in Kimi's config.toml — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- Release channels: npm dist-tags `latest`/`next`; tags `vX.Y.Z` on `release/*` and `hotfix/*` branches — [VERSIONING.md](https://github.com/open-gsd/gsd-core/blob/next/VERSIONING.md)
- On the plugin path: "`claude plugin update` replaces the cache only when the version changes" — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)

**Claude Code plugin mechanics (relevant to every plugin kit)**
- Version resolution:
  1. the `version` field in `plugin.json`;
  2. then `version` in the marketplace entry;
  3. else the commit SHA (12 chars) for github, url, or git-subdir sources, or the SHA-256 digest for `archive`; `npm` gives `unknown`.

  "a manifest that pins `"version": "1.0.0"` keeps every user on the cached copy until its author changes the string, however many commits they push." Source: [Plugin loading reference](https://code.claude.com/docs/en/plugins/loading.md)
- Auto-update defaults: "on for Anthropic's official marketplaces such as `claude-plugins-official`… and off for most other marketplaces". It runs after the first message with a random delay of up to 10 minutes. Updated plugins load after `/reload-plugins` or a restart. Old versions are marked `.orphaned_at` and deleted after 14 days — [Plugin loading reference](https://code.claude.com/docs/en/plugins/loading.md)
- Cache layout: `~/.claude/plugins/cache/<marketplace>/<plugin>/<version>/`. "`${CLAUDE_PLUGIN_ROOT}` points at this directory, so its path changes with every version". `${CLAUDE_PLUGIN_DATA}` (`~/.claude/plugins/data/<id>/`) survives updates — [Plugin loading reference](https://code.claude.com/docs/en/plugins/loading.md)
- Marketplace and plugin sources can be pinned. A `github`/`url`/`git-subdir` plugin source takes `ref` (branch or tag) and `sha` (a full 40-char commit). A marketplace source `ref` can be a full SHA (Claude Code v2.1.324+) "to keep refreshes and auto-updates from moving a `github` or `git` marketplace off a commit you've reviewed" — [Marketplace reference](https://code.claude.com/docs/en/plugins/marketplace-reference.md)

**Superpowers**
- Codex official marketplace lag: issue #2031 reports that the official Codex marketplace stayed at 5.1.3/6.1.1 while upstream was at 6.2.0. The maintainer replied: "OpenAI are in the process of transitioning how they do plugin releases… it's not currently easy to fully automate the process." A follow-up on 2026-12-08 says the Codex App still installs 6.3.0 while the upstream latest is 7.0.2, and `openai/plugins` stores a snapshot rather than tracking upstream — [obra/superpowers#2031](https://github.com/obra/superpowers/issues/2031)
- OpenCode: "Plugin does not auto-update in OpenCode (locked to old commit via bun.lock)" — [obra/superpowers#942](https://github.com/obra/superpowers/issues/942)
- Historic: version mismatch between plugin.json (3.2.3) and marketplace.json (3.4.0) — [obra/superpowers#78](https://github.com/obra/superpowers/issues/78)
- Superpowers ships no update command of its own. Updates go through each host: `gemini extensions update superpowers`, `devin plugins update superpowers`, and for Antigravity "Reinstall with the same command" — [README](https://github.com/obra/superpowers/blob/main/README.md)

**Compound Engineering**
- "Refresh the marketplace *before* updating… Running `/plugin update` alone keeps you on the old version." Claude Code: `/plugin marketplace update compound-engineering-plugin` then `/plugin update compound-engineering`. Codex: "There is no `codex plugin update`; re-running `add` reinstalls from the refreshed snapshot." — [README](https://github.com/EveryInc/compound-engineering-plugin/blob/main/README.md); [upgrading.md](https://github.com/EveryInc/compound-engineering-plugin/blob/main/docs/install/upgrading.md)
- Issue #270 (open): "`claude plugins update` doesn't pull marketplace repo, silently serves stale versions… Affects all users whose marketplace clone predates the latest release. They get no indication that they're behind." Issue #325: the marketplace showed 2.35.2 while the latest release was 2.46.0; it was resolved by `claude plugin marketplace update`. Both are from March 2026; the current Claude Code docs say a `name@marketplace` install refreshes that marketplace first — [EveryInc#270](https://github.com/EveryInc/compound-engineering-plugin/issues/270); [EveryInc#325](https://github.com/EveryInc/compound-engineering-plugin/issues/325); [Plugin loading reference](https://code.claude.com/docs/en/plugins/loading.md)
- oh-my-pi: the default `notify` mode "only writes update availability to the debug log… without `auto` you will not hear about new releases". A plain `omp install <url>` "has **no update mechanism**" — [CE README](https://github.com/EveryInc/compound-engineering-plugin/blob/main/README.md)

**wshobson / generic installers**
- `gh skill install`: "When a skill name is provided without a version, the CLI resolves the version in this order: 1. Latest tagged release in the repository 2. Default branch HEAD." `@VERSION` or `--pin` pins to a tag or SHA. It injects source-tracking metadata into the SKILL.md frontmatter. `gh skill update` compares tree SHAs, skips pinned skills, and with `--force` "overwrites locally modified skill files… but does not remove extra files added locally" — local `gh skill install --help` / `gh skill update --help`, gh 2.107.0
- wshobson: "This repo publishes no releases, so installs track `main`. Creating a release would freeze `gh skill` installs at that tag until the next one." — [docs/harnesses.md](https://github.com/wshobson/agents/blob/main/docs/harnesses.md)
- wshobson clone installs update via `git pull` + regenerate. Symlinks mean edits in the clone take effect immediately (*inferred from the symlink design, not stated explicitly*) — [docs/harnesses.md](https://github.com/wshobson/agents/blob/main/docs/harnesses.md)

**Task Master**
- The plugin's MCP server runs `npx -y task-master-ai` with no version, so it resolves to npm `latest` independently of the plugin version (`@tm/claude-code-plugin` 0.0.10). The README also shows `npx -y task-master-ai@latest` — [mcp.json](https://github.com/eyaltoledano/claude-task-master/blob/main/packages/claude-code-plugin/mcp.json); [README](https://github.com/eyaltoledano/claude-task-master/blob/main/README.md)

### Inferences
- For SHADE Kit's "skills from the release tag matching the CLI version" rule, the plugin approaches can pin. Claude Code (and per concept §8 also Copilot and Codex) can pin a marketplace or plugin source to a tag. Pinning, however, disables the host's own update channel, so `shade-kit update` must rewrite the pin. That is the same work an installer does.
- `gh skill install <repo> --all --agent <a> --scope user --pin v<SemVer>` matches SHADE Kit's model almost one-to-one: release tags, user scope, all four agents. But it is labeled preview and needs `gh` installed.

### Gaps
- Whether Codex CLI and Copilot CLI auto-update third-party marketplaces by default was not checked here.
- Superpowers' handling of user-modified skill files: none was found, because plugin caches are read-only copies replaced on update.

## Q4: Does a toolkit ship helper scripts or binaries next to its skills, and how are they delivered and version-matched?

### Takeaway
- **Same package**: GSD ships its runtime CLI (`gsd-tools.cjs`, Node) in the same npm package as the skills, so the installer path is version-matched by construction. Its plugin path breaks this: the plugin still needs `gsd-tools` from npm on PATH, so plugin and CLI can drift.
- **Inside the skill tree**: Superpowers and CE bundle small scripts in the skill directories and run them through an interpreter, so they version with the skills.
- **Floating server**: Task Master's plugin launches an unpinned `npx` MCP server.
- **Claude Code `bin/`**: puts executables on the Bash tool's PATH, but this is Claude Code only, and claude.ai and Cowork refuse such plugins.

### Cited Findings
- GSD plugin path: "The `gsd-tools` binary (installed as part of the `@opengsd/gsd-core` npm package) must be available on your `PATH`… The plugin delivers the command, agent, and hook surface; the npm package delivers the runtime CLI." Plugin hooks run as `node "${CLAUDE_PLUGIN_ROOT}/hooks/<script>"`. "Some Claude Code distributions ship as a standalone binary and do not expose a `node` executable on `PATH`; in those environments the plugin's hooks will not run." — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- GSD runtime build: `gsd-core/bin/lib/*.cjs` are build artifacts. The marketplace points at a prebuilt `plugin` branch, and a raw clone self-heals by compiling on the first `gsd-tools` call — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- GSD issues show this broke repeatedly:
  - #2002 "Plugin-marketplace install skips prepare/build:lib, leaving bin/lib/*.cjs missing… breaks every CLI command" (2026-07-04);
  - #3582 Claude-plugin distribution ships without build output (2026-08-17);
  - #5796 "claude plugin update from 1.18→1.19 leaves bin/lib/*.cjs unbuilt — every GSD command fails" (2026-10-28);
  - #3029 plugin.json declared the auto-loaded hooks.json, "so Claude Code rejects the whole hook set — plugin installs run zero hooks, silently";
  - #4484 "native plugin install doesn't get install-time config… despite docs claiming parity";
  - #5504 workflows "register twice".
  - Source: [issue search open-gsd/gsd-core](https://github.com/open-gsd/gsd-core/issues?q=plugin)
- GSD ships 30+ hook scripts in `hooks/` (Node and shell), including a pi extension that calls `gsd-core/bin/gsd-tools.cjs` as a subprocess, and also an MCP server bin (`gsd-mcp-server`) — [hooks dir](https://github.com/open-gsd/gsd-core/tree/next/hooks); [npm](https://www.npmjs.com/package/@opengsd/gsd-core)
- Superpowers bundles helper scripts (SDD helpers, `render-graphs.js`, brainstorm server) inside the skills. v6.4.1: "Skills work when a packager strips executable bits. The Codex marketplace and MiniMax Code's repackage both shipped our scripts non-executable… Skill prose now invokes bundled scripts through their interpreter (`bash scripts/foo.sh`, `node render-graphs.js`)" — [RELEASE-NOTES.md](https://github.com/obra/superpowers/blob/main/RELEASE-NOTES.md)
- Superpowers v7.0.2: before the fix, the helpers wrote "into whatever directory the agent was in, often the plugin cache"; they now act on the repo of the current directory and take `-C DIR` — [RELEASE-NOTES.md](https://github.com/obra/superpowers/blob/main/RELEASE-NOTES.md)
- Claude Code plugin `bin/`: "Files here are on the Bash tool's `PATH` while the plugin is enabled, so Claude runs them as bare commands. claude.ai and Cowork don't install a plugin that has this directory" — [Plugin manifest reference](https://code.claude.com/docs/en/plugins-reference)
- Claude Code auto-installs a plugin's Node dependencies from a lockfile at install time. Only registry packages pinned in the lockfile are installed, with `--ignore-scripts` and a 60-second timeout — [Plugin loading reference](https://code.claude.com/docs/en/plugins/loading.md)
- Claude Code `command` plugin source: "Use a `command` source when a tool installed on the user's machine produces the plugin directory… Claude Code runs the command when the user installs or updates the plugin, and again once per session." The command must print one absolute path and exit 0 (default timeout 60 s, max 600 s). Copy mode hashes the files into the version. Link mode is "Not on Windows". Admins can disable it with `disableCommandPluginSources`, and the user must accept the command — [Marketplace reference](https://code.claude.com/docs/en/plugins/marketplace-reference.md); [Plugin loading reference](https://code.claude.com/docs/en/plugins/loading.md)
- Task Master's plugin launches its MCP server as `npx -y task-master-ai`. Loading all 36 tools costs "~21,000 tokens", and `TASK_MASTER_TOOLS` reduces this — [mcp.json](https://github.com/eyaltoledano/claude-task-master/blob/main/packages/claude-code-plugin/mcp.json); [README](https://github.com/eyaltoledano/claude-task-master/blob/main/README.md)
- The Claude plugin manifest can carry MCP bundles (`.mcpb`/`.dxt`) via `mcpServers`. Task Master's repo contains `taskmaster.mcpb` — [Plugin manifest reference](https://code.claude.com/docs/en/plugins-reference); [repo root](https://github.com/eyaltoledano/claude-task-master)

### Inferences
- SHADE Kit's CLI is a self-contained .NET single-file binary per OS (concept §8). Shipping it in a plugin `bin/` would mean one plugin per OS/RID, or all RIDs in one plugin (size). It would also work only in Claude Code, so no toolkit pattern observed here carries over directly.
- The GSD plugin-path experience (repeated "every command fails" regressions, docs disagreeing with behavior) is the strongest observed warning against splitting skills (plugin channel) from the CLI (package channel) without a version handshake. SHADE Kit already has that handshake (start-check contract), which turns silent drift into an explicit stop.
- A Claude Code `command` source such as `shade-kit plugin-path` would let the installed CLI print the skills directory of its own version, which gives exact version matching inside Claude Code's plugin lifecycle. No kit in this set was observed using it (*inference from the absence in their manifests*).

### Gaps
- Since which Claude Code version `command` sources and `bin/` exist was not found on the fetched pages.
- Whether Codex, Copilot CLI, or Antigravity plugins have a `bin/`-like PATH mechanism was not checked here (see `docs/agent-capabilities.md` / other research notes).

## Q5: What problems and complaints are known (cache staleness, marketplace trust, Windows, Node dependency, conflicts)?

### Takeaway
Problems seen in every kit:
- **Windows hooks/shell**: Superpowers says its Windows SessionStart hook "alone has been reported 29 times", and GSD has repeated Windows hook bugs.
- **Stale marketplace or plugin caches**: CE, GSD, and Codex official.
- **Name shadowing between install paths**: GSD global vs local; CE's Bun copy vs native.
- **Node/Bun/uv/Python prerequisites** for installer kits.

### Cited Findings
- Superpowers' issue template: "The Windows SessionStart hook alone has been reported 29 times." Fixes followed:
  - `shell: "bash"` (Claude Code ≥2.1.81 resolves it to Git for Windows) in v6.2.0;
  - a PowerShell form for Copilot in v7.0.2;
  - `run-hook.cmd` that "ignores `bash` and `where` in the current directory. Previously, a repository could plant `bash.cmd` or `where.bat` and have it run at session start" (v7.0.0).
  - Source: [obra/superpowers#942 template text](https://github.com/obra/superpowers/issues/942); [RELEASE-NOTES.md](https://github.com/obra/superpowers/blob/main/RELEASE-NOTES.md)
- Superpowers also had Windows line-ending problems for the plan helpers under WSL (v7.1.0), and PowerShell could not open the printed `/c/Users/…` paths (v7.0.2) — [RELEASE-NOTES.md](https://github.com/obra/superpowers/blob/main/RELEASE-NOTES.md)
- GSD Windows issues:
  - #4838 "hook commands pin a versioned node.exe path that the next WinGet upgrade breaks";
  - historic #3403 "Windows Claude Code: hook commands use cmd prefix causing bash syntax error";
  - #3426 "Codex on Windows: installer-generated SessionStart/PostToolUse hooks fail with exit code 1";
  - #2303 "Just ran `/gsd-update`… getting `⚠ stale hooks`".
  - Sources: [open-gsd/gsd-core#4838](https://github.com/open-gsd/gsd-core/issues/4838); [gsd-build/get-shit-done#3403](https://github.com/gsd-build/get-shit-done/issues/3403); [#3426](https://github.com/gsd-build/get-shit-done/issues/3426); [#2303](https://github.com/gsd-build/get-shit-done/issues/2303)
- GSD open installer bugs (Dec 2026):
  - #5953 "Codex uninstall refuses a symlinked hooks.json only after removing skills and config";
  - #6906 "global content rewrites hard-code ~/.gemini/antigravity, ignoring the resolved config dir";
  - #5331 "Update Support for OpenCode to v2.0".
  - Source: [open-gsd/gsd-core issues](https://github.com/open-gsd/gsd-core/issues)
- GSD worktrees: "A local (`--local`) install writes the includes… as absolute paths… every worktree is executing new instructions against an old engine". The workaround is the opt-in `--relative-includes` — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- GSD on OpenCode writes `{"type":"commonjs"}` into `plugins/package.json`. This "shadows your config root for **every** `.js` file in that directory" (accepted trade-off #2544) — [install-on-your-runtime.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- Node prerequisite: GSD needs Node ≥24 and npm ≥10, and its update needs npx again. Task Master needs Node ≥20. wshobson clone installs need uv + Python 3.12. CE cleanup needs Bun — [GSD install doc](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md); [npm task-master-ai](https://www.npmjs.com/package/task-master-ai); [wshobson README](https://github.com/wshobson/agents/blob/main/README.md); [CE upgrading.md](https://github.com/EveryInc/compound-engineering-plugin/blob/main/docs/install/upgrading.md)
- Conflicts between install paths:
  - CE: "If a previous Bun-installed copy is still shadowing native plugin skills, run… `bun run cleanup --target all`".
  - wshobson Pi: global install plus running inside the clone means "Pi sees every skill twice".
  - GSD #3427: duplicate `gsd-*` skill copies in Codex.
  - Sources: [CE upgrading.md](https://github.com/EveryInc/compound-engineering-plugin/blob/main/docs/install/upgrading.md); [wshobson harnesses.md](https://github.com/wshobson/agents/blob/main/docs/harnesses.md); [gsd-build#3427](https://github.com/gsd-build/get-shit-done/issues/3427)
- Claude Code plugin name conflicts: when two enabled plugins share a manifest name, "the hooks of one of them are left out". Precedence: managed, then `--plugin-dir`, then marketplace, then skills-dir, then synced — [Plugin loading reference](https://code.claude.com/docs/en/plugins/loading.md)
- Marketplace trust and security:
  - Claude Code reserves names that imitate Anthropic (`claude-`, `anthropic-` prefixes);
  - project-scope plugins load only after the workspace trust check;
  - a repo's `extraKnownMarketplaces` is skipped until trust.
  - Task Master has an open "Security review of plugin + scripts — 2 critical, 1 high" (#1694, auto-scan, *unverified severity*).
  - Sources: [Plugin manifest reference](https://code.claude.com/docs/en/plugins-reference); [Plugin loading reference](https://code.claude.com/docs/en/plugins/loading.md); [Task Master#1694](https://github.com/eyaltoledano/claude-task-master/issues/1694)
- Task Master's Claude plugin install failed with "EXDEV: cross-device link not permitted, rename '~/.claude/plugins/cache/taskmaster' -> '/tmp/claude-plugin-temp-…'" (#1561, closed, 2026-01) — [Task Master#1561](https://github.com/eyaltoledano/claude-task-master/issues/1561)
- Superpowers' AI-generated PR flood: "An audit of the last 100 closed PRs… showed a 94% rejection rate driven by AI-generated slop" (v5.1.0). This is not about distribution, but it does affect the maintenance cost of supporting many harnesses — [RELEASE-NOTES.md](https://github.com/obra/superpowers/blob/main/RELEASE-NOTES.md)

### Inferences
- Windows hook execution is the most-reported failure class. SHADE Kit ships no hooks and runs a self-contained binary, so it avoids most of this; it should keep avoiding hooks in any plugin it ships.

### Gaps
- No quantitative data (installs per channel) was found for any kit.

## Q6: For each distribution mechanism, what is its biggest advantage and its strongest counterargument, as observed in the toolkits and as they would apply to SHADE Kit?

### Takeaway
No kit has solved "skills + an external CLI, version-matched, across four agents" cleanly. GSD comes closest, because it ships both in one npm package with its own installer, and pays for it with a very large per-runtime installer surface. For SHADE Kit, two options fit: a CLI-driven installer (`shade-kit install` writing the skills of its own tag), or pinned per-agent marketplace sources rewritten by `shade-kit update`. The start-check contract is the safety net for both.

### Cited Findings (observed per mechanism)

**M1. Own installer that copies and converts into agent config dirs (GSD npx; SuperClaude pipx)**
- Observed advantage: runtime CLI, skills, and hooks come from the same package version. The installer can do what plugins cannot: install-time config, statusline, opt-in hooks, hash-based detection of local edits with `--reapply` — [GSD update-gsd.md](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/update-gsd.md); [GSD install doc](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md)
- Observed counterargument: the maintenance surface is very large. The install doc is 688 lines covering about 18 runtimes, and there is a steady stream of per-runtime installer and uninstall bugs (#4838, #5953, #6906, #3426). The installer must track every agent's layout and schema changes, such as Codex ≥0.130.0, Kimi vs Kimi Code, and OpenCode 2.0 — [install doc](https://github.com/open-gsd/gsd-core/blob/next/docs/how-to/install-on-your-runtime.md); [open-gsd/gsd-core issues](https://github.com/open-gsd/gsd-core/issues)

**M2. Native per-host plugin manifests via each agent's plugin/marketplace CLI (Superpowers, CE)**
- Observed advantage: no installer to maintain, and the host owns install, enable, disable, update, and uninstall. Superpowers covers 15+ harnesses from one repo, with no conversion and only a version-bump script — [Superpowers README](https://github.com/obra/superpowers/blob/main/README.md); [.version-bump.json](https://github.com/obra/superpowers/blob/main/.version-bump.json)
- Observed counterargument: updates depend on each host's cache and marketplace semantics, which are often stale or lagging:
  - CE "silently serves stale versions" (#270);
  - CE has to document a "refresh marketplace first" order;
  - the Codex official marketplace snapshot lagged two minor/major versions (#2031);
  - GSD's plugin cache replaced files only on a version change (#5796).
  - Sources: [EveryInc#270](https://github.com/EveryInc/compound-engineering-plugin/issues/270); [obra/superpowers#2031](https://github.com/obra/superpowers/issues/2031); [open-gsd/gsd-core#5796](https://github.com/open-gsd/gsd-core/issues/5796)

**M3. Build-time generators + clone + symlink/`make install-*` (wshobson)**
- Observed advantage: one Markdown source with CI-validated per-harness output, including smoke tests against the real agent CLIs — [wshobson README](https://github.com/wshobson/agents/blob/main/README.md)
- Observed counterargument: it needs a clone plus uv, Python 3.12, and make, and has "no one-step-from-URL install" for OpenCode, Antigravity, and Pi. Updates are a manual `git pull` + regenerate — [docs/harnesses.md](https://github.com/wshobson/agents/blob/main/docs/harnesses.md)

**M4. Generic Agent Skills installers (`gh skill`, `npx skills`)**
- Observed advantage: one command for about 50 agents, reading `skills/*/SKILL.md` from GitHub. It resolves the latest release tag by default, supports `--pin <tag>`, `--scope user`, and update detection by tree SHA — local `gh skill install --help` (gh 2.107.0); [wshobson docs/harnesses.md](https://github.com/wshobson/agents/blob/main/docs/harnesses.md)
- Observed counterargument: it installs "skills only: no agents, commands, or hooks". `gh skill` is "in preview and subject to change without notice". It injects metadata into the frontmatter, and pinned skills are skipped by `update` — local `gh skill --help`, gh 2.107.0; [wshobson docs/harnesses.md](https://github.com/wshobson/agents/blob/main/docs/harnesses.md)

**M5. Runtime as an MCP server launched by `npx` (Task Master)**
- Observed advantage: any MCP-capable agent gets the tools with one config line (`claude mcp add … -- npx -y task-master-ai`) — [Task Master README](https://github.com/eyaltoledano/claude-task-master/blob/main/README.md)
- Observed counterargument: unpinned `npx` floats to npm `latest` independently of the plugin and command files, and loading all 36 tools costs about 21k tokens of context — [mcp.json](https://github.com/eyaltoledano/claude-task-master/blob/main/packages/claude-code-plugin/mcp.json); [README](https://github.com/eyaltoledano/claude-task-master/blob/main/README.md)

**M6. Reference marketplace without versions (anthropics/skills) — commit-SHA versioning**
- Observed advantage: no version bumps. Every commit is a new version, and Claude Code uses the 12-char SHA — [anthropics/skills marketplace.json](https://github.com/anthropics/skills/blob/main/.claude-plugin/marketplace.json); [Plugin loading reference](https://code.claude.com/docs/en/plugins/loading.md)
- Observed counterargument: users track `main`. There is no release-to-version mapping, and third-party marketplaces do not auto-update by default (the official one does) — [Plugin loading reference](https://code.claude.com/docs/en/plugins/loading.md)

**M7. Claude Code plugin `bin/` and `command` source (documented, not observed in these kits)**
- Advantage (docs): `bin/` puts executables on the Bash tool's PATH. A `command` source lets an installed tool print the plugin directory, which is re-run at install, update, and once per session, so the plugin always matches the tool's state — [Plugin manifest reference](https://code.claude.com/docs/en/plugins-reference); [Marketplace reference](https://code.claude.com/docs/en/plugins/marketplace-reference.md)
- Counterargument (docs): this is Claude Code only. claude.ai and Cowork refuse plugins with `bin/`; command sources can be disabled by admins and need user acceptance; link mode is refused on Windows — same sources.

### Inferences (applied to SHADE Kit; the CLI is .NET 10 dotnet tool + single-file binaries tagged v<SemVer>; skills check contract `1`)
- **M1 → `shade-kit install` as the installer**
  - Biggest advantage for SHADE Kit: the CLI already knows its own version, so it can fetch or embed exactly the skills of tag `v<its version>` and write them to each agent's user-level skills dir. Version matching then holds by construction, with no Node or Python prerequisite, since the CLI is self-contained.
  - Strongest counterargument: SHADE Kit then owns the GSD-style burden for four agents: paths per agent and OS, local-edit detection, uninstall, and following agent layout changes (concept §8 already notes that Antigravity has no ref pinning). Since SHADE Kit ships skills only (no hooks, agents, or TOML), the surface is far smaller than GSD's.
- **M2 → per-agent marketplaces pinned to the tag**
  - Biggest advantage: native lifecycle and discoverability in each agent, plus host-enforced trust. Claude Code supports `ref`/`sha` pinning of a plugin source to a tag.
  - Strongest counterargument: the observed stale-cache and lag problems, plus the fact that pinning to the CLI's tag disables host auto-update. `shade-kit update` must then still drive each agent's marketplace CLI, and Antigravity cannot pin a ref (concept §9). The result is four lifecycles to debug instead of one.
- **M4 → delegate to `gh skill install … --pin v<ver> --scope user --agent <a>`**
  - Biggest advantage: it already does tag pinning, user scope, and all four SHADE Kit agents from the existing `skills/<name>/SKILL.md` layout, with no manifests to add.
  - Strongest counterargument: it is a preview feature with no stability promise. It adds `gh` (≥2.90) as a prerequisite and injects frontmatter. SHADE Kit would depend on a third-party CLI for a core workflow.
- **M5 (MCP)** does not fit SHADE Kit: its skills call the CLI via shell with `--json` (P2), and MCP would add a server process and context cost.
- **M7 (Claude `command` source)** is a Claude Code-only add-on that could make the Claude path self-matching (the CLI prints its own skills dir). It cannot be the general solution for four agents.

### Gaps
- No primary source compares install-channel popularity (npm downloads vs plugin installs) for these kits.
- Codex/Copilot/Antigravity equivalents of Claude Code's `bin/` and `command` source were not researched here.
