# Generic and additional distribution channels for CLI-coupled agent skills (SHADE Kit)

Scope: channels beyond each agent's own plugin/marketplace system. Research date 2026-12-21. Sources fetched in this
session are cited inline; claims taken from general knowledge and not fetched in this session are marked
**unverified (not fetched)** and repeated under Gaps. SHADE Kit context: .NET 10 CLI `shade-kit` (NuGet dotnet tool
`CreativeCoders.ShadeKitCore.Cli` + single-file binaries per OS on GitHub releases `v<SemVer>`), skills in
`skills/<name>/SKILL.md`, skills call `shade-kit … --json` and check `contract` = 1, so CLI and skills are version-coupled
(concept §8 in `docs/shade-kit-initial-concept.md`).

## Q0. Where must any channel put the files? (skill locations of the four target agents, late 2026)

### Takeaway
Two user-level directories cover all four agents only partly: `~/.agents/skills` is read by Codex and Copilot, Claude Code
reads only `~/.claude/skills`, Antigravity's user path is `~/.gemini/config/skills` (per the `skills` CLI table). Every
installer that targets the four agents writes to at least three locations or uses symlinks. Each agent also has a
machine-wide "admin" location that suits enterprise channels.

### Cited Findings
- Claude Code skill locations: Enterprise (`.claude/skills/<name>/SKILL.md` in the managed settings directory, Linux
  example `/etc/claude-code/.claude/skills/<name>/`), Personal `~/.claude/skills/`, Project `.claude/skills/`, Nested,
  `--add-dir`, Plugin (`/plugin-name:skill-name`), claude.ai account. Precedence: "Enterprise over personal, and personal
  over project." — [Claude Code skills docs](https://code.claude.com/docs/en/skills)
- Codex scans `$CWD/.agents/skills`, parent dirs up to `$REPO_ROOT/.agents/skills`, USER `$HOME/.agents/skills`, ADMIN
  `/etc/codex/skills` ("default admin skills available to each user on the machine"), SYSTEM (bundled `skill-creator`,
  `skill-installer`). "Codex supports symlinked skill folders and follows the symlink target." Docs: "For reusable
  distribution of your own skills, prefer plugins." — [Codex build-skills docs](https://learn.chatgpt.com/docs/build-skills)
  (old URL developers.openai.com/codex/skills now 308-redirects there)
- GitHub Copilot: project `.github/skills`, `.claude/skills`, `.agents/skills`; personal `~/.copilot/skills` or
  `~/.agents/skills`; cloud sessions need personal skills in `.copilot/skills` of the dotfiles repo; the page names no
  org/enterprise skill location. — [GitHub Docs: About agent skills](https://docs.github.com/en/copilot/concepts/agents/about-agent-skills)
- `skills` CLI agent table: Claude Code `.claude/skills/` / `~/.claude/skills/`; Codex and GitHub Copilot in the
  `.agents/skills/` / `~/.agents/skills/` group; Antigravity `.agents/skills/` (project) / `~/.gemini/config/skills/`
  (global); "Universal" `.agents/skills/` / `~/.config/agents/skills/`. — [vercel-labs/skills docs/agents.md](https://github.com/vercel-labs/skills/blob/main/docs/agents.md)
- Third-party CLI-design guideline: "Codex, Cursor, Gemini CLI, Copilot, OpenCode, Amp, and Cline read the project's
  `.agents/skills`. Claude Code reads only `.claude/skills` and `~/.claude/skills`. Installers therefore write to both."
  — [hugomrdias/agents guidelines.md](https://github.com/hugomrdias/agents/blob/main/docs/agent-cli/guidelines.md)
- The repo's own capability table (`docs/agent-capabilities.md`) already records Antigravity's skill format and
  `agy plugin install` without ref (local file, concept §8/§9).

### Inferences
- Any non-plugin channel for SHADE Kit must write (or link) into `~/.claude/skills`, `~/.agents/skills` (Codex +
  Copilot), and the Antigravity user path. A single canonical copy plus symlinks (as `skills` does) or plain copies per
  agent (needed on Windows without symlink rights) are the two implementation patterns.

### Gaps
- Antigravity's documented user-level skill path was not fetched in this session; `~/.gemini/config/skills/` comes only
  from the `skills` CLI table. Check against `docs/agent-capabilities.md` [AG-SKILLS].
- macOS/Windows paths of the Claude Code managed-settings directory were not fetched (the skills page points to
  [managed settings](https://code.claude.com/docs/en/managed-settings)).

## Q1. CLI-embedded skills (`shade-kit install` writes embedded resources, no network)

### Takeaway
This is the pattern that vendor CLIs with agent workflows converge on (Stripe, Railway, Nx, Prisma, Wrangler implement
installation natively; Vercel and Neon wrap the `skills` CLI). It gives exact version coupling for free, because the
skills ship inside the binary whose contract they check. Strongest counterargument: skills can only be updated by
updating the CLI, and the CLI must reimplement per-agent paths, edit protection, and uninstall.

### Cited Findings
- "Provide a setup command that is opt-in and scriptable. Stripe (`stripe agent setup`), Railway (`railway setup agent`,
  `railway skills`), Nx (`nx configure-ai-agents`), Prisma (`prisma skills sync`), Vercel (`vercel skills`), and Neon
  (`neon init`, `neon skills`) all have one." — [hugomrdias/agents guidelines.md](https://github.com/hugomrdias/agents/blob/main/docs/agent-cli/guidelines.md)
  (third-party compilation; individual vendor docs not fetched → each vendor command **unverified** against vendor docs)
- Same source: "`skills` … is the documented install path for Supabase, Sentry, Netlify, Expo, Prisma, and Google
  Workspace CLI. Vercel and Neon run it from their own CLIs. Stripe, Railway, Nx, Prisma, and Wrangler implement
  installation themselves." — [guidelines.md](https://github.com/hugomrdias/agents/blob/main/docs/agent-cli/guidelines.md)
- Recommended native command set: `acme skills install [--target agents|claude…] [--scope project|global] [--force]`,
  `acme skills status --json` (reports "its recorded CLI version, whether it is stale relative to the running CLI, and
  whether someone edited it"), `acme skills uninstall` ("Removes only the files that the CLI installed and that nobody
  has edited"). Rules: "Never install as a side effect", "Protect user edits. Keep a manifest of installed file hashes
  … Railway keeps a hash manifest, and Prisma refuses unmanaged directories", "Detect staleness", "record the CLI
  version in the frontmatter `metadata`. Prisma uses this layout". — [guidelines.md](https://github.com/hugomrdias/agents/blob/main/docs/agent-cli/guidelines.md)
- Same source recommends: "Install the CLI's own skill with native code. Also publish the same skill in a public
  repository, so that `npx skills add <org>/<repo>` works too … Use the same directory layout as `skills` so both tools
  can coexist. Do not write `skills-lock.json`, because `skills` owns that file." — [guidelines.md](https://github.com/hugomrdias/agents/blob/main/docs/agent-cli/guidelines.md)
- Agents ship their own skills embedded too: Codex "SYSTEM | Bundled with Codex" (`skill-creator`, `skill-installer`) —
  [Codex docs](https://learn.chatgpt.com/docs/build-skills); the repo's capability table records that Codex embeds the
  system skill `review-agent` and installs it into `CODEX_HOME/skills/.system` (local `docs/agent-capabilities.md`,
  row 11).
- Supabase's own docs point to `npx skills add supabase/agent-skills`, project scope by default. — [Supabase AI skills](https://supabase.com/docs/guides/ai-tools/ai-skills)
  (from search snippet; page not fetched in full)
- SHADE Kit already uses embedded resources for templates (`Core/Templates/Resources/**/*.md`, logical-name prefix
  `ShadeKit.Templates/`, CLAUDE.md of this repo) — the same mechanism could carry `skills/**`.

### Inferences
- Version coupling: perfect (skills = CLI build). Update story: `dotnet tool update -g …` / new binary, then
  `shade-kit install` (or an automatic staleness notice from `shade-kit version`/`status` on stderr; stdout must stay
  clean because of `--json`). Windows: copy instead of symlink avoids Developer-Mode/admin requirement. Offline: full.
  Supply chain: trust collapses to the one artifact already trusted (NuGet package / release binary); no second fetch.
- It resolves concept §9 "How `install` gives Google Antigravity the skills of the matching tag" without needing
  `agy plugin install` refs.
- Counterargument detail: a skill-only fix requires a CLI release; and users who install skills via a marketplace too
  get duplicates (Claude Code namespaces plugin skills `/plugin:skill`, so `/shade-kit-new` and
  `/<plugin>:shade-kit-new` would coexist).

### Gaps
- Vendor commands (Stripe, Railway, Nx, Prisma, Vercel, Neon, Wrangler) were not checked against each vendor's own docs.
- No example found of a **.NET** dotnet tool that embeds and installs agent skills.

## Q2. CLI downloads skills from the GitHub release asset matching its own version

### Takeaway
Keeps coupling exact (download `…/releases/download/v<version>/skills.zip`) and decouples binary size from skills, but
adds a network dependency, GitHub availability/rate-limit/proxy exposure, and a second artifact to verify. It is what
concept §8 currently proposes ("skills come from the release tag that matches the CLI version").

### Cited Findings
- Tag-pinned skill fetching is a standard feature of generic installers: `gh skill install … --pin <tag|sha>` or
  `skill@v1.2.0`; without version "uses the latest tagged release, falling back to the default branch HEAD". — [gh skill install manual](https://cli.github.com/manual/gh_skill_install)
- `skills` CLI resolves GitHub trees by "anonymous API calls, then `GITHUB_TOKEN`/`GH_TOKEN`, then `gh api` … If API
  access fails, update checks fall back to an authenticated Git clone." — [vercel-labs/skills docs/commands.md](https://github.com/vercel-labs/skills/blob/main/docs/commands.md)
  (shows the rate-limit/auth fallback chain such tools need)
- `skills` lock records "direct downloads as `sourceType: "download"` with their URL", and omits URLs with query strings
  or user info "to avoid committing credentials". — [docs/commands.md](https://github.com/vercel-labs/skills/blob/main/docs/commands.md)

### Inferences
- Version coupling: exact if the CLI builds the URL from its own `AssemblyInformationalVersion`; breaks for
  prerelease/local builds (`feature/*` prereleases from GitVersion have no release) → needs a fallback (embedded copy or
  `--source <path>`).
- Use the plain `https://github.com/<o>/<r>/releases/download/<tag>/<asset>` URL rather than the REST API to avoid the
  API rate limit; honor `HTTPS_PROXY` (.NET `HttpClient` does by default) — both **unverified (not fetched)**.
- Supply chain: publish a SHA-256 alongside the asset or embed the expected hash in the CLI at build time; GitHub
  artifact attestations (`gh attestation verify`) are an option — **unverified (not fetched)**.
- Offline/air-gapped: fails unless combined with Q1 (embedded fallback).

### Gaps
- Did not fetch GitHub rate-limit docs for release-asset downloads vs. API calls; no GitHub issue found on proxy pitfalls
  of skill downloaders.

## Q3. Cross-agent skill installers and registries

### Takeaway
Two mature generic installers exist as of 2026-12: Vercel's `skills` CLI (`npx skills`, 79 agents, lock file with
content hashes and pinned commits) and GitHub CLI's `gh skill` (preview, since v2.90.0, April 2026; pins tags/SHAs,
targets Copilot, Claude Code, Codex, Antigravity and others). Both can install SHADE Kit skills from the public repo at
the matching tag with zero SHADE-specific code. Strongest counterargument: neither knows the CLI version, so coupling is
manual (user must type `@v<version>`), and `skills` adds Node ≥ 22.20 and third-party telemetry to a .NET toolchain.

### Cited Findings
- `skills` CLI: "Supports OpenCode, Claude Code, Codex, Cursor, and 74 more"; "Requires Node.js >= 22.20"; project scope
  by default, `-g` for user scope; commands `add`, `find`, `install` (restore from `skills-lock.json`), `sync` (from npm
  packages), `list`, `use`, `check`, `update`, `remove`, `init`, `config`. — [vercel-labs/skills README](https://github.com/vercel-labs/skills)
  (repo: 44,548 stars, pushed 2026-12-21, via `gh api`)
- Pinning: `npx skills add owner/repo@v1.2.3 --skill my-skill` ("Pin a tag or full commit SHA"); lock v2 stores
  `computedHash` (SHA-256 over files) and `commit`; `install` fetches that commit; `update` advances it. — [README](https://github.com/vercel-labs/skills) / [docs/commands.md](https://github.com/vercel-labs/skills/blob/main/docs/commands.md)
- Install mode: symlink by default to one canonical copy, `--copy` "for environments without symlinks". — [docs/commands.md](https://github.com/vercel-labs/skills/blob/main/docs/commands.md)
- Security: public GitHub installs/updates check skills.sh security audits; "Medium-or-higher risk, Socket alerts, or
  warn/fail results print details … and prompt before installing (with `-y` or no TTY, `skills` warns and installs)";
  `--bypass-audit`, and `DO_NOT_TRACK=1`/`DISABLE_TELEMETRY=1` also skip audits. Telemetry is on by default. — [docs/commands.md](https://github.com/vercel-labs/skills/blob/main/docs/commands.md), [README](https://github.com/vercel-labs/skills)
- `skills sync` links skills from npm dependencies (`skills/<name>/SKILL.md` in the package) into `.agents/skills/`,
  so skills "update with the package"; `package.json` `"skills": [...]` array spec. — [docs/commands.md](https://github.com/vercel-labs/skills/blob/main/docs/commands.md)
- Criticism (as of `skills@1.7.0`): "No version matching … `update` skips local and `node_modules` sources"; "Runtime
  fetch … Skills from git sources follow a mutable branch"; "Third-party telemetry"; "Overwrites edits"; "Automatic
  consent. Under a detected agent, `skills` assumes `-y`." Usage: "about 28 million downloads in the month to
  2026-09-29". — [guidelines.md](https://github.com/hugomrdias/agents/blob/main/docs/agent-cli/guidelines.md)
  (historic, refers to 1.7.0; the current README now documents `commit` pinning in the lock and `sync` for npm, so part
  of this criticism is outdated — conflict noted)
- `gh skill install`: discovers `skills/*/SKILL.md`; flags `--agent`, `--scope project|user`, `--pin`, `--dir`, `--all`,
  `--force`, `--from-local`, `--upstream`; default agent non-interactive `github-copilot`; injects source-tracking
  metadata into the installed SKILL.md frontmatter; `gh skill update` uses it. Subcommands: install, list, preview,
  publish, search, update (cli/cli source tree). — [gh skill install manual](https://cli.github.com/manual/gh_skill_install);
  `gh api repos/cli/cli/contents/pkg/cmd/skills`
- `gh skill` is in preview, needs GitHub CLI ≥ v2.90.0; supported hosts include Copilot, Claude Code, Cursor, Codex,
  Gemini CLI, Antigravity. — [GitHub changelog 2026-04-16](https://github.blog/changelog/2026-04-16-manage-agent-skills-with-github-cli/)
  (via search snippet)
- Other aggregators/installers seen: skills.sh directory, skillsmp.com, tessl.io registry, gotskills.sh, Karanjot786
  `agent-skills-cli` ("45 coding agents"), Codex's built-in `$skill-installer`, Gemini CLI `gemini skills install`. —
  search results [skillsmp](https://skillsmp.com/skills/cli-cli-skills-gh-skill-skill-md), [tessl](https://tessl.io/registry/skills/github/gsd-build/gsd-2/gh),
  [agent-skills-cli](https://github.com/Karanjot786/agent-skills-cli), [Codex docs](https://learn.chatgpt.com/docs/build-skills)
  (aggregators not examined in depth → their pinning/trust models **unverified**)

### Inferences
- Zero-cost "secondary" channel: SHADE Kit's repo already has the `skills/<name>/SKILL.md` layout both installers
  discover, so `npx skills add CreativeCoders…/shade-kit-core@v<ver> -g` and
  `gh skill install … --pin v<ver> --scope user --all` should work without changes (not tested). Docs should print the
  exact command with the version the CLI reports.
- `gh skill` is the better fit for a .NET audience than `skills`: no Node, no third-party telemetry, uses existing `gh`
  auth; but it is preview.
- `shade-kit install` could shell out to `gh skill install --pin v<own version>` when `gh` is present (Vercel/Neon do
  the analogous wrap of `skills`) — but that adds an external dependency to the one command that must always work.

### Gaps
- Smithery's and skills.sh's handling of version pins and security audits was not fetched. `openskills` was not
  researched (no budget).
- Whether `gh skill install --agent antigravity` writes the same path as `agy` reads was not verified.

## Q4. Package managers for the CLI (+ skill files)

### Takeaway
Package managers solve CLI delivery and updates, but none of them can reliably place files in each user's agent home
directories (they install into their own prefix and run as a different user/without hooks). The practical pattern is:
package manager delivers the CLI with the skills embedded → user runs `shade-kit install`. Strongest counterargument:
each extra manager (Homebrew tap, winget, Scoop, npm wrapper) is release-pipeline work per manager, while the .NET
audience already has `dotnet tool`.

### Cited Findings
- npm-packaged skills: `skills sync` discovers `skills/<name>/SKILL.md` and `dist/skills/<name>/SKILL.md` in installed
  npm packages and links them, so skills "update with the package"; Prisma ships skills this way. — [vercel-labs/skills docs/commands.md](https://github.com/vercel-labs/skills/blob/main/docs/commands.md),
  [guidelines.md](https://github.com/hugomrdias/agents/blob/main/docs/agent-cli/guidelines.md)
- Guideline warns: "Never install as a side effect. Do not write skills or edit `AGENTS.md` or `CLAUDE.md` from …
  `postinstall` scripts." — [guidelines.md](https://github.com/hugomrdias/agents/blob/main/docs/agent-cli/guidelines.md)

### Inferences (general knowledge, **unverified (not fetched)** in this session)
- dotnet tool (NuGet): already shipped; tool package content lives under `~/.dotnet/tools/.store/<id>/<ver>/`, so
  skills packed as content are readable next to the assembly — but no install hook exists, so `shade-kit install` is
  still needed. Requires the .NET 10 runtime (not for the single-file binaries). Windows/macOS/Linux: yes. Offline: via
  local NuGet feed (`--add-source`).
- Homebrew tap: formula installs into the Cellar; formula can ship `share/shade-kit/skills` and print a `caveats` hint
  to run `shade-kit install`; Linux+macOS only. Writing into `~` from a formula is against Homebrew conventions.
- winget: manifest points to a portable exe/zip; no post-install scripting for portable packages; Windows only;
  submission review at microsoft/winget-pkgs.
- Scoop: bucket JSON manifest with `post_install` scripts (could run `shade-kit install`); Windows only; own bucket
  repo is cheap.
- npm wrapper around native binaries (pattern of esbuild/biome: platform-specific optionalDependencies): gives `npx`
  reach and `skills sync` compatibility, but adds Node to a .NET tool.
- uv/pipx, Nix, apt/rpm: possible but no audience fit for a .NET CLI; Nix flakes would be the only one with
  reproducible pinning of CLI+skills together.

### Gaps
- No fetched source for Homebrew/winget/Scoop/dotnet-tool file-placement rules; a follow-up should cite
  docs.brew.sh, learn.microsoft.com (winget manifest schema, dotnet global tools), and the Scoop wiki.
- No example found of a package manager formula that installs agent skills into user dirs.

## Q5. Git-based channels (clone+symlink, submodule/subtree, vendoring into repos, templates)

### Takeaway
Git channels are trivially available (the repo is public, tags exist) and all agents follow symlinks or read project
directories, but every git-based variant either violates SHADE Kit's Decided rule "nothing is installed into a
repository" (vendoring, submodules, templates) or leaves coupling to the user (clone + `git checkout v<ver>`).

### Cited Findings
- Codex follows symlinked skill folders ("follows the symlink target when scanning these locations"). — [Codex docs](https://learn.chatgpt.com/docs/build-skills)
- Project scope is the default of `skills` ("Committed and shared with the team"), project-level `.claude/skills`,
  `.agents/skills`, `.github/skills` are read by the agents. — [docs/commands.md](https://github.com/vercel-labs/skills/blob/main/docs/commands.md),
  [GitHub Docs](https://docs.github.com/en/copilot/concepts/agents/about-agent-skills)
- Copilot cloud sessions only see personal skills via a dotfiles repo (`.copilot/skills`). — [GitHub Docs](https://docs.github.com/en/copilot/concepts/agents/about-agent-skills)
- `skills` docs have a troubleshooting section on submodules (exists, content not fetched). — [README](https://github.com/vercel-labs/skills)
- Concept §8: "nothing is installed into a repository. **Decided.**" — local `docs/shade-kit-initial-concept.md`

### Inferences
- clone + symlink (`git clone --branch v<ver>` to `~/.local/share/shade-kit/skills`, symlinks into agent dirs): cheap,
  updatable with `git fetch && checkout`, but Windows symlinks need Developer Mode or admin (junctions work for
  directories) — **unverified (not fetched)**.
- Vendoring into project repos matches the team-sharing default of `skills`/`gh skill` and makes cloud agents
  (Copilot coding agent, Codex cloud) work without user-level installs — a real advantage SHADE Kit currently forgoes.
  But it conflicts with the Decided §8 rule and with P7 (kit never commits).
- `dotnet new` template / GitHub template repo: one-shot copy, no update path; poor fit for coupled skills.

### Gaps
- No fetched source on Windows symlink behavior of each agent.

## Q6. MCP-based delivery (`shade-kit mcp`)

### Takeaway
As of 2026-12 the MCP "Skills over MCP" extension (SEP-2640, `io.modelcontextprotocol/skills`) is Final, and Claude Code
documents loading skills from MCP servers (v2.1.331+). A `shade-kit mcp` server would deliver skills that always match
the running CLI. But host support is thin: the official (community-maintained) client matrix lists no Skills support for
Claude Code, VS Code Copilot, or Codex (only ChatGPT "Partial"), the C# MCP SDK has no Skills support listed, and MCP
skills lose local features. Not viable as the primary channel for four agents yet.

### Cited Findings
- "SEP-2640 is Final." Extension `io.modelcontextprotocol/skills`; servers MUST implement `skills/list`, `skills/get`;
  files served via `resources/read` with `skill://` URIs; manifest with SHA-256 digest and size per file; examples use
  "protocol revision `2026-07-28` or later"; "SDK and host support is still being implemented". — [MCP Skills extension](https://modelcontextprotocol.io/extensions/skills/overview)
- Security: hosts MUST "Treat skill content as untrusted input. Host-side code execution and permission grants such as
  `allowed-tools` require explicit per-skill user approval"; "Persisted approval MUST bind to the complete set of file
  URIs and digests. A changed, added, or removed file revokes that approval." — [MCP Skills extension](https://modelcontextprotocol.io/extensions/skills/overview)
- Client matrix (host applications): Skills column empty for Claude Code, Claude Desktop, VS Code GitHub Copilot,
  Cursor, Goose; ChatGPT "Partial"; Cherry Studio "Partial"; Microsoft Agent Framework "Partial"; MCP C# SDK empty.
  "This list is maintained by the community." — [MCP extension client matrix](https://modelcontextprotocol.io/extensions/client-matrix.md)
- Claude Code docs: "MCP servers can provide skills. Using them requires Claude Code v2.1.331 or later. Skills from
  claude.ai connectors require v2.1.347 or later. Claude reads a skill's supporting files from the server as MCP
  resources." Ignored in MCP skills: frontmatter `allowed-tools`, `disallowed-tools`, `hooks`, `model`, `!` commands,
  `@` file references, `${CLAUDE_PROJECT_DIR}`. — [Claude Code skills docs](https://code.claude.com/docs/en/skills)
  → **conflict** with the matrix (empty Claude Code cell); the vendor docs are the primary source.
- A blog claims Skills over MCP left beta in Claude on 2026-12-18. — [blog.bokvi.com](https://blog.bokvi.com/blog/skills-over-mcp-ga/)
  (search snippet only, **unverified**)
- Codex docs do not say MCP servers can provide skills; plugins "can also optionally bundle registered MCP server
  connections". — [Codex docs](https://learn.chatgpt.com/docs/build-skills)
- Copilot "About agent skills" page does not address MCP skills or prompts. — [GitHub Docs](https://docs.github.com/en/copilot/concepts/agents/about-agent-skills)
- MCP prompts as slash commands: third-party guides say Claude Code shows MCP prompts as `/mcp__server__prompt`; no
  confirmation found for Codex, Copilot CLI, Antigravity. — [search results, e.g. scriptbyai cheat sheet](https://www.scriptbyai.com/claude-code-commands-cheat-sheet/) (**unverified** for the three others)

### Inferences
- Version coupling would be perfect (the CLI serves its own embedded skills) and no files land on disk; MCP tools could
  even replace `--json` shell calls. But: the call form would change (`/mcp__shade-kit__…` or host-specific), P1
  (human-only step skills via `disable-model-invocation`) is not expressible in MCP skills, each agent needs MCP server
  registration (itself a per-agent config write), and SHADE Kit would have to implement the extension itself in C#.
- Reasonable as a later, additive channel for Claude Code only; revisit when the matrix shows Codex/Copilot/Antigravity.

### Gaps
- Antigravity MCP-skills/prompts support not researched. Copilot CLI MCP prompt support not found.

## Q7. Enterprise/org channels (managed skills, admin dirs, devcontainers, images, internal feeds)

### Takeaway
Each agent has a machine-wide admin location that an org can fill with MDM/config management (`/etc/codex/skills`,
Claude Code managed-settings dir `.claude/skills`), and Claude adds console-provisioned org skills. A
`shade-kit install --scope machine` (or a dev container feature running `shade-kit install`) could target these. The
counterargument: these are admin-owned paths (root/MDM), per-OS, and documented only partly; console-provisioned skills
reached Claude Code CLI unreliably per a user report.

### Cited Findings
- Claude Code Enterprise skill location `.claude/skills` inside the managed settings directory, highest precedence. —
  [Claude Code skills docs](https://code.claude.com/docs/en/skills)
- Managed settings delivered via server-managed settings (admin console), MDM, or `managed-settings.json`;
  precedence server → MDM → file. Org skills are provisioned in claude.ai Organization settings > Plugins & skills;
  `syncClaudeAiSkills: false` in managed settings stops syncing them to Claude Code; managed settings can control which
  plugins are installed/allowed. — [managed settings](https://code.claude.com/docs/en/managed-settings),
  [Provision and manage skills](https://support.claude.com/en/articles/13119606-provision-and-manage-skills-for-your-organization),
  [plugins/org](https://code.claude.com/docs/en/plugins/org) (via search summary; pages not fetched in full)
- User report: skills uploaded via the org admin console did not appear in Claude Code CLI while appearing in desktop.
  — [anthropics/claude-code#40320](https://github.com/anthropics/claude-code/issues/40320) (search snippet; status unknown)
- Codex ADMIN location `/etc/codex/skills` "for default admin skills available to each user on the machine"; docs nav
  lists enterprise pages "Skill controls" and "Import and sync plugins from GitHub" (not read). — [Codex docs](https://learn.chatgpt.com/docs/build-skills)
- Copilot: no org/enterprise skill location on the concepts page; cloud sessions use dotfiles repo. — [GitHub Docs](https://docs.github.com/en/copilot/concepts/agents/about-agent-skills)
- `skills` supports private git sources (`git@github.com:acme/private-skills.git`, `ssh://git@git.example.com/…`). —
  [docs/commands.md](https://github.com/vercel-labs/skills/blob/main/docs/commands.md)

### Inferences
- Dev container feature (`ghcr.io/<org>/features/shade-kit`): installs the binary and runs `shade-kit install` for the
  container user; good for Codespaces/devcontainers and for cloud agents; container user's home is ephemeral, so the
  feature must run on every build — **unverified (containers.dev not fetched)**.
- Docker image with CLI + skills preinstalled: fits CI/headless agent runs, not interactive desktop use.
- Internal artifact feeds: the dotnet tool already works from private NuGet feeds; with embedded skills (Q1) this is a
  complete air-gapped/enterprise path with no extra channel.

### Gaps
- Copilot org/enterprise custom agents/skills distribution (e.g., `.github-private`) not found on the fetched page;
  Codex "Skill controls" page not read; containers.dev features spec not fetched.

## Q8. `curl | sh` / `iwr | iex` install scripts

### Takeaway
Gives one-line, Node- and .NET-runtime-free install of the single-file binary on all three OSes and can chain
`shade-kit install`; but it is the weakest supply-chain story (unsigned script executed from network) and is blocked in
many enterprises.

### Cited Findings
- No source fetched in this session on SHADE-comparable install scripts; the repo's release workflow already produces
  per-OS archives (`.artifacts/dist/`, CLAUDE.md of this repo).

### Inferences (**unverified (not fetched)**)
- Common pattern (rustup, uv, deno, bun): script detects OS/arch, downloads the release archive for a pinned or latest
  tag, verifies checksum, puts binary on PATH. Version coupling: the script pins the CLI; the CLI then installs its own
  skills (Q1) → coupling stays intact. Offline: no.

### Gaps
- No fetched documentation or security analysis of `curl|sh` installers for agent tooling.

## Q9. Cross-cutting comparison for SHADE Kit (synthesis)

### Takeaway
The only channels that keep the CLI↔skill contract automatically are those where the CLI is the source of the skills:
embedded (Q1), release-asset by own version (Q2), or MCP served by the CLI (Q6). Generic installers (Q3) and git (Q5)
are good secondary/discovery channels; package managers (Q4), devcontainers, and install scripts (Q7/Q8) deliver the
CLI and should call `shade-kit install` rather than place skills themselves.

### Cited Findings
- Guideline recommendation (third party): native install of the CLI's own skill + public repo for `npx skills add`,
  hash manifest for edit protection, staleness detection against the running CLI. — [guidelines.md](https://github.com/hugomrdias/agents/blob/main/docs/agent-cli/guidelines.md)
- `gh skill` and `skills` both pin tags/SHAs and record provenance (frontmatter metadata / lock file). — [gh skill install](https://cli.github.com/manual/gh_skill_install), [vercel-labs/skills](https://github.com/vercel-labs/skills)
- Codex recommends plugins for reusable distribution; Claude Code namespaces plugin skills as `/plugin:skill`. — [Codex docs](https://learn.chatgpt.com/docs/build-skills), [Claude Code skills docs](https://code.claude.com/docs/en/skills)

### Inferences
| Channel | Coupling with CLI | Update story | Windows | Supply chain | Offline | Biggest advantage | Strongest counterargument |
|---|---|---|---|---|---|---|---|
| Q1 embedded + `shade-kit install` | exact, automatic | update CLI → re-run install (or staleness notice) | yes (copy) | single trusted artifact | yes | no network, no tag lookup, solves Antigravity ref gap | skill fix needs CLI release; installer logic for 4 agents |
| Q2 release asset by own version | exact if released build | same as Q1 | yes | second artifact; needs checksum | no | smaller binary; skills hotfix by re-uploading asset (bad practice) | network/GitHub/proxy dependency; prerelease builds have no asset |
| Q3 `npx skills` / `gh skill` | manual (`@v<ver>`) | `skills update` / `gh skill update` follow upstream, not CLI | yes (`--copy`) | `skills`: audits + telemetry; `gh`: preview | no | zero SHADE code, broad reach (79 agents) | update moves skills ahead of the CLI → contract mismatch |
| Q4 package managers | CLI only | manager's update | per manager | signed/reviewed (winget, Homebrew core) | partial | familiar update path | cannot write to user agent dirs; per-manager release work |
| Q5 git clone/symlink/vendoring | manual checkout | `git pull` | symlink issues | git trust | after clone | team/cloud-agent sharing | violates "nothing into a repository" (Decided) / manual coupling |
| Q6 MCP server | exact | automatic | yes | host approval + digests | yes (local stdio) | no files on disk, always matches | host support missing for 3 of 4 agents; P1 not expressible |
| Q7 admin dirs / devcontainer | via CLI | config mgmt / rebuild | partial | admin-controlled | yes | org-wide rollout | admin-only, per-OS, partly undocumented |
| Q8 curl\|sh | pins CLI | rerun script | `iwr\|iex` | weakest | no | one-liner without runtimes | supply-chain/enterprise blocking |

### Gaps
- No hands-on test of `npx skills add` or `gh skill install` against the SHADE Kit repo layout (installs are out of
  scope: "Do not install anything").
