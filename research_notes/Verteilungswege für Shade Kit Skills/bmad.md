# BMAD Method: how it distributes agents, workflows, and skills to AI coding agents

Research date: 2026-12-21. Main primary sources: the BMAD-METHOD repository (`main`, HEAD `466d382`, 2026-12-12), the
frozen `V6.12` branch, the tag `v4.44.3`, the npm registry entry for `bmad-method`, the repositories
`bmad-code-org/bmad-installer` and `bmad-code-org/bmad-plugins`, and GitHub issues. All were read with `gh` / `git` /
`npm view` (read-only). Abbreviations: CL = `CHANGELOG.md` on `main`.

Timeline in short (from `gh release list` and the CL):
- **v4 (2025, historic):** `npx bmad-method install` copies `.bmad-core/` and per-IDE command/rule files into the
  project. Also web bundles (`dist/teams/*.txt`) and expansion packs.
- **v6 (2026-02-17 to 2026-10-14, now "legacy", branch `V6.12`):** npm installer that writes `_bmad/` and, from 6.1.0,
  native Agent Skills into each tool's skills folder. It had its own manifests, an `uninstall` command, a module
  registry, a Claude plugin manifest in the repo, and web bundles for Gems and GPTs.
- **v7 (from 2026-11-29; current 7.2.1, 2026-12-07):** "the repository is the installation". Installs go through
  Vercel's Skills CLI (`npx skills add`), with `npx bmad-method` as a thin wrapper around it. There are also native
  plugin marketplaces (generated repo `bmad-plugins`). An in-agent `bmad setup` (Python via `uv`) creates the per-project
  runtime in `_bmad/`.

---

## Q1: How is BMAD installed today (late 2026), what does it write where, and how are agents and modules chosen?

### Takeaway
In v7, BMAD has three install routes that come from one source tree (`skills/<module>/<skill>/SKILL.md` in
BMAD-METHOD). The routes are (a) `npx bmad-method`, a thin Node wrapper around Vercel's `skills` CLI, (b) `npx skills add`
directly, and (c) native plugin marketplaces (Claude Code, Codex, Copilot CLI, Qwen, Cursor; Antigravity through a local
clone). All three install skills only. A second step inside the agent (`/bmad setup`, Python via `uv`) then writes the
per-project runtime `_bmad/` (configuration, helper scripts, customizations).

### Cited Findings
- **FACT:** The README tells users to install with `npx bmad-method` (interactive) or
  `npx bmad-method install -m method -t claude-code -y` (headless). It also gives the alternative
  `npx skills add bmad-code-org/BMAD-METHOD/skills/core-tools --skill '*'` and `.../skills/method --skill '*'`.
  Prerequisites: an AI tool that supports skills, `uv`, Node.js 22+ with npm, and Git.
  — [BMAD-METHOD README](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/README.md)
- **FACT:** The npm package `bmad-method@7.2.1` (latest; dist-tags `next: 7.2.0`, `rollback: 4.39.0`) is published
  from `github.com/bmad-code-org/bmad-installer`, not from BMAD-METHOD. It needs Node ≥22, and its dependencies are
  `skills: 1.9.1`, `@clack/prompts`, `@vercel/detect-agent`, `yaml`, and `cross-spawn`.
  — [npm: bmad-method](https://www.npmjs.com/package/bmad-method) (via `npm view bmad-method`)
- **FACT:** The installer README says the installer "runs the Vercel skills CLI … to install them, then reads the
  install with the `bmad` skill's setup script and prints a report. It copies no files itself, keeps no state of its
  own beyond your last agent pick, and never removes anything." Its commands are `install`, `update`, and `status`.
  There is no `uninstall`. — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer)
- **FACT:** The BMAD-METHOD repository has no `package.json` any more. Its `pyproject.toml` says: "This is not a
  distributable package: the repository tree itself is what `npx skills add bmad-code-org/BMAD-METHOD` and the plugin
  marketplaces install". The release version lives in each module's `bmod.toml`.
  — [pyproject.toml](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/pyproject.toml)
- **FACT:** Where skills land: "The skills CLI decides. With one agent it copies the skills into that agent's folder,
  for example `.claude/skills`. With several agents it writes them once to `.agents/skills` and links each agent's
  folder to them." `--copy` is offered "if symlinks fail on your system".
  — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer)
- **FACT:** The skills directories per tool, as documented: Claude Code `.claude/skills/`; Cursor, Windsurf, Codex,
  Auggie, Amp, "and most others" `.agents/skills/`; Cline `.cline/skills/`; IBM Bob `.bob/skills/`; Antigravity
  `.agent/skills/`. A global install (`-g`) goes to the user-level folder instead.
  — [docs/reference/skills-and-agents.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/reference/skills-and-agents.md)
- **FACT:** The default scope is the project: "Skills install into your coding tool's project folder by default, or
  into a per-user folder with `-g`". `/bmad setup` writes `_bmad/` inside the current project, so it has to run once per
  project (or once at a shared workspace root).
  — [docs/start/install-bmad.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/start/install-bmad.md)
- **FACT:** The team docs list both scopes: a user-global install (`~/.agents/skills/`, `~/.claude/skills/`,
  `~/.codex/skills/`) "works everywhere across scattered repos …", and a repo-local install "pins exact skill versions
  inside each repository".
  — [docs/customize/adopt-bmad-across-a-team.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/customize/adopt-bmad-across-a-team.md)
- **FACT:** How agents are chosen: the installer's agent list is the skills CLI's own (copied into `agents.json`).
  The picker pre-ticks agents that already hold BMad in the project, or the last pick, which it stores in
  `~/.bmad/last-agents.json`. `--yes` without `--tools` picks every agent whose config folder exists in `$HOME`, with
  the agents that share `.agents/skills` folded into one `universal` id. The installer refuses an interactive run
  inside a coding agent. — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer)
- **FACT:** Modules: `core-tools` is always installed. The optional modules are `method` (alias `bmm`), `toolsmith`,
  `tea`, `bmad-loop`, `creative` (alias `cis`), and `founder`. Dependencies come along automatically (`tea` and
  `bmad-loop` bring `method`). Each module installs whole, with one `npx skills add <owner/repo/folder> -s '*'`.
  Third-party modules: any source the skills CLI accepts (`acme/our-modules/skills/widgets`, a git URL, or a local
  path). — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer)
- **FACT:** BMad Loop is a separate Python CLI/TUI installed with
  `uv tool install "bmad-loop[tui] @ git+https://github.com/bmad-code-org/bmad-loop.git"`.
  — [README](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/README.md)
- **FACT:** `/bmad setup` "installs BMad's runtime configuration and helper scripts under `_bmad/`". Team customizations
  go to `_bmad/custom/*.toml` (committed), personal ones to `*.user.toml` (gitignored), and outputs to `_bmad-output/`.
  — [install-bmad.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/start/install-bmad.md);
  [adopt-bmad-across-a-team.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/customize/adopt-bmad-across-a-team.md)
- **FACT:** v7.0.0 removed the machine-wide `~/.bmad/` configuration folder "so settings never bleed across unrelated
  projects and every repository stays reproducible". Git worktrees fall back to the main checkout's `_bmad/`.
  — [CL v7.0.0 (#3306, #3308)](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT:** Web bundles (for agents outside an IDE): a separate release `web-bundles-v1.0.0` (2026-05-25) carries
  planning bundles for Gemini Gems and ChatGPT Custom GPTs, introduced in v6.8.0.
  — [GitHub releases](https://github.com/bmad-code-org/BMAD-METHOD/releases/tag/web-bundles-v1.0.0);
  [CL v6.8.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT:** The Skills CLI shows security-scanner ratings (Gen Agent Trust Hub, Socket, Snyk) during install. Some BMad
  skills are rated Med/High risk because they run `uv run` on `_bmad/scripts/*.py`, run customization activation
  steps, and tell the user to run `npx skills add`. — [install-bmad.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/start/install-bmad.md)
- **FACT:** Telemetry: the installer itself sends nothing, but the skills CLI sends audit and install events to
  `www.skills.sh` for public GitHub sources. `--no-telemetry` turns this off.
  — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer)

### Inferences
- BMAD v7 splits two things: **skill delivery** goes to a third-party, agent-neutral tool (Vercel `skills` CLI) or to
  each agent's plugin manager, and the **per-project runtime** (`_bmad/`) comes from a skill running inside the agent.
  SHADE Kit is structured the same way: skills come from a distribution channel, and `shade-kit init` writes
  `.shadekit/`. The difference is that SHADE Kit's runtime is a compiled CLI, not Python scripts copied into the repo.
- The default scope is per project, the opposite of SHADE Kit's decided user-level install (concept §8). BMAD still
  supports `-g`, and its docs warn about mixed project and global installs (see Q5).

### Gaps
- Which exact user-level paths the skills CLI 1.9.1 uses for each of the four SHADE Kit agents is not in BMAD's docs
  ("the CLI output prints the exact path used"). I did not verify this against the vercel-labs/skills source.

---

## Q2: How does BMAD handle updates, versioning, and uninstall? How does it keep installed files and versions in sync? Manifests?

### Takeaway
In v7, the version of record is `[bmod] version` in each module's `bmod.toml`. Update checks compare the installed
version with `bmod.toml` on the source's `main` branch. The Skills CLI's `skills-lock.json` records the source and ref
of each installed skill. `/bmad setup` reconciles everything: it updates `_bmad/`, runs migrations, removes retired
skills (`retired.toml`), and moves customizations of renamed skills. Pinning works through a git tag (`#v7.0.0`).
Removal goes through the BMad agent (with a preview) or `npx skills remove`. The npm wrapper has no uninstall. v6 had
its own manifests (`_bmad/_config/manifest.yaml`, CSV manifests) and an `uninstall` command; v4 had
`.bmad-core/install-manifest.yaml` with file hashes and `.bak` backups.

### Cited Findings
- **FACT (v7):** `bmod.toml [bmod]` holds `code`, `version` (SemVer, no `-dev` and no `+build`), `update_source`
  (`github:`, `https://`, `file:`, or `plugin:`), `skills`, `required_skills` (optionally with a minimum version and a
  cross-repo source), `recommended_skills`, and `scripts` (installed by setup into `_bmad/<code>/scripts/`).
  "Update checks read `bmod.toml` from the `main` branch."
  — [docs/reference/module-files.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/reference/module-files.md)
- **FACT (v7):** Update routes: `/bmad setup` "checks each installed module's version and runs `npx skills update` for
  you when a newer version is available". `npx bmad-method update` "re-adds each installed module whole while keeping
  updates scoped to the coding tools already holding BMad". After a manual update, `/bmad setup` must be run so that
  `_bmad/` stays in sync. "Restart your coding tool if its skill list needs refreshing."
  — [install-bmad.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/start/install-bmad.md)
- **FACT (v7):** "`update` keeps each listed module on the branch or tag the project's `skills-lock.json` recorded for
  it". A third-party module "is re-added from the source and ref the project's `skills-lock.json` recorded". A module
  re-added this way "gets back any skill removed from it by hand". "After adding or updating any skill by any route,
  ask the BMad Agent to update. Only it reconciles what is installed."
  — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer)
- **FACT (v7):** Pinning: `npx skills add bmad-code-org/BMAD-METHOD/skills/core-tools#<tag> --skill '*'`.
  `npx skills update` keeps a pinned install on its tag, and `/bmad status` reports `pinned` and prints the upgrade
  command. `#dev` tracks unreleased commits.
  — [install-bmad.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/start/install-bmad.md)
- **FACT (v7):** `startup_check.py` runs update checks with "a 24-hour git-clean OS cache and per-version SemVer
  snooze". Setup reports pinned or duplicate installs, cleans up retired skills, and runs ordered `migration-<n>.toml`
  migrations (with a v6 backup to `.v6-v7-migration-backup-<datetime>/`).
  — [CL v7.0.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT (v7):** "`status` and `update` take a few seconds. The `bmad` skill's setup script reads each module's record
  from GitHub in parallel on every call." — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer)
- **FACT (v7):** Plugin installs: "update through your coding tool's plugin manager and then run `bmad setup` …
  `bmad setup` defers plugin updates to the marketplace and does not overwrite plugin-managed copies."
  — [install-bmad.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/start/install-bmad.md)
- **FACT (v7):** Removal: "Ask the BMad Agent to remove a module (it previews every affected skill folder, lock entry,
  and `_bmad/<code>/`, and preserves `_bmad/custom/`), or run `npx skills remove` … This installer has no uninstall
  command and never removes anything." — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer).
  A global removal "deletes those global skill folders for every project on your machine".
  — [docs/customize/add-modules.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/customize/add-modules.md)
- **FACT (v7):** v6 → v7: the v7 installer detects `_bmad/_config/manifest.yaml`, warns, and points to
  `npx bmad-method@6 install`. v6.12 stays maintained for bug fixes on branch `V6.12`.
  — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer); [CL v7.0.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT (v6, historic 2026-02 to 2026-10):** The npm package `bmad-method@6.12.4` had the bins `bmad` and `bmad-method`
  (`tools/installer/bmad-cli.js`) and the commands `install`, `status`, and `uninstall`. `manifest-generator.js` writes
  `_bmad/_config/manifest.yaml` (install info and module versions) plus a skill-manifest CSV.
  — [V6.12 package.json](https://github.com/bmad-code-org/BMAD-METHOD/blob/V6.12/package.json);
  [V6.12 tools/installer/core/manifest-generator.js](https://github.com/bmad-code-org/BMAD-METHOD/blob/V6.12/tools/installer/core/manifest-generator.js)
- **FACT (v6):** `bmad uninstall` with interactive and non-interactive modes arrived in 6.0.0 (2026-02-17), after a
  user request ("A simple way to uninstall it", issue #1648).
  — [CL 6.0.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md);
  [#1648](https://github.com/bmad-code-org/BMAD-METHOD/issues/1648)
- **FACT (v6):** Release channels: `npx bmad-method@next install` (6.1.0) gives "the latest tip of main".
  — [CL 6.1.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT (v4, historic 2025):** The installer copied `.bmad-core/` and wrote an install manifest
  (`install-manifest.yaml`) with a SHA-256 hash (truncated to 16 hex characters) per file. On update it checked for
  modified files and wrote `.bak` backups. Expansion packs went to `.<packId>/` folders.
  — [v4.44.3 tools/installer/lib/file-manager.js](https://github.com/bmad-code-org/BMAD-METHOD/blob/v4.44.3/tools/installer/lib/file-manager.js);
  [v4.44.3 installer.js](https://github.com/bmad-code-org/BMAD-METHOD/blob/v4.44.3/tools/installer/lib/installer.js).
  v4 also had `npx bmad-method update-check` and a "Fast Update Mode" (CL v4 sections).
  — [CL v4.x](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)

### Inferences
- BMAD now couples skill versions and runtime version with a **runtime reconciliation skill** (`bmad setup`) plus a
  version record that ships inside the skill bundle (`bmod.toml`). This is close to SHADE Kit's contract check
  (`shade-kit version --json`), but goes further: BMAD auto-updates, migrates, and deletes retired skills. Each of those
  is a write, which SHADE Kit's P2/P7 rules would put under explicit CLI control.
- Update checks read `main`, not the release tag. A user pinned to a tag is reported as `pinned`, and an unpinned user
  drifts to `main`. For SHADE Kit, where skills must match the CLI's tag, BMAD's "follow main" default would be the
  wrong default.

### Gaps
- I could not verify the exact `skills-lock.json` schema (it is defined by vercel-labs/skills, which I did not read).
- I did not read the exact v4 tag release dates (marked "2025" from issue dates such as #474 of 2025-08-18).

---

## Q3: Does BMAD use Claude Code plugins/marketplaces, the Agent Skills standard, or other agent-native channels? How did the approach change across v4, v6, and v7, and why?

### Takeaway
BMAD moved from (v4) generating agent-specific command/rule files from YAML/Markdown agents, through (v6.1) "everything
installs as a skill" in native Agent Skills format with its own Node installer, to (v7) a "ground-up rebuild on the open
Agent Skills format" where the repo is the package. In v7 the npm installer is reduced to a wrapper over the Vercel
Skills CLI, and native plugin marketplaces are a generated, optional second channel. Along the way BMAD built and then
retired a remote module registry (v6.3 → v6.7). The README went from "installer" to "three routes" and back to
"installer first" (v7.0.0 docs, #3307).

### Cited Findings
- **FACT (v4, historic):** v4 generated per-IDE files from `install.config.yaml`: Cursor `.cursor/rules/bmad/`,
  Claude Code `.claude/commands/BMad/`, Windsurf `.windsurf/workflows/`, Cline `.clinerules/`, Gemini CLI
  `.gemini/commands/BMad/`, Copilot `.github/chatmodes/`, Roo/Kilo "custom-modes", Codex "project-memory", and OpenCode
  "jsonc-config". For Codex and OpenCode it injected a marker section (`<!-- BEGIN: BMAD-AGENTS-OPENCODE -->`) into
  `AGENTS.md` and advised: "Commit `.bmad-core` and `AGENTS.md` if you want teammates to share the same configuration."
  — [v4.44.3 install.config.yaml](https://github.com/bmad-code-org/BMAD-METHOD/blob/v4.44.3/tools/installer/config/install.config.yaml);
  [v4.44.3 ide-setup.js](https://github.com/bmad-code-org/BMAD-METHOD/blob/v4.44.3/tools/installer/lib/ide-setup.js)
- **FACT (v4):** Web use: "Save or clone the full stack team file (`dist/teams/team-fullstack.txt`) … Create a new
  Gemini Gem or CustomGPT". — [v4.44.3 README](https://github.com/bmad-code-org/BMAD-METHOD/blob/v4.44.3/README.md)
- **FACT (v6 alpha, historic):** The install folder moved from `.bmad` to `_bmad` because "dot folders are commonly
  filtered out by AI systems". — [CL 6.0.0-alpha.17](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT (v6):** In 6.0.2, Codex moved from `.codex/prompts` to `.agents/skills` "to align with Codex CLI changes"
  (#1729). In 6.1.0 (2026-03-12): "Everything now installs as a skill", "Migrate all remaining platforms to native
  Agent Skills format (#1841)", and the terminology went from "commands" to "skills". In 6.5.0: "All platforms that
  support the cross-tool `.agents/skills/` standard now use it (#2313)".
  — [CL](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT (v6):** In 6.3.0, the module source of truth moved "from bundled config to remote marketplace registry"
  (`bmad-plugins-marketplace`, #2228), with a community module browser (#2229). In 6.7.0 (2026-05-17): "Remote
  marketplace registry fully retired. The installer makes zero network calls to
  `bmad-code-org/bmad-plugins-marketplace` … The bundled `bmad-modules.yaml` at the repo root is the single source".
  — [CL v6.3.0, v6.7.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT (v6):** The V6.12 branch has a `.claude-plugin/marketplace.json` with a plugin `bmad-method-analyze-plan-build`
  (source `./`, version 6.12.4). Issue #2677 shows that users installed v6.10 BMAD as Claude Code plugins
  (`bmad-method-lifecycle`, `bmad-analysis`).
  — [V6.12 .claude-plugin/marketplace.json](https://github.com/bmad-code-org/BMAD-METHOD/blob/V6.12/.claude-plugin/marketplace.json);
  [#2677](https://github.com/bmad-code-org/BMAD-METHOD/issues/2677)
- **FACT (v6, around Sept 2026):** At one point the README offered "Choose one install route" (`npx skills add`, the
  Claude marketplace, or the Codex marketplace) and "no longer mentions `npx bmad-method install` anywhere". Users then
  could not find out how to add official modules (#2841, closed 2026-11-27).
  — [#2841](https://github.com/bmad-code-org/BMAD-METHOD/issues/2841)
- **FACT (v7):** "BMad v7 is a ground-up rebuild on the open Agent Skills format." "The repository is the
  installation." "The legacy v6 npm installer is replaced by a v7 Skills CLI wrapper." Per-skill
  `module-manifest.toml` files gave way to one `bmod.toml` per module.
  — [CL v7.0.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT (v7):** The README gives as the reason: "No lock-in — plays well with any skill — Built on the open Agent
  Skills format". It also says native plugins need "only `uv` …, no Node.js".
  — [README](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/README.md)
- **FACT (v7):** Native marketplaces live in the generated repo `bmad-code-org/bmad-plugins` ("Direct PRs to generated
  plugin directories here will be overwritten on release"). It has 7 modular plugins with "zero overlapping skills"
  (`bmad-core-tools` required) plus a self-contained `plugins/bmad` bundle for the Anthropic and OpenAI portals and for
  Antigravity/Cursor. That bundle is "intentionally omitted from the self-hosted marketplace.json catalogs so
  marketplace users do not hit duplicate skill copies". A `sync.yml` workflow rebuilds from upstream `main` every 6
  hours and opens a PR. The build rewrites each skill's `bmod.toml` sources to `plugin:<name>`.
  — [bmad-plugins README](https://github.com/bmad-code-org/bmad-plugins)
- **FACT (v7):** In `bmad-plugins/.claude-plugin/marketplace.json`, the marketplace is named `bmad` and the plugins have
  `"version": "7.2.1"`, `"source": "./plugins/core-tools"` (relative path, so no git-ref pinning per plugin), and
  `"strict": true`. — [bmad-plugins marketplace.json](https://github.com/bmad-code-org/bmad-plugins/blob/main/.claude-plugin/marketplace.json)
- **FACT (v7):** Per-agent plugin commands: Claude Code `/plugin marketplace add bmad-code-org/bmad-plugins` then
  `/plugin install bmad-core-tools@bmad` (or `claude plugin install … --marketplace …`); Codex
  `codex plugin marketplace add bmad-code-org/bmad-plugins` plus `/plugins`; Copilot CLI `copilot plugin marketplace add …`
  plus `copilot plugin install bmad-core-tools@bmad`; Qwen `qwen extensions install bmad-code-org/bmad-plugins:bmad-core-tools`;
  Cursor: register `.cursor-plugin/marketplace.json`; Antigravity: `git clone --depth 1 … bmad-plugins.git` then
  `agy plugin install ./bmad-plugins/plugins/bmad`. Claude Code namespaces commands (`/bmad-core-tools:bmad setup`).
  — [install-bmad.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/start/install-bmad.md)
- **FACT (v7.2.1):** "When a module's catalog `source` uses `plugin:`, `bmad` setup now offers to install it from the
  active plugin marketplace" (#3393). The v7.0.0 docs (#3307) "Prioritize `npx bmad-method` and whole-module
  `npx skills add` commands ahead of collapsible native plugin marketplace examples".
  — [CL v7.2.1, v7.0.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)

### Inferences
- The "why" of the v7 shift is stated only as marketing (open format, no lock-in) plus the 6.1.0 note that Codex had
  dropped prompts. The concrete pain the maintainers addressed shows in the issue history (Q5): stale files after
  update, per-IDE duplication, keeping a 48-platform path table in sync, and plugin installs that lacked the runtime.
  Handing the per-agent path table to the Skills CLI removes that maintenance burden from BMAD.
- BMAD treats the plugin marketplaces as a **generated mirror** of the canonical skills tree, not as the source. This
  is a viable pattern for SHADE Kit: one `skills/` source plus a generated marketplace manifest per agent.
- For Antigravity, even BMAD uses "clone, then install from a local path". This supports the open point in SHADE Kit
  concept §8/§9 that `agy plugin install` documents no ref: BMAD's workaround is a local clone, so the user picks the
  commit by hand.

### Gaps
- I found no maintainer blog post or ADR that explains in prose why the npm installer was replaced by the Skills CLI
  wrapper. The CL and README are the only stated rationale.
- When the first `.claude-plugin/marketplace.json` appeared in BMAD-METHOD is not pinned down (the 6.10 plugins in #2677
  prove it existed by about 2026-08). I did not run `git log` on that file.

---

## Q4: Which agents/IDEs does BMAD support, and how does it generate per-agent formats from one source?

### Takeaway
Since v6.1 there is no per-agent generation of skill content: the same `SKILL.md` directory is copied (or linked) into
each tool's skills folder. Only the folder differs, plus a few agent-specific "pointer" files in v6 (Copilot
`.github/agents/*.agent.md`, OpenCode `.opencode/commands/*.md`). In v6 BMAD kept this path table itself (48 platforms
in `platform-codes.yaml`). In v7 it delegates the table to the Skills CLI's agent list. Plugin packaging is generated by
`release.py` in `bmad-plugins`.

### Cited Findings
- **FACT (v6.12):** `tools/installer/ide/platform-codes.yaml` lists 48 platforms, each with `target_dir` (project) and
  `global_target_dir` (user). Examples: Claude Code `.claude/skills` / `~/.claude/skills`; Codex `.agents/skills` /
  `~/.codex/skills`; Cursor `.agents/skills` / `~/.agents/skills`; Antigravity `.agent/skills` /
  `~/.gemini/antigravity/skills`; Antigravity CLI (AGY) `.agents/skills` / `~/.gemini/antigravity-cli/skills`. Header
  comment: "Paths verified against each tool's primary docs as of 2026-04-25."
  — [V6.12 platform-codes.yaml](https://github.com/bmad-code-org/BMAD-METHOD/blob/V6.12/tools/installer/ide/platform-codes.yaml)
- **FACT (v6.7.0):** "OpenCode and GitHub Copilot pointer files — Generic `installCommandPointers()` … OpenCode gets
  `.opencode/commands/<id>.md` for every skill; Copilot gets `.github/agents/<id>.agent.md` for persona agents only".
  In 6.0.0: "dedicated GitHub Copilot installer that generates enriched `.agent.md`, `.prompt.md` files".
  — [CL](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT (v6):** Antigravity CLI (AGY) got its own picker entry, separate from the Antigravity IDE, "so the two never
  collide" (#2551). — [CL v6.12.0 section](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- **FACT (v7):** "The agent list is the skills CLI's own, copied into `agents.json` from the skills CLI version this
  installer ships with. … Many agents (Codex, Cursor, Gemini CLI, GitHub Copilot and others) read the same
  `.agents/skills` folder; the skills CLI writes it once however many of them you pick."
  — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer)
- **FACT (v7):** Native plugin targets: Claude Code, OpenAI Codex, GitHub Copilot CLI, Qwen Code, Cursor, and
  Antigravity (standalone bundle). — [bmad-plugins README](https://github.com/bmad-code-org/bmad-plugins)
- **FACT (v7):** Skills that need runtime logic call Python with PEP 723 inline dependencies through `uv run`
  ("each shipped script … declares its own dependencies inline (PEP 723) so `uv run` works"). The scripts ship inside
  the skill folders and are copied by setup into `_bmad/<code>/scripts/`.
  — [pyproject.toml](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/pyproject.toml);
  [module-files.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/reference/module-files.md)

### Inferences
- BMAD confirms that one `SKILL.md` source can serve many agents unchanged once they all read the Agent Skills format.
  The remaining per-agent differences are folder paths, plugin manifests, and command namespacing (`/plugin:skill` in
  Claude Code). SHADE Kit's P8 approach (inline agent-specific notes, one source) matches this.
- The v6 path table needed constant upkeep (dated verification comment, separate AGY entry, Codex path migration).
  Delegating it (v7) is the main gain. For SHADE Kit's four agents, keeping a table in the .NET CLI is cheaper than
  BMAD's 48, but the same drift risk applies.

### Gaps
- I did not check the vercel-labs/skills source for its full agent list and the user-level paths it uses for Copilot CLI
  and Antigravity.

---

## Q5: What user complaints or known problems exist with BMAD's distribution?

### Takeaway
The documented problems cluster around: (1) stale or retired files surviving updates; (2) duplicate skills when several
agent folders or scopes overlap; (3) Windows symlinks/junctions created by the Skills CLI; (4) plugin installs lacking
the per-project runtime that the skills expect; (5) version skew between installed skills and the copied project
runtime; (6) route confusion from changing docs; (7) updates that do more than asked; and (8) prerequisites (Node 22+
**and** `uv`/Python). I found no Reddit or Discord sources.

### Cited Findings
- **FACT:** Stale files: "`quick-update` does not remove files … that have been deleted in the source modules", for
  example `bmad-master` "still shows up as a loadable agent in Claude Code after a quick-update to v6.2.0". A user
  comment: `bmad-init` stayed in `~/.agents/skills/` after 6.3.0, and "the leftover Python script was then breaking
  other skills". The issue was closed in a 90-day backlog sweep ("I am not disputing the bug").
  — [#2032](https://github.com/bmad-code-org/BMAD-METHOD/issues/2032)
- **FACT:** Duplicates across folders: with Codex and Gemini both installed, the same skills landed in `.agents/skills`
  and `.gemini/skills`, and Gemini reported "Skill conflict detected". It was fixed by sharing target paths.
  — [#2028](https://github.com/bmad-code-org/BMAD-METHOD/issues/2028)
- **FACT:** Mixed scopes: `setup.py --remove-retired` "deletes a skill from a global folder although the global module
  still ships it (mixed project/global install)". — [#3356](https://github.com/bmad-code-org/BMAD-METHOD/issues/3356)
- **FACT:** Windows: the Skills CLI in symlink mode stores skills in `.agents/skills/<name>` and makes
  `.claude/skills/<name>` a directory junction. BMAD's cleanup then failed ("Cannot call rmtree on a symbolic link"),
  and nothing was removed from the lock. — [#3123](https://github.com/bmad-code-org/BMAD-METHOD/issues/3123).
  Related Windows issues: [#3120](https://github.com/bmad-code-org/BMAD-METHOD/issues/3120),
  [#3122](https://github.com/bmad-code-org/BMAD-METHOD/issues/3122),
  [#3124](https://github.com/bmad-code-org/BMAD-METHOD/issues/3124) (read-only files),
  [#3344](https://github.com/bmad-code-org/BMAD-METHOD/issues/3344) (`skills-lock.json` rewritten with CRLF, a
  whole-file diff). The installer README advises `--copy` for symlink errors on Windows.
- **FACT:** Plugin route without runtime: Claude-plugin-installed skills (v6.10) call
  `{project-root}/_bmad/scripts/resolve_customization.py`, "a path only the npx installer creates". There are 102 call
  sites, and three scripts are affected. Fallbacks hid the failure: "the primary path can be dead indefinitely and
  nothing reports it". — [#2677](https://github.com/bmad-code-org/BMAD-METHOD/issues/2677)
- **FACT:** Skew between skills and the copied runtime: "Stale project render_skill.py exits 0 on v7 templates, leaving
  unresolved `{{ rendered(...) }}` links". — [#3209](https://github.com/bmad-code-org/BMAD-METHOD/issues/3209) (title)
- **FACT:** Update side effects: "7.1.0 -> 7.2.0 automatically add creative module (using /skill:bmad update)", even
  though the user had not installed the optional module.
  — [#3392](https://github.com/bmad-code-org/BMAD-METHOD/issues/3392)
- **FACT:** Route confusion: the README offered three routes and dropped the installer, and users could not install
  official modules on top of a Skills-CLI or plugin core.
  — [#2841](https://github.com/bmad-code-org/BMAD-METHOD/issues/2841)
- **FACT:** Per-project copies and upgrade friction (v6): the global-install request says "The upgrade path deletes
  `_bmad/`, destroying custom agents" and "`npx bmad-method install` copies 4MB of identical files into every project".
  It proposed `~/.bmad` plus `link`/`unlink` symlinks. It was closed unimplemented in the backlog sweep.
  — [#1728](https://github.com/bmad-code-org/BMAD-METHOD/issues/1728)
- **FACT:** Skills CLI parsing pitfalls: a `SKILL.md` frontmatter YAML error made `npx skills add` silently skip a skill
  ([#3130](https://github.com/bmad-code-org/BMAD-METHOD/issues/3130)), and "`npx skills update` skips the `bmad` skill
  because a test fixture is also named `bmad`" ([#3003](https://github.com/bmad-code-org/BMAD-METHOD/issues/3003)).
- **FACT:** Files in git: `_bmad/render/` was not gitignored and "makes bmad-build stop on a dirty tree"
  ([#3149](https://github.com/bmad-code-org/BMAD-METHOD/issues/3149), [#3048](https://github.com/bmad-code-org/BMAD-METHOD/issues/3048)).
  Renderer output "carries machine-absolute paths"
  ([#2596](https://github.com/bmad-code-org/BMAD-METHOD/issues/2596)). A failed v6 migration backup could lead to
  `git add -A` committing `_bmad/` including personal config
  ([#3336](https://github.com/bmad-code-org/BMAD-METHOD/issues/3336)).
- **FACT:** Node/runtime failures in the npm-installer era: "ERR_REQUIRE_ESM crash on npx bmad-method@alpha install
  (Node 20+)" ([#1254](https://github.com/bmad-code-org/BMAD-METHOD/issues/1254)), "Installation failed: glob is not
  defined" ([#474](https://github.com/bmad-code-org/BMAD-METHOD/issues/474), 2025-08), and the headless
  `install --yes` silently installed nothing in 6.12.1 ([#3064](https://github.com/bmad-code-org/BMAD-METHOD/issues/3064)).
- **FACT:** Prerequisites today: Node.js 22+ for the installer and Skills CLI, plus `uv`/Python 3.11+ for setup and
  scripts. Plugins avoid Node but still need `uv`.
  — [install-bmad.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/start/install-bmad.md)
- A web search for Reddit/Discord complaints returned only docs and mirrors, no community threads.
  — [web search results, e.g. docs.bmad-method.org](https://docs.bmad-method.org/start/install-bmad/)

### Inferences
- Most of BMAD's distribution bugs come from **state outside the skill folders** that must be kept in step with them:
  `_bmad/` scripts, lock files, retired-skill cleanup, junctions. SHADE Kit's CLI-based runtime avoids copied scripts,
  but the analogue is CLI ↔ skills version skew. The contract check catches it, where BMAD's #2677 shows silent
  fallbacks hiding it.
- Several bugs (#2032, #1728) were closed by a stale sweep, not fixed. Some distribution pain may persist without open
  issues.

### Gaps
- No Reddit or Discord summaries found. Community sentiment beyond GitHub issues is unverified.
- I did not count all install-related issues, so I have no quantitative picture.

---

## Q6 (objective): Per mechanism, biggest advantage and strongest counterargument, as observed for BMAD and as they apply to SHADE Kit

### Takeaway
BMAD has used five mechanisms: (A) its own npm installer that copies into the project (v4–v6.12, abandoned for v7);
(B) a remote module registry/marketplace (v6.3–v6.7, abandoned); (C) the Vercel Skills CLI with a thin npm wrapper
(v7, primary); (D) native agent plugin marketplaces from a generated mirror repo (v6.x experimental, v7 secondary);
(E) web bundles for Gems and GPTs (v4, v6.8+, niche). For SHADE Kit, (C) adds a Node dependency next to .NET and
follows `main` by default. (D) matches SHADE Kit's "proposed" plugin route and is BMAD's Node-free path. (A) is closest
to the planned `shade-kit install`, and BMAD's history with it shows what goes wrong.

### Cited Findings

**(A) Own npm installer that writes into the project (v4 `.bmad-core/` + IDE files; v6 `_bmad/` + per-tool skills dirs; abandoned in v7.0.0)**
- Biggest advantage (BMAD): full control of the layout, the manifests, and the update logic, including hash-based
  modified-file detection and `.bak` backups (v4) and an `uninstall` command (v6.0).
  — [v4 file-manager.js](https://github.com/bmad-code-org/BMAD-METHOD/blob/v4.44.3/tools/installer/lib/file-manager.js);
  [CL 6.0.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- Strongest counterargument (BMAD): the copy-and-overwrite updater left stale or retired files that broke other skills
  (#2032), and BMAD had to maintain a 48-platform path table itself
  ([#2032](https://github.com/bmad-code-org/BMAD-METHOD/issues/2032);
  [platform-codes.yaml](https://github.com/bmad-code-org/BMAD-METHOD/blob/V6.12/tools/installer/ide/platform-codes.yaml)).
  v7 replaced it: "The legacy v6 npm installer is replaced by a v7 Skills CLI wrapper"
  ([CL v7.0.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)).
- For SHADE Kit (inference): a `shade-kit install` built into the .NET CLI gets the same control. It can fetch skills of
  exactly the CLI's tag (strict version coupling) with no Node. The counterargument is that SHADE Kit then owns the
  per-agent user-level path table for four agents and must delete retired skills on update itself (a manifest of
  installed skills is needed; BMAD's #2032 shows what happens without one).

**(B) Remote module registry / marketplace index (`bmad-plugins-marketplace`, v6.3.0 → retired v6.7.0)**
- Biggest advantage (BMAD): module discovery, including a community browser, without releasing the installer
  ([CL v6.3.0 #2228, #2229](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)).
- Strongest counterargument (BMAD): it was retired after about 5 weeks. The installer now "makes zero network calls" to
  it, and a bundled `bmad-modules.yaml` is "the single source"
  ([CL v6.7.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)). The stated reason is only that
  move. A network-failure fallback was needed from the start (#2228).
- For SHADE Kit (inference): not relevant. SHADE Kit Core ships one skill set and no third-party modules.

**(C) Vercel Skills CLI (`npx skills add owner/repo/path --skill '*'`) + thin `npx bmad-method` wrapper (v7, primary)**
- Biggest advantage (BMAD): one agent-neutral installer that already knows the skills folders of dozens of agents,
  writes `.agents/skills` once and links the rest, records source/ref in `skills-lock.json`, and supports tag pinning
  (`#v7.0.0`). "The repository is the installation."
  — [bmad-installer README](https://github.com/bmad-code-org/bmad-installer);
  [install-bmad.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/start/install-bmad.md)
- Strongest counterargument (BMAD): a third-party layer that BMAD must work around: Windows junctions break cleanup
  (#3123); `npx skills update` "can add agents whose folders happen to be in the project"; frontmatter or name quirks
  silently skip skills (#3130, #3003); telemetry goes to skills.sh by default; and a Node 22+ prerequisite.
  — [#3123](https://github.com/bmad-code-org/BMAD-METHOD/issues/3123);
  [bmad-installer README](https://github.com/bmad-code-org/bmad-installer)
- For SHADE Kit (inference): it would cover all four agents' paths for free and pin to the release tag through `#v<SemVer>`.
  But it adds Node next to a .NET single-file binary, defaults to project scope (SHADE Kit decided user level), and its
  update path follows the lock's ref, not the installed CLI's version. `shade-kit install` could shell out to it, but
  then inherits Windows symlink issues and telemetry.

**(D) Native agent plugin marketplaces (v6: `.claude-plugin/marketplace.json` in the main repo; v7: generated `bmad-plugins` mirror for Claude Code, Codex, Copilot CLI, Qwen, Cursor, plus Antigravity via local clone)**
- Biggest advantage (BMAD): no Node ("only `uv` is required"), and install and update go through the agent's own plugin
  manager ("`bmad setup` defers plugin updates to the marketplace").
  — [README](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/README.md);
  [install-bmad.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/docs/start/install-bmad.md)
- Strongest counterargument (BMAD): plugins carry only the skills, not the per-project runtime. In v6.10, plugin skills
  called scripts at `{project-root}/_bmad/…` that "only the npx installer creates", and silent fallbacks hid it (#2677).
  It also needs a separate generated repo, synced every 6 h, with relative sources (no per-tag pin); Claude Code
  namespaces commands (`/bmad-core-tools:bmad`); and Antigravity has no remote install, so users clone and install from
  a local path. v7 docs ranked plugins below the npx routes (#3307).
  — [#2677](https://github.com/bmad-code-org/BMAD-METHOD/issues/2677);
  [bmad-plugins README](https://github.com/bmad-code-org/bmad-plugins);
  [bmad-plugins marketplace.json](https://github.com/bmad-code-org/bmad-plugins/blob/main/.claude-plugin/marketplace.json)
- For SHADE Kit (inference): fits P8 and needs no extra runtime. SHADE Kit's skills call a separately installed CLI, so
  a plugin-only install that has no `shade-kit` binary fails the start check loudly (by design, unlike BMAD's silent
  fallback). But namespacing would change the call form (`/shade-kit-core:shade-kit-new` instead of `/shade-kit-new`),
  which conflicts with the documented `/<name>` call forms. The marketplace must pin plugin versions to the CLI's tag,
  which BMAD's mirror does not do. Antigravity needs a clone like BMAD's.

**(E) Web bundles (v4 `dist/teams/*.txt`; v6.8+ zipped bundles for Gemini Gems / Custom GPTs, separate release tag)**
- Biggest advantage (BMAD): reaches users with no IDE or CLI, and keeps "full IDE schema parity" for planning.
  — [CL v6.8.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- Strongest counterargument (BMAD): no update channel; customizations must go into "the pasted instructions block … so
  updates do not clobber team customizations" (#2423). Its scope is limited to planning bundles.
  — [CL v6.8.0](https://github.com/bmad-code-org/BMAD-METHOD/blob/main/CHANGELOG.md)
- For SHADE Kit (inference): not applicable. The skills depend on the `shade-kit` CLI and repository state (P2), which
  web chat agents cannot run.

### Inferences
- BMAD's path (own installer → registry → Skills CLI + generated plugin mirror) shows that a toolkit with many agents
  and modules gained most from **removing per-agent path upkeep** and from **one canonical skill tree** that other
  channels mirror. SHADE Kit has four agents, one module, and a strict CLI↔skill coupling. For it, the decisive BMAD
  lessons are: (1) keep a record of installed skills so retired ones are deleted on update (#2032); (2) avoid installing
  into both shared `.agents/skills` and agent-specific folders for the same agent (#2028); (3) test Windows link/copy
  behavior (#3123); (4) make skill↔runtime mismatches fail loudly (#2677, #3209), which SHADE Kit's contract check
  already does.
- BMAD never pinned skills to the installer version: its update checks follow `main`. SHADE Kit's "skills from the
  release tag that matches the CLI version" has no direct BMAD precedent apart from the manual `#<tag>` pin.

### Gaps
- No primary-source statement on how many BMAD users install through each route (no telemetry figures published).
- Whether Claude Code / Codex / Copilot plugin installs of BMAD can be pinned to a tag was not checked in BMAD docs
  (BMAD documents none).
