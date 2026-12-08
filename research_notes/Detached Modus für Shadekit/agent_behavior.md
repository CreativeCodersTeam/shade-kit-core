# Agent behavior for git-ignored and out-of-tree workflow files (Claude Code, GitHub Copilot CLI, OpenAI Codex CLI)

Research date: 2026-12-08. Sources are the vendors' live docs on that date (Claude Code docs at code.claude.com; Codex docs, which now redirect from developers.openai.com/codex to learn.chatgpt.com/docs; GitHub Docs for Copilot CLI), the openai/codex source on `main` (file-search crate last changed 2026-11-26), the github/copilot-cli issue tracker, and the ripgrep guide. The pages carry no publication dates, so version numbers are given where the docs name them. Claude Code docs mention versions up to v2.1.326, Copilot CLI issues mention 1.0.91 (October 2026), and Codex docs mention 0.138.0+ and 0.145.0-alpha.

Terms used below: "in-repo ignored" means `.shadekit/` stays in the working tree but is git-ignored. "Inside `.git/`" means for example `.git/shadekit/`. "User data dir" means for example `~/.local/share/shade-kit/<repo-id>/`.

## Q1: Search and discovery: do built-in search tools skip git-ignored files, and can the agent still read or write them by explicit path?

### Takeaway
All three agents read and write a git-ignored file without trouble when they are given its explicit path. Search and discovery are inconsistent, though. Claude Code's Grep tool and the `@` pickers of all three agents (by default) skip git-ignored files, and Claude Code's Glob tool does not. Plain ripgrep, which the agents use for search, also skips hidden directories such as `.shadekit/` by default. A kit therefore cannot rely on the agent "finding" its files. It must hand the agent exact paths.

### Cited Findings
**Claude Code**
- On Windows, Glob and Grep are part of the default tool set. On macOS, Linux, and WSL, Claude Code leaves Glob and Grep out of the default tool set, and Claude searches with `find` and `grep` through the Bash tool instead. In Claude's shell those two commands run embedded versions of `bfs` and `ugrep`. The dedicated tools come back only with `--tools`/`--allowedTools`, when Bash is denied, in subagents that list them, or in Code Mode — [Claude Code tools reference](https://code.claude.com/docs/en/tools-reference)
- "Glob doesn't respect `.gitignore` by default, so it finds gitignored files alongside tracked ones. This differs from Grep, which skips gitignored files. To make Glob respect `.gitignore`, set `CLAUDE_CODE_GLOB_NO_IGNORE=false`" — [Claude Code tools reference](https://code.claude.com/docs/en/tools-reference)
- "Grep is built on ripgrep … Grep respects `.gitignore`, so gitignored files are skipped. To search a gitignored file, Claude passes its path directly." — [Claude Code tools reference](https://code.claude.com/docs/en/tools-reference)
- Settings key `respectGitignore`: "Keep gitignored files out of the `@` file picker". It is an interface setting and does not affect the search tools. — [Claude Code settings reference](https://code.claude.com/docs/en/settings-reference)
- A `.claudeignore` file "has no effect". Use `Read` deny rules to hide files. — [Claude Code permissions](https://code.claude.com/docs/en/permissions)
- Reads with file tools need no approval "within the working directory and additional directories". Being git-ignored plays no part in the permission check. Read/Edit rules use gitignore *syntax* for their patterns but do not consult `.gitignore`. — [Claude Code permissions](https://code.claude.com/docs/en/permissions)

**OpenAI Codex CLI**
- The Codex fuzzy file search (the `@` file picker) uses the Rust `ignore` crate `WalkBuilder` with `respect_gitignore: true` by default, `.hidden(false)` (hidden entries allowed), and `.require_git(true)`, so `.gitignore` rules apply only inside a git repo — [openai/codex `codex-rs/file-search/src/lib.rs` (main, last commit 2026-11-26)](https://github.com/openai/codex/blob/main/codex-rs/file-search/src/lib.rs)
- The Codex CLI reference does not document `@`-picker or gitignore behavior — [Codex CLI reference](https://learn.chatgpt.com/docs/cli/reference)

**GitHub Copilot CLI**
- Config `respectGitignore` (boolean, default `true`): "Exclude gitignored files from the `@` file mention picker. When `false`, the picker includes files normally excluded by `.gitignore`." In repository settings it is "Tighten-only—repository can enable, never disable" — [Copilot CLI configuration directory reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-config-dir-reference)
- Copilot CLI bundles ripgrep (`USE_BUILTIN_RIPGREP`) and can use tgrep (`USE_TGREP`) for search — [Copilot CLI command reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference)
- A user report (CLI 1.0.91) says "`respectGitignore` covers only the `@` file picker". It also says that since `/rewind` became git-free (1.0.78), the CLI backs up the prior content of every file a turn changes, "Gitignored files are included" — [github/copilot-cli#5172](https://github.com/github/copilot-cli/issues/5172)
- An older checkpoint restore ran `git checkout --force`, `git reset --hard`, and `git clean -fd`, which deleted untracked (non-ignored) files. The issue was closed 2026-09-19 — [github/copilot-cli#1675](https://github.com/github/copilot-cli/issues/1675)
- A single user report (open) claims that with `.github/` gitignored, Copilot CLI's "instructions and skills that should be available are invisible", and that un-ignoring loads them all into context — [github/copilot-cli#2544](https://github.com/github/copilot-cli/issues/2544). This is one user's account, with no maintainer confirmation.

**ripgrep (the engine behind Claude Grep and Copilot search, and what agents call from the shell)**
- By default ripgrep ignores files matching `.gitignore` globs (including `$GIT_DIR/info/exclude` and `core.excludesFile`), `.ignore` and `.rgignore` globs, and "Hidden files and directories". A `.ignore` file with `!log/` brings an ignored directory back into searches while git still ignores it — [ripgrep GUIDE.md](https://github.com/BurntSushi/ripgrep/blob/master/GUIDE.md)

### Inferences
- `.shadekit/` is hidden and, in detached mode, also ignored. A plain `rg` call by the agent (Codex, Copilot, or Claude's Grep) will not find anything in it unless the agent passes the path explicitly or uses `--hidden --no-ignore`. Claude Code's Glob and `find`/`bfs` would still list it.
- Ignoring through `.git/info/exclude` instead of `.gitignore` gives the same search behavior, because ripgrep reads `info/exclude`, and it needs no committed change. That fits P7, because the kit then changes no tracked file.
- An untracked but *not* ignored `.shadekit/` is riskier than an ignored one. Copilot's old checkpoint restore (`git clean -fd`, without `-x`) deleted untracked files and spared ignored ones.
- Practical rule for the kit: the CLI `--json` envelope should return the artifact and template paths, and the skills should read and write by those exact paths and never discover them by search.

### Gaps
- Whether Claude Code's embedded `ugrep` (the default `grep` on macOS/Linux) honors `.gitignore` or hidden directories by default is not documented on the pages read.
- Whether Copilot CLI's built-in grep/glob tools pass `--hidden`/`--no-ignore` to ripgrep is not documented. Only the `@` picker behavior is documented.
- No official Codex doc states how Codex's own search behaves. The model usually shells out to `rg`, which has the ripgrep defaults above.

## Q2: Paths outside the working directory, and inside `.git/`: permissions and sandboxing

### Takeaway
Inside `.git/` is the worst option. Claude Code treats `.git` as a protected path: writes prompt even in `acceptEdits` and are denied in `dontAsk`. Codex's `workspace-write` sandbox makes `<root>/.git` read-only recursively, so even the `shade-kit` CLI, run as a sandboxed shell command, cannot write there without escalation. Only Copilot's sandbox grants `.git` read/write. A user data dir works in all three only after the directory is added as a working or writable directory (`--add-dir` everywhere, plus `additionalDirectories` in Claude settings and `writable_roots` in Codex). Without that, every write prompts (Claude, Copilot) or is blocked by the sandbox (Codex).

### Cited Findings
**Claude Code**
- Working directories: "By default, Claude has access to files in the directory where you launched it." You extend access with `--add-dir <path>`, `/add-dir`, or `additionalDirectories` in settings. "Files in additional directories follow the same permission rules as the original working directory: they become readable without prompts … and file editing permissions follow the current permission mode." — [Claude Code permissions](https://code.claude.com/docs/en/permissions)
- Since v2.1.326, `--add-dir`/`/add-dir` in an interactive session asks you to trust the folder first if your workspace trust does not cover it — [Claude Code permissions](https://code.claude.com/docs/en/permissions)
- `permissions.additionalDirectories` from a committed project `.claude/settings.json` applies only after the user trusts the folder — [Claude Code settings](https://code.claude.com/docs/en/settings)
- `acceptEdits` auto-approves edits and `mkdir`/`touch`/`rm`/`mv`/`cp`/`sed` "only to paths inside your working directory or `additionalDirectories`". "Paths outside that scope" and "Writes to protected paths" still prompt — [Claude Code permission modes](https://code.claude.com/docs/en/permission-modes)
- Protected paths include `.git`, `.config/git`, `.vscode`, `.idea`, `.husky`, `.claude` (with exceptions), and others. Writes to them are "Prompted" in `default`/`acceptEdits`, "Routed to the classifier" in `auto`, "Denied" in `dontAsk`, and "Allowed" in `bypassPermissions`. "`permissions.allow` rules in settings files do not pre-approve protected-path writes." — [Claude Code permission modes](https://code.claude.com/docs/en/permission-modes)
- Output redirects (`> file`) and `tee` targets are checked against protected paths and working directories (`tee` since v2.1.269) — [Claude Code permissions](https://code.claude.com/docs/en/permissions)
- Optional hardening keys `permissions.blockReadsOutsideWorkingDirectories` (v2.1.257+) and `permissions.blockWritesOutsideWorkingDirectories` (v2.1.314+) make the file tools refuse out-of-tree paths in every mode. The write block "doesn't limit shell commands". A user who turns these on will break a user-data-dir layout unless the directory is added as a working directory — [Claude Code permissions](https://code.claude.com/docs/en/permissions)
- Read/Edit rule syntax: `//path` is absolute and `~/path` is home-relative. `/path` is *relative to the settings source*, not absolute — [Claude Code permissions](https://code.claude.com/docs/en/permissions)
- Bash commands need approval except a built-in read-only set (`ls`, `cat`, `grep`, `find`, read-only `git`, …) — [Claude Code permissions](https://code.claude.com/docs/en/permissions)

**OpenAI Codex CLI**
- Sandbox modes: `read-only` ("can inspect files, but it can't edit files or run commands without approval"), `workspace-write` ("can read files, edit within the workspace, and run routine local commands inside that boundary"), and `danger-full-access` — [Codex sandboxing](https://learn.chatgpt.com/docs/sandboxing)
- "The workspace includes the current directory and temporary directories like `/tmp`." "Codex asks for approval to edit files outside the workspace or to run commands that require network access." — [Codex agent approvals & security](https://learn.chatgpt.com/docs/agent-approvals-security)
- "`<writable_root>/.git` is protected as read-only whether it appears as a directory or file." The same applies to `.agents`, `.codex`, and `.aws` when they exist as directories. "Protection is recursive, so everything under those paths is read-only." — [Codex agent approvals & security](https://learn.chatgpt.com/docs/agent-approvals-security)
- In the source, `SandboxPolicy::WorkspaceWrite` takes `writable_roots` ("Additional folders (beyond cwd and possibly TMPDIR) that should be writable"), `exclude_tmpdir_env_var`, `exclude_slash_tmp`, and `network_access`. `has_full_disk_read_access()` returns `true` for every legacy policy, so reads outside the workspace are allowed and writes are not — [openai/codex `codex-rs/protocol/src/protocol.rs` (main)](https://github.com/openai/codex/blob/main/codex-rs/protocol/src/protocol.rs)
- `--add-dir`: "Grant additional directories write access alongside the main workspace. Repeat for multiple paths." — [Codex CLI reference](https://learn.chatgpt.com/docs/cli/reference)
- The newer (beta) permission profiles: "`:workspace` allows writes inside the active workspace roots and system temp directories". Extending `:workspace` "keeps the workspace root's `.git`, `.agents`, `.codex`, and `.aws` paths read-only unless you explicitly override those rules". "Permission profiles are under active development and may change." Mixed fleets keep `allowed_sandbox_modes` "until every client runs Codex 0.138.0 or later" — [Codex permissions](https://learn.chatgpt.com/docs/permissions)
- The `untrusted` approval policy is retired ("no longer support `untrusted`"). The remaining policies include `on-request` and `never` — [Codex sandboxing](https://learn.chatgpt.com/docs/sandboxing)
- Since 0.115, the Linux sandbox uses `bwrap` — [Codex agent approvals & security](https://learn.chatgpt.com/docs/agent-approvals-security)
- An open bug (CLI 0.145.0-alpha.18) reports in-workspace writes rejected as read-only under `codex exec --sandbox workspace-write` — [openai/codex#34958](https://github.com/openai/codex/issues/34958) (seen via search results only. The issue text was not read in full.)

**GitHub Copilot CLI**
- "By default, Copilot CLI can access the current working directory, its subdirectories, and the system temp directory." "To disable path verification and allow access to any path, use the `--allow-all-paths` option." Trust for the launch directory is confirmed at session start and stored in `trustedFolders` in `~/.copilot/config.json` (`COPILOT_HOME` moves it). Path detection is heuristic: "Paths embedded in complex shell constructs may not be detected." — [Configure Copilot CLI](https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/configure-copilot-cli)
- "GitHub does not guarantee that all files outside trusted directories will be protected." — [About Copilot CLI](https://docs.github.com/en/copilot/concepts/agents/about-copilot-cli)
- `--add-dir=PATH`: "Allow file access to a directory and load its skills (`.github/`, `.agents/`, `.claude/`) and agents … as trusted configurations (can be used multiple times)". The path must exist. `/add-dir PATH` is the in-session equivalent and also grants sandbox access for the session. `--disallow-temp-dir` removes temp access — [Copilot CLI command reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference)
- "File edits require `write` permission or explicit approval … A file edit that also needs access to a path outside the allowed directories can request both approvals in a single prompt." Approval scopes are Once, "This location" (persisted per Git root or current directory), and Always (config file) — [Copilot CLI command reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference)
- The `write` permission "Approves file creation and modification tool requests. A path prompt can still apply for paths outside the allowed directories." — [Copilot CLI configuration directory reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-config-dir-reference)
- Local OS sandbox (optional; `--sandbox`/`--no-sandbox`, or a managed floor): "By default, Copilot is granted read/write permission to everything in and below the current working directory. If you are in a Git repository, Copilot is also granted: Read/write permission to everything in and below the repository's `.git` directory." Extra paths can be granted Read/Write, Read-Only, or Denied — [Configuring local sandbox settings](https://docs.github.com/en/copilot/how-tos/cloud-and-local-sandboxes/configuring-local-sandbox-settings)

### Inferences
- **In-repo ignored `.shadekit/`**: this path is inside the working directory or workspace for all three agents and is not on any protected list (Claude protects `.git`, `.claude`, `.vscode`, …; Codex protects `.git`, `.agents`, `.codex`, `.aws`). It behaves exactly like committed mode for permissions. This is the least-friction option.
- **Inside `.git/`**:
  - Claude Code: every Write/Edit by the skill prompts in `default`/`acceptEdits`, is denied in `dontAsk`, and cannot be pre-approved by allow rules.
  - Codex `workspace-write`: the agent's patches *and* the `shade-kit` CLI (a sandboxed shell command) cannot write there, so every state change needs an escalation approval, and in `never` approval mode it fails.
  - Copilot: works, and with its sandbox on, `.git` is read/write by default.
  - Net: not viable for Claude Code and Codex without degrading their safety settings.
- **User data dir**:
  - Claude Code: reads and writes outside the working directory prompt unless the directory is in `additionalDirectories` (user settings, no trust step needed) or added with `--add-dir`. Users with `blockReads/WritesOutsideWorkingDirectories` must add it as a working directory.
  - Codex: reads work (full-disk read). Writes by the agent and by the CLI are blocked by the sandbox unless the directory is in `sandbox_workspace_write.writable_roots` (config.toml) or passed with `--add-dir`.
  - Copilot: prompts per path unless the directory is added with `--add-dir`/`/add-dir` or approved "This location"/"Always". With its sandbox on, the directory must also be granted in the sandbox filesystem policy.
  - Net: workable, but each agent needs a one-time config step that the kit would have to write into user-level agent config, which touches agent config the kit does not own today.
- The kit's own CLI process matters separately from the agent's file tools. Claude Code runs Bash unsandboxed unless the user enables sandboxing (not researched here). Codex always sandboxes model shell commands in `workspace-write`. Copilot sandboxes them only when its local sandbox is on.

### Gaps
- What Claude Code's optional Bash sandbox allows by default for writes to `.git/` or out-of-tree paths was not researched.
- Whether Copilot CLI's local sandbox is on by default for new installs is not stated on the pages read. The docs describe flags and managed floors.
- The exact behavior of Copilot CLI when an explicit `view` targets a path outside allowed dirs in non-interactive `-p` mode (prompt versus deny) is not documented beyond "path prompt".
- Whether Codex's `project_root_markers`/root detection ever treats a path inside `.git/` specially (beyond read-only) was not researched.

## Q3: Instruction files: can the managed section move to an uncommitted location and still be loaded?

### Takeaway
Each agent has an uncommitted, per-repo or per-user instruction channel, but no single file works for all three. Claude Code loads a git-ignored `CLAUDE.local.md` and `@path` imports, including imports of out-of-tree files after a one-time approval. Copilot CLI loads `~/.copilot/instructions/**/*.instructions.md` and directories in `COPILOT_CUSTOM_INSTRUCTIONS_DIRS`. Codex has only the global `~/.codex/AGENTS.md` (or `AGENTS.override.md`) and per-directory override files. A repo-local `AGENTS.override.md` *replaces* that directory's `AGENTS.md` instead of adding to it. A git-ignored but in-repo `CLAUDE.md`/`AGENTS.md` itself is loaded by path discovery, not by git status. None of the docs condition loading on git tracking.

### Cited Findings
**Claude Code**
- Locations: user `~/.claude/CLAUDE.md`; project `./CLAUDE.md` or `./.claude/CLAUDE.md`; local `./CLAUDE.local.md` ("Personal project-specific preferences; add to `.gitignore`"). "CLAUDE.md and CLAUDE.local.md files in the directory hierarchy above the working directory are loaded at launch." `CLAUDE.local.md` "loads alongside `CLAUDE.md` and is treated the same way." The page shows no deprecation notice for it — [Claude Code memory](https://code.claude.com/docs/en/memory)
- Imports: "`@path/to/import` … Both relative and absolute paths are allowed. Relative paths resolve relative to the file containing the import". Maximum depth is four hops. "An import in a project-level memory file is external when its path resolves outside your working directory … The first time Claude Code encounters external imports in a project, it shows an approval dialog listing the files. If you decline, the imports stay disabled and the dialog doesn't appear again." Imports in user-scope files such as `~/.claude/CLAUDE.md` load "without the dialog" (except in Cowork) — [Claude Code memory](https://code.claude.com/docs/en/memory)
- The docs themselves recommend `- @~/.claude/my-project-instructions.md` in `CLAUDE.local.md` to share personal instructions across worktrees, because "a gitignored `CLAUDE.local.md` only exists in the worktree where you created it" — [Claude Code memory](https://code.claude.com/docs/en/memory)
- AGENTS.md (v2.1.277+): by default Claude reads `AGENTS.md` only when there is no `CLAUDE.md`, `.claude/CLAUDE.md`, or `CLAUDE.local.md` in the working directory or above. "Because `CLAUDE.local.md` counts, adding one … in a project that relies on `AGENTS.md` stops Claude from reading `AGENTS.md`", unless Project instructions is set to `claude-md-and-agents-md`, which is a user/`--settings`/managed setting under `pluginConfigs."cc-plugin-agents-md@builtin"` and is ignored in project settings — [Claude Code memory](https://code.claude.com/docs/en/memory)
- `~/.claude/rules/*.md` apply to every project. `.claude/rules/` symlinks pointing outside the working directory are treated like external imports (approval needed) — [Claude Code memory](https://code.claude.com/docs/en/memory)
- `--add-dir` directories do not load their CLAUDE.md unless `CLAUDE_CODE_ADDITIONAL_DIRECTORIES_CLAUDE_MD=1`. Then their `CLAUDE.md`, `.claude/CLAUDE.md`, `CLAUDE.local.md`, and `.claude/rules/*.md` load, but their `AGENTS.md` does not. Directories in `permissions.additionalDirectories` "grant file access only and don't load any of the configuration" — [Claude Code memory](https://code.claude.com/docs/en/memory); [Claude Code permissions](https://code.claude.com/docs/en/permissions)

**OpenAI Codex CLI**
- Global: "Codex reads `AGENTS.override.md` if it exists. Otherwise, Codex reads `AGENTS.md`" in Codex home (`~/.codex`, or `CODEX_HOME`). Project: "Starting at the project root (typically the Git root), Codex walks down to your current working directory." In each directory it checks "`AGENTS.override.md`, then `AGENTS.md`," then fallback names, "at most one file per directory". Files concatenate root-down. `project_doc_max_bytes` defaults to 32 KiB. The page says nothing about git-tracked versus ignored files — [Codex AGENTS.md guide](https://learn.chatgpt.com/docs/agent-configuration/agents-md)
- `project_doc_fallback_filenames` (default `[]`): "Ordered list of fallback filenames to look for when AGENTS.md is missing." `project_root_markers` "Defaults to [\".git\"] when unset" — [openai/codex `config.schema.json` (main)](https://github.com/openai/codex/blob/main/codex-rs/core/config.schema.json)

**GitHub Copilot CLI**
- Locations: user `$HOME/.copilot/copilot-instructions.md` and `$HOME/.copilot/instructions/**/*.instructions.md` (`COPILOT_HOME` replaces `$HOME/.copilot`). Repo `.github/copilot-instructions.md` and `.github/instructions/**/*.instructions.md` (with `applyTo`). Agent files `AGENTS.md`, `CLAUDE.md`, `.claude/CLAUDE.md`, and `GEMINI.md` in "the repository root, the current working directory, and related directories". "Additional directories: those listed in `COPILOT_CUSTOM_INSTRUCTIONS_DIRS`, which can contain extra AGENTS.md and *.instructions.md files" (comma-separated). "When multiple applicable user-level and repository instruction files exist, Copilot CLI combines their instructions." — [Copilot CLI: add custom instructions](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-custom-instructions)
- "All custom instruction files now combine instead of using priority-based fallbacks." (changed, undated) — [About Copilot CLI](https://docs.github.com/en/copilot/concepts/agents/about-copilot-cli)
- Subagents with `include-custom-instructions: true` read the repo's own instruction files but "do not inherit any extra instruction directories you loaded only for the main session — for example … `COPILOT_CUSTOM_INSTRUCTIONS_DIRS`" — [Copilot CLI command reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference)
- A user-reported regression (since 1.0.52): startup lag from "unbounded recursive glob over $COPILOT_CUSTOM_INSTRUCTIONS_DIRS entries" — [github/copilot-cli#3543](https://github.com/github/copilot-cli/issues/3543) (title only seen)

### Inferences
- In-place options per agent for an uncommitted managed section:
  - Claude Code: `CLAUDE.local.md` at the repo root (ignored through `.git/info/exclude`). It loads reliably, but if the repo relies on `AGENTS.md` only, it suppresses AGENTS.md for that user. A safer variant is a line in `CLAUDE.local.md` that imports `@AGENTS.md` plus the kit file.
  - Codex: no per-repo additive local file. `AGENTS.override.md` at the repo root replaces `AGENTS.md` there, so the kit would have to copy the committed AGENTS.md content into it. Alternatively, the kit writes into the user-global `~/.codex/AGENTS.md`, which applies to every repo, so it would need repo-conditional wording.
  - Copilot: a git-ignored `.github/instructions/shade-kit.instructions.md` is a candidate (the docs name the path only, not git status; issue #2544 hints that ignored `.github/` content may be invisible, so verify), or user-level `~/.copilot/instructions/shade-kit.instructions.md`.
- Cross-agent common denominator: per-user, global instruction files (`~/.claude/CLAUDE.md` or `~/.claude/rules/`, `~/.codex/AGENTS.md`, `~/.copilot/instructions/`). These hold a *generic* "if this repo has shade-kit state (ask `shade-kit status --json`), follow the workflow" section. That fits the skills being user-level already.
- External `@` imports (Claude) of a user data dir file trigger a one-time approval dialog per project when placed in project-level files, but not when placed in `~/.claude/CLAUDE.md`.

### Gaps
- No vendor doc states explicitly whether instruction discovery checks git status. Every source describes path-based discovery, so an ignored file should load, but this was not tested here.
- Whether Codex honors a git-ignored `AGENTS.override.md` was not tested, though nothing suggests git status matters.
- Copilot's `.github/instructions` loading when `.github/` or the file is gitignored: issue #2544 is ambiguous and unconfirmed.

## Q4: Skills installed at user level: implications for reading files outside the workspace

### Takeaway
All three agents discover user-level skills from home-directory locations, so the skill files themselves are outside the repo by design. Copilot CLI documents `~/.copilot/skills/` and `~/.agents/skills/`. The friction is not the skill text but the artifacts the skill reads and writes: those need to be in the workspace or an added directory. A skill that tells the agent to `cat` a template next to `SKILL.md` also reads outside the working directory (Claude prompts. Codex allows reads).

### Cited Findings
- Copilot CLI skill locations: `.github/skills/`, `.agents/skills/`, `.claude/skills/` (project), parent `.github/skills/`, `~/.copilot/skills/`, `~/.agents/skills/` (personal), and skills under `--add-dir` roots ("This is a trust decision") — [Copilot CLI command reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference)
- Claude Code: `--add-dir` directories load `.claude/skills/` ("Yes, with live reload"). `permissions.additionalDirectories` does not load config — [Claude Code permissions](https://code.claude.com/docs/en/permissions)
- Claude Code file reads need no approval only inside working and additional directories — [Claude Code permissions](https://code.claude.com/docs/en/permissions)
- Codex legacy sandbox policies all have full-disk read access — [openai/codex protocol.rs](https://github.com/openai/codex/blob/main/codex-rs/protocol/src/protocol.rs)

### Inferences
- Because shade-kit's skills point at `.shadekit/templates/` (copied into the repo by `init`) rather than at files inside the skill folder, in-repo ignored `.shadekit/` keeps template reads inside the workspace for all agents. Moving templates to a user data dir would add a read prompt in Claude Code and a path prompt in Copilot.

### Gaps
- Claude Code and Codex user-level skill directories (`~/.claude/skills/`, `~/.codex/skills/` or `~/.agents/skills/`) and whether reading files bundled next to a skill's `SKILL.md` is exempt from out-of-tree read prompts were not checked in this pass.

## Q5: Practical conclusion: which location has the least friction, and what must a kit do?

### Takeaway
In-repo but git-ignored (preferably through `.git/info/exclude`, so no tracked file changes) is the only location that works in all three agents with no agent configuration. It stays inside the workspace and is not on any protected-path list. The only cost is search invisibility, which the kit avoids by returning explicit paths. Inside `.git/` is the worst option: protected in Claude Code and read-only in the Codex sandbox, including for the `shade-kit` CLI itself. A user data dir works but requires per-agent directory grants (Claude `additionalDirectories`/`--add-dir`, Codex `writable_roots`/`--add-dir`, Copilot `--add-dir`/"This location" approvals plus sandbox grants).

### Cited Findings
- Claude Code: protected `.git`, prompts outside working directories, `additionalDirectories` — [permission modes](https://code.claude.com/docs/en/permission-modes); [permissions](https://code.claude.com/docs/en/permissions)
- Codex: `.git` read-only in writable roots; writes outside the workspace need approval; `--add-dir`/`writable_roots` — [Codex agent approvals & security](https://learn.chatgpt.com/docs/agent-approvals-security); [Codex CLI reference](https://learn.chatgpt.com/docs/cli/reference)
- Copilot: cwd plus temp by default; `--add-dir`; `.git` read/write in sandbox — [Copilot CLI command reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference); [local sandbox settings](https://docs.github.com/en/copilot/how-tos/cloud-and-local-sandboxes/configuring-local-sandbox-settings)
- Search tools skip ignored and hidden files; explicit paths still work — [Claude tools reference](https://code.claude.com/docs/en/tools-reference); [ripgrep guide](https://github.com/BurntSushi/ripgrep/blob/master/GUIDE.md)

### Inferences (recommendations for shade-kit detached mode)
1. **Location**: keep `.shadekit/` in the working tree and ignore it through `.git/info/exclude`, written by `shade-kit init --detached`. It needs no commit and is consistent with P7. Note that a worktree shares `info/exclude` with the main repo through the common git dir, but not the `.shadekit/` content itself (it is per worktree, like `CLAUDE.local.md`).
2. **Paths**: every CLI `--json` envelope that refers to artifacts or templates should carry repo-relative *and* absolute paths. Skills must use them directly and never Glob/Grep for `.shadekit/` content.
3. **Avoid `.git/`**: do not store state there. Codex would block both the agent and the CLI, and Claude Code would prompt on every write.
4. **If out-of-tree is ever needed** (for example, shared across worktrees): the kit would have to (a) print the absolute directory, (b) document or offer to add it to Claude `permissions.additionalDirectories` in `~/.claude/settings.json`, Codex `[sandbox_workspace_write] writable_roots` in `~/.codex/config.toml`, and Copilot via `--add-dir` (or persisted approvals), and (c) accept that Codex `workspace-write` blocks the CLI's own writes until then.
5. **Managed instructions**: in detached mode, use per-agent uncommitted channels: `CLAUDE.local.md` (importing `@AGENTS.md` when present, to avoid suppressing it), Copilot `.github/instructions/*.instructions.md` (ignored; verify) or `COPILOT_CUSTOM_INSTRUCTIONS_DIRS`, and for Codex the user-global `~/.codex/AGENTS.md` or a repo-root `AGENTS.override.md`, which replaces AGENTS.md. Alternatively, put a generic section in the user-level instruction files installed alongside the skills.

### Gaps
- None of these conclusions were validated by running the three agents. A hands-on test (ignored `.shadekit/` plus `CLAUDE.local.md`/`AGENTS.override.md`/ignored `.github/instructions`) is recommended before committing to the design.
