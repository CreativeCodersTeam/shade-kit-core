# Prior art: detached / stealth / local-only modes for per-repository agent-workflow state

Research date: 2026-12-08. "Documented" means the tool's own docs or source code describe it. "Workaround" means users or issues describe it, not the tool. Dates are the issue creation or close dates on GitHub. The Beads repository moved from `steveyegge/beads` to `gastownhall/beads`; `github.com/steveyegge/beads` still resolves to it, and the Go module path is still `github.com/steveyegge/beads` (visible in the imports of `cmd/bd/init_stealth.go`).

## Beads (`bd init --stealth`, `--contributor`, `BEADS_DIR`): exact mechanics and reported issues

### Takeaway
Beads has the most complete "stealth" mode of any agent kit. Today `bd init --stealth` only appends patterns to the per-repository `.git/info/exclude` (resolved through `git rev-parse --git-common-dir`, so worktrees share it), sets `no-git-ops: true`, and skips writing AGENTS.md and the Claude/Codex/Cursor integrations. Agents find beads through `bd prime` hooks that the user installs separately (optionally at user level with `--global`). The mode took about a year to stabilize. Early versions wrote absolute paths to the global gitignore, which git cannot match. Later versions leaked the stealth setting into the user-wide config and kept pushing data to the shared git `origin` (refs/dolt/data). Beads also offers two other "keep it out of the team's repo" patterns: `--contributor` routes issues to a separate planning repo (`~/.beads-planning`), and `BEADS_DIR` points the database anywhere.

### Cited Findings
**What `--stealth` does (documented, current):**
- README: "`bd init --stealth`" lets you use Beads locally "without committing files to the main repo… Perfect for personal use on shared projects", and "`--stealth` sets `no-git-ops: true` in config, disabling bd's own git hook installation and git commands." Stealth does not turn off Dolt network sync: "set `dolt.local-only: true` for that." — [Beads README](https://github.com/gastownhall/beads)
- Long help of `bd init`: "With --stealth: configures per-repository git settings for invisible beads usage: • .git/info/exclude to prevent beads files from being committed. Perfect for personal use without affecting repo collaborators. To set up a specific AI tool, run: bd setup <claude|cursor|aider|...> --stealth". — [docs/cli-reference/init.md](https://github.com/gastownhall/beads/blob/main/docs/cli-reference/init.md)
- Source: `setupStealthMode` "Only configures git-level invisibility (.git/info/exclude). Tool-specific setup (Claude, Cursor, etc.) is handled by `bd setup <tool>`." The comment gives the reasons for using `.git/info/exclude` instead of the global gitignore: "Global gitignore doesn't support absolute paths (GitHub #704)", "`.git/info/exclude` is designed for user-specific, repo-local ignores", and "Patterns are relative to repo root, so `.beads/` works correctly". — [cmd/bd/init_stealth.go](https://github.com/gastownhall/beads/blob/main/cmd/bd/init_stealth.go)
- Exact patterns written, under the header `# Beads stealth mode (added by bd init --stealth)`: `.beads/` and `.claude/settings.local.json`. Dolt files (`.dolt/`, `*.db`, …) go under a second header `# Beads: Dolt files kept local via .git/info/exclude (stealth / no-git-ops)`. Patterns are added only when no line matches exactly, so the write is idempotent, and they are appended to the existing content. — [cmd/bd/init_stealth.go](https://github.com/gastownhall/beads/blob/main/cmd/bd/init_stealth.go)
- Worktrees: the exclude path comes from `git rev-parse --git-common-dir`, "so worktrees resolve to the main repo's exclude file (GH#1053)". The probe scrubs inherited `GIT_DIR` routing so that patterns never land in an unrelated repository's exclude file. Outside a git repository the exclude step is skipped, not treated as an error. — [cmd/bd/init_stealth.go](https://github.com/gastownhall/beads/blob/main/cmd/bd/init_stealth.go)
- Converting to stealth: `removeBeadsProjectGitignoreSection` strips only the bd-managed section from a tracked root `.gitignore`, and deletes the file if beads was its only content, "restoring true stealth". The doc comment notes that stealth repos route project patterns to `.git/info/exclude` "so beads never creates or modifies a visible .gitignore that would expose its presence to repo collaborators." — [cmd/bd/init_stealth.go](https://github.com/gastownhall/beads/blob/main/cmd/bd/init_stealth.go)
- Agent instruction files: "`bd init` runs the project Claude Code, Codex, and Cursor setup automatically unless `--skip-agents` or `--stealth` is used". By default the setup writes managed sections (`BEGIN/END BEADS INTEGRATION` HTML-comment markers with version/profile/hash) into AGENTS.md/CLAUDE.md. `bd setup claude --global` installs "to `~/.claude/settings.json` and `~/.claude/CLAUDE.md` instead of the project". `bd setup codex --global` installs under `~/.agents/skills/beads` and `$CODEX_HOME`. `bd setup gemini` defaults to user-level `~/.gemini/GEMINI.md`. — [docs/getting-started/ide-setup.md](https://github.com/gastownhall/beads/blob/main/docs/getting-started/ide-setup.md)
- `bd setup claude --stealth` means something different: it uses "`bd prime --stealth --hook-json` (flush only, no git operations) — useful in CI/CD where git operations might fail". It does not choose a file location. — [docs/getting-started/ide-setup.md](https://github.com/gastownhall/beads/blob/main/docs/getting-started/ide-setup.md)
- Agent discovery: agents get beads context from a SessionStart hook that runs `bd prime`, not from a tracked file. `bd prime` adjusts the git authority it tells the agent about ("stealth mode, no git remote, ephemeral branch, `no-push`"). — [docs/getting-started/ide-setup.md](https://github.com/gastownhall/beads/blob/main/docs/getting-started/ide-setup.md)
- Config keys: `no-git-ops` (default false) "Disable git ops in `bd prime` close protocol. Does not affect Dolt remote sync or auto-push; set `dolt.local-only` to stop those". `gitignore.manage: false` / `BD_GITIGNORE_MANAGE` means "bd never creates, appends to or rewrites `.beads/.gitignore`, and never adds its patterns to the project `.gitignore`". `hooks.manage: false` means bd never installs git hooks. — [docs/reference/configuration.md](https://github.com/gastownhall/beads/blob/main/docs/reference/configuration.md)
- Separate fork flag: `--setup-exclude` "Configure .git/info/exclude to keep beads files local (for forks)". The fork exclude is also "auto-configured when fork detected" in non-interactive mode. — [docs/cli-reference/init.md](https://github.com/gastownhall/beads/blob/main/docs/cli-reference/init.md)

**`BEADS_DIR` (documented):**
- "`BEADS_DIR` tells bd where to put the `.beads/` database directory, bypassing git repo discovery." Listed use cases: non-git VCS (Sapling, Jujutsu, Piper), monorepos, CI/CD isolation, and ephemeral databases in `/tmp`. Example: `export BEADS_DIR=/path/to/your/project/.beads; bd init --quiet --stealth`. — [Beads README, Git-Free Usage](https://github.com/gastownhall/beads)
- Integrations "do not require a local `./.beads`" in worktree, shared, or `BEADS_DIR` setups, and `bd where` shows the resolved workspace. — [docs/getting-started/ide-setup.md](https://github.com/gastownhall/beads/blob/main/docs/getting-started/ide-setup.md)

**`--contributor` (separate planning repo, documented):**
- "`bd init --contributor`" routes "planning issues to a separate repo (e.g., `~/.beads-planning`)" to keep "experimental work out of PRs". The maintainer role is auto-detected from SSH URLs or credentialed HTTPS, or overridden with `git config beads.role maintainer`. — [Beads README](https://github.com/gastownhall/beads)
- The wizard detects a fork (an `upstream` remote), offers to create `~/.beads-planning`, configures auto-routing, and runs `git init` on the planning repo. `bd create` then writes to `~/.beads-planning/.beads/`, and `bd list` shows issues from both repos (`--source-repo .` filters). — [examples/contributor-workflow/README.md](https://github.com/gastownhall/beads/blob/main/examples/contributor-workflow/README.md)
- Config keys: `routing.mode` (`auto`, `maintainer`, `contributor`, `explicit`), `routing.default` (`.`), `routing.maintainer` (`.`), `routing.contributor` (`~/.beads-planning`). — [docs/reference/configuration.md](https://github.com/gastownhall/beads/blob/main/docs/reference/configuration.md)
- With the HTTP backend, contributor auto-routing (`routing.*`) is read only from local `config.yaml` or the environment, never from a server. — [Beads README](https://github.com/gastownhall/beads)

**Sync branch (historical, removed):**
- "Older beads versions documented an experimental `sync.branch` workflow that committed `.beads` changes to a branch such as `beads-sync` and used hidden Git worktrees under `.git/beads-worktrees/`. That workflow has been removed." Data now lives in Dolt under `refs/dolt/data`, "separate from normal Git branches", and is synced with `bd dolt push/pull`. — [docs/reference/protected-branches.md](https://github.com/gastownhall/beads/blob/main/docs/reference/protected-branches.md)
- On new projects `bd init` auto-detects `git remote get-url origin` and configures it as the Dolt remote. The first `bd dolt push` publishes `refs/dolt/data`. — [docs/core-concepts/sync-concepts.md](https://github.com/gastownhall/beads/blob/main/docs/core-concepts/sync-concepts.md)

**Reported issues and limitations (user reports, with dates):**
- #704 (2025-12-22, closed 2025-12-23, bd v0.34.0): `--stealth` then wrote absolute paths to the global gitignore, and "git doesn't support absolute paths in gitignore patterns". This led to the switch to `.git/info/exclude`. — [beads#704](https://github.com/gastownhall/beads/issues/704)
- #6713 (2026-09-23, closed 2026-09-26, v1.3.0): the short flag help still said "global gitattributes and gitignore, no local repo tracking", but the code only writes `.git/info/exclude`. The reporter noted that the only user-level write was `no-git-ops: true` in `~/.config/bd/config.yaml`. — [beads#6713](https://github.com/gastownhall/beads/issues/6713). The stale help text is still in the generated docs at the time of research — [docs/cli-reference/init.md](https://github.com/gastownhall/beads/blob/main/docs/cli-reference/init.md)
- #7938 (2026-10-28, closed 2026-11-02): when a user-level config exists, `bd init --stealth` "writes `no-git-ops: true` to the user config instead of the new project's `.beads/config.yaml`… afterwards every repository on the machine reads `no-git-ops: true`". — [beads#7938](https://github.com/gastownhall/beads/issues/7938)
- #3463 (2026-04-24, closed 2026-10-28): stealth/no-git-ops "still triggers Dolt push on every write (~2 min latency)", because init still configured a Dolt `origin` remote. Workaround: edit `repo_state.json` by hand. — [beads#3463](https://github.com/gastownhall/beads/issues/3463)
- #5068 (closed 2026-07-31): "`bd dolt push` uploads to a remote derived from git origin without confirmation". In the reporter's case the origin was a public repository. — [beads#5068](https://github.com/gastownhall/beads/issues/5068)
- #6205 (2026-09-03, open): stealth conversion "rewrites a CRLF .gitignore to LF". #6373 (closed) is about preserving CRLF when appending exclude patterns. — [beads#6205](https://github.com/gastownhall/beads/issues/6205), [beads#6373](https://github.com/gastownhall/beads/issues/6373)
- #6391/#6415/#6418/#6819/#6846 (Sept 2026): an unreadable exclude file used to be clobbered and is now refused. Follow-ups ask to print the requested patterns so the user can apply them by hand. — [beads#6391](https://github.com/gastownhall/beads/issues/6391), [beads#6819](https://github.com/gastownhall/beads/issues/6819), [beads#6846](https://github.com/gastownhall/beads/issues/6846)
- #4807 (2026-07-15, open): the metrics `DataDir()` "hardcodes ~/.beads, ignores BEADS_DIR — creates phantom directory that confuses discovery". — [beads#4807](https://github.com/gastownhall/beads/issues/4807)
- #6100 (2026-08-31, open): `--global` "is a database-name overlay, not a workspace… it still needs a cwd `.beads/`". — [beads#6100](https://github.com/gastownhall/beads/issues/6100)

### Inferences
- Beads' design path (global gitignore → per-repo `.git/info/exclude` keyed on `--git-common-dir`) is direct evidence for shade-kit: absolute paths in `core.excludesFile` do not work, while `.git/info/exclude` with repo-relative patterns does and covers worktrees.
- Stealth in Beads has three separate parts: (1) git invisibility (exclude), (2) no writes to tracked agent files (skip AGENTS.md/CLAUDE.md, offer user-level hooks/instructions instead), and (3) no network side channel (no auto-push to the shared origin). Each part failed on its own at some point (#704, #3463/#5068, #7938). A shade-kit detached mode should treat all three as explicit requirements and test them.
- The stealth flag must be stored per repository, not in user-level config (#7938).
- Beads' state stays at `<repo>/.beads/` (just excluded) unless `BEADS_DIR` or contributor routing moves it out of the working tree. So "stealth" ≠ "outside the repo". Both variants exist side by side.

### Gaps
- I did not verify whether `bd init --stealth` also adds `CLAUDE.local.md` or other agent files to the exclude list (the source shows only `.beads/` and `.claude/settings.local.json` for the stealth header).
- I did not check how a stealth user is told to back up or sync data. The docs point to Dolt remotes, and a private Dolt remote other than git origin is implied but was not traced in the docs.

## Other spec-driven / agent workflow kits: local-only modes, gitignore guidance, and user requests

### Takeaway
None of the other major kits (GitHub Spec Kit, OpenSpec, BMAD, Kiro, Task Master, Cline memory bank, Aider) has a full "stealth" mode like Beads. What exists is partial: (a) a tracked, kit-managed `.gitignore` for machine-local files (Spec Kit `.specify/.gitignore`, BMAD `config.user.toml`), (b) an init option to keep task files out of git through a tracked `.gitignore` (Task Master `--no-git-tasks`, Aider `--gitignore`), (c) env vars or flags that move the state directory (Spec Kit `SPECIFY_FEATURE_DIRECTORY`, OpenSpec "stores" in a separate repo). Maintainers mostly hold that kit artifacts should be committed. Users repeatedly ask for global installs or relocatable directories.

### Cited Findings
**GitHub Spec Kit (`specify`, `.specify/`):**
- Spec Kit writes a managed `.specify/.gitignore` for "Machine-local Spec Kit state — not meant to be shared": `feature.json` ("Local pointer to the current feature directory… per-checkout state"), `extensions/*/local-config.yml`, `integrations/packages/`, and `integrations/packages.json`. The comment says shareable project files ("specs, constitution, templates, scripts, extension config") stay tracked. — [src/specify_cli/shared_infra.py](https://github.com/github/spec-kit/blob/main/src/specify_cli/shared_infra.py)
- Env vars: `SPECIFY_INIT_DIR` selects the project root (it "must exist and contain `.specify/`"). `SPECIFY_FEATURE_DIRECTORY` "Overrides the active feature directory… absolute paths and paths outside the project are allowed". `SPECIFY_FEATURE_NO_PERSIST` stops the helpers from writing `.specify/feature.json`. — [docs/env-vars.md](https://github.com/github/spec-kit/blob/main/docs/env-vars.md)
- Feature request #2612 (2026-05-17, closed 2026-10-05), "Global installation mode — tooling at IDE level, project state at repo level". The request complains that every `specify init` commits `.specify/extensions`, scripts, templates, and skills. The maintainer's closing comment says the default model "is intentionally coding-agent-first", with everything scaffolded into the project. — [spec-kit#2612](https://github.com/github/spec-kit/issues/2612)
- #5083 (2026-10-23, open): the docs name the local override file `<id>-config.local.yml`, but the code reads `local-config.yml`, "so the documented file is also not ignored by git". — [spec-kit#5083](https://github.com/github/spec-kit/issues/5083)
- #5566 (2026-11-25, open): "feature.json pointing at a missing directory is still used as the active feature". — [spec-kit#5566](https://github.com/github/spec-kit/issues/5566)

**OpenSpec (`openspec/`):**
- "Stores" (beta): "a standalone repo whose whole job is planning", with the same `openspec/` shape plus `.openspec-store/store.yaml`. A store is registered per machine (`openspec store setup team-plans --path ~/openspec/team-plans`, `openspec store register <path>`) and used with `--store <name>` on every command. "A store is just a git repo. You commit, push, pull, and review it yourself. OpenSpec never clones, syncs, or pushes anything on its own." Every command prints a `Using OpenSpec root:` line. — [docs/stores-beta/user-guide.md](https://github.com/Fission-AI/OpenSpec/blob/main/docs/stores-beta/user-guide.md)
- The store registry is machine-level (`~/.local/share/openspec/stores/registry.yaml`) and maps IDs to absolute paths. #1950 (2026-09-21, open, PR #2080) adds a project-scoped registry. — [OpenSpec#1950](https://github.com/Fission-AI/OpenSpec/issues/1950)
- #581 "Allow configurable OpenSpec directory name" (2026-01-26) was moved to a discussion, not implemented. — [OpenSpec#581](https://github.com/Fission-AI/OpenSpec/issues/581). #1147 asked for `--output-dir` for change artifacts, partly for "Ephemeral artifacts… (gitignored, deleted on clean)" and worktrees (closed 2026-06-01). — [OpenSpec#1147](https://github.com/Fission-AI/OpenSpec/issues/1147)
- `openspec init --global` installs skills/commands into tool-global directories (#752, closed 2026-02-24). — [OpenSpec#752](https://github.com/Fission-AI/OpenSpec/issues/752)

**BMAD Method (`_bmad/`):**
- "`_bmad/config.user.toml` already exists as the designated file for personal configuration (and is correctly gitignored)", and "`_bmad/` is committed to a shared repository (which is the intended workflow)". — [BMAD-METHOD#2533](https://github.com/bmad-code-org/BMAD-METHOD/issues/2533)
- #3336 (closed 2026-12-03): a failed migration backup left a partial copy without its `.gitignore`, "so `git add -A` commits `_bmad/`, v6 personal config included". — [BMAD-METHOD#3336](https://github.com/bmad-code-org/BMAD-METHOD/issues/3336). #3048/#3149 (Oct 2026): `_bmad/render/` was not git-ignored and made a clean-tree check fail. — [BMAD-METHOD#3149](https://github.com/bmad-code-org/BMAD-METHOD/issues/3149)
- #662 (2025-09-30): a user built their own `.gitignore` masking strategy to "block the boilerplate, keep the userfiles" (workaround). — [BMAD-METHOD#662](https://github.com/bmad-code-org/BMAD-METHOD/issues/662)

**Task Master AI (`.taskmaster/`):**
- `task-master init` has `--git-tasks` / `--no-git-tasks` and an interactive prompt "Store tasks in Git (tasks.json and tasks/ directory)? (Y/n)". The default is true. The choice comments or uncomments `tasks.json` and `tasks/` lines under a `# Task files` section of the project `.gitignore`. — [scripts/init.js](https://github.com/eyaltoledano/claude-task-master/blob/main/scripts/init.js), [src/utils/manage-gitignore.js](https://github.com/eyaltoledano/claude-task-master/blob/main/src/utils/manage-gitignore.js)
- #741 (2025-06-10): "taskmaster adding /tasks folder to gitignore causes collision issues with an actual /tasks project folder". — [claude-task-master#741](https://github.com/eyaltoledano/claude-task-master/issues/741). #832 (2025-06-20): a user asked what to gitignore and was told "keep everything versioned, don't gitignore .taskmaster". — [claude-task-master#832](https://github.com/eyaltoledano/claude-task-master/issues/832)

**Aider:**
- `--gitignore` / `--no-gitignore` (env `AIDER_GITIGNORE`, default True): "Enable/disable adding .aider* to .gitignore". `--aiderignore` selects the ignore file (default `.aiderignore` in git root). — [aider options docs](https://github.com/Aider-AI/aider/blob/main/aider/website/docs/config/options.md)

**Kiro (`.kiro/`):**
- Kiro documents workspace steering in `.kiro/steering/`. `.kiroignore` controls which files the agent reads ("uses gitignore syntax"), not git tracking. — [Kiro steering docs](https://kiro.dev/docs/steering/), [Kiro .kiroignore docs](https://kiro.dev/docs/kiroignore/)
- Third-party guidance says to commit steering files. One project issue proposed adding `.kiro` to `.gitignore` because Kiro stores "settings, session attributes, and more" there. — [AWS Builder Center article](https://builder.aws.com/content/3H9JlIsU6ncPg3dO91ZdeQyy4M3/steering-files-the-config-layer-that-makes-your-ai-coding-agent-actually-understand-you), [powertools-lambda-typescript#4283](https://github.com/aws-powertools/powertools-lambda-typescript/issues/4283)

**Cline memory bank (`memory-bank/`):**
- Cline's docs describe memory-bank files as plain Markdown in the project and do not say whether to commit them. A vendor blog states the trade-off: committing causes merge conflicts, and ignoring traps memory on one machine (opinion, not Cline's guidance). — [Cline memory bank docs](https://docs.cline.bot/best-practices/memory-bank), [Fast.io blog](https://fast.io/resources/cline-memory-bank-guide/)

### Inferences
- Spec Kit's split (shared specs tracked, per-checkout pointer `feature.json` ignored) maps directly onto shade-kit's `.shadekit/` layout. It is a "partial detached" precedent, and the per-checkout active-feature pointer is the part every kit treats as local.
- OpenSpec stores are the closest prior art to "state in a separate (private) repo": an explicit name registry per machine, a flag or root-selection line on every command, and no automatic sync. Its pain point (a manual registry per machine, a single checkout per ID) is a useful warning.
- Task Master and Aider handle "don't commit" by editing the tracked `.gitignore`. In a team or OSS repo that change is itself visible, which is the opposite of stealth.

### Gaps
- Agent OS (buildermethods/agent-os), Roo Code, and Continue: my issue searches found nothing relevant, and I did not read their docs. I have no sourced statement on local-only modes for them.
- Kiro: I found no official page on which `.kiro/` subfolders to commit or ignore.

## Personal / local agent instruction files (Claude Code, Codex, Copilot) and how kits use them

### Takeaway
All three target agents have uncommitted instruction locations, but only Claude Code has a per-project personal file (`CLAUDE.local.md`, documented and not deprecated as of late 2026; Claude Code also supports home-directory `@~/…` imports). Codex has a per-directory `AGENTS.override.md` that replaces `AGENTS.md` in the same directory, plus a global `~/.codex/AGENTS.md`. Copilot CLI has user-level `~/.copilot/copilot-instructions.md` and an env var `COPILOT_CUSTOM_INSTRUCTIONS_DIRS` for extra instruction directories. Beads avoids tracked agent files in stealth mode by skipping them and offering user-level (`--global`) hook and instruction installs.

### Cited Findings
- Claude Code memory locations: user `~/.claude/CLAUDE.md`; project `./CLAUDE.md` or `./.claude/CLAUDE.md`; "**Local instructions** | `./CLAUDE.local.md` | Personal project-specific preferences; add to `.gitignore`". "Within each directory, `CLAUDE.local.md` is appended after `CLAUDE.md`." — [Claude Code memory docs](https://code.claude.com/docs/en/memory)
- `CLAUDE.local.md` must be ignored by the user: "Add `CLAUDE.local.md` to your `.gitignore`… With `CLAUDE_CODE_NEW_INIT=1` set, running `/init` and choosing the personal option does this for you." — [Claude Code memory docs](https://code.claude.com/docs/en/memory)
- Deprecation history: older docs (mid-2025) called `CLAUDE.local.md` "deprecated in favor of imports". Issue #2394 (opened 2025-06-21, closed 2025-12-02) ended with a maintainer comment: "claude.local.md does still work. i just merged an update to the docs". The current docs list it as supported. — [anthropics/claude-code#2394](https://github.com/anthropics/claude-code/issues/2394), [Claude Code memory docs](https://code.claude.com/docs/en/memory)
- Worktree caveat and the import alternative: "a gitignored `CLAUDE.local.md` only exists in the worktree where you created it. To share personal instructions across worktrees, import a file from your home directory instead: `- @~/.claude/my-project-instructions.md`". External imports trigger a one-time approval dialog per project. If the user declines, the imports stay disabled. — [Claude Code memory docs](https://code.claude.com/docs/en/memory)
- `.claude/rules/` supports symlinks. A symlink target outside the working directory is treated like an external import and needs approval. `~/.claude/rules/` loads without approval in every project. — [Claude Code memory docs](https://code.claude.com/docs/en/memory)
- `claudeMdExcludes` (glob on absolute paths, any settings layer, put it in `.claude/settings.local.json` to keep it local) skips specific CLAUDE.md files. — [Claude Code memory docs](https://code.claude.com/docs/en/memory)
- `.claude/settings.local.json`: "The first time Claude Code writes the file in a git repository that doesn't already ignore it, it adds `**/.claude/settings.local.json` to your global git excludes file". That file is `core.excludesFile` or `$XDG_CONFIG_HOME/git/ignore` / `~/.config/git/ignore`. In a worktree, Claude Code uses the file at the main checkout's root. — [Claude Code settings docs](https://code.claude.com/docs/en/settings)
- Cloud sessions: "User and project local settings… aren't read in the cloud environment… the local file isn't in the clone." — [Claude Code settings docs](https://code.claude.com/docs/en/settings)
- Codex: global level "reads `AGENTS.override.md` if it exists. Otherwise… `AGENTS.md`" in `~/.codex` (or `CODEX_HOME`). In the project, Codex walks from the git root down to the cwd, and per directory checks "`AGENTS.override.md`, then `AGENTS.md`, then any fallback names in `project_doc_fallback_filenames`", with "at most one file per directory". The combined size is capped by `project_doc_max_bytes` (32 KiB default). The page does not address uncommitted project-level files. — [Codex AGENTS.md docs](https://learn.chatgpt.com/docs/agent-configuration/agents-md) (redirect target of developers.openai.com/codex/guides/agents-md)
- Copilot CLI reads `.github/copilot-instructions.md`, `.github/instructions/**/*.instructions.md`, `AGENTS.md`, `CLAUDE.md` (also `.claude/CLAUDE.md`), and `GEMINI.md`. Personal: `$HOME/.copilot/copilot-instructions.md` and `$HOME/.copilot/instructions/**/*.instructions.md`. `COPILOT_CUSTOM_INSTRUCTIONS_DIRS` "Adds directories containing extra `AGENTS.md` and `*.instructions.md` files". `COPILOT_HOME` replaces `$HOME/.copilot`. Copilot "does not define a general precedence order between these files". — [GitHub Docs: Copilot CLI custom instructions](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-custom-instructions)
- Beads: stealth skips AGENTS.md and the integrations. `bd setup claude --global` writes `~/.claude/settings.json` + `~/.claude/CLAUDE.md`. Gemini's default install goes to user-level `~/.gemini/GEMINI.md`, where "the section applies only in repositories that use beads" because it delegates to `bd prime`. — [docs/getting-started/ide-setup.md](https://github.com/gastownhall/beads/blob/main/docs/getting-started/ide-setup.md)

### Inferences
- For shade-kit's managed section in detached mode, the per-agent options are:
  - **Claude Code:** a `CLAUDE.local.md` excluded through `.git/info/exclude`. It is appended after CLAUDE.md, so it does not replace CLAUDE.md, but it exists in only one worktree. An `@~/…` import works across worktrees but needs a tracked file or `CLAUDE.local.md` to hold it, and shows an approval dialog.
  - **Codex:** a repo-root `AGENTS.override.md` would replace the tracked `AGENTS.md` for that directory ("at most one file per directory"), so the kit would have to copy the team's AGENTS.md content into it. This is an inference from the documented discovery rule; I found no kit doing it.
  - **Copilot CLI:** `COPILOT_CUSTOM_INSTRUCTIONS_DIRS` could point at the detached state directory, but it is an env var, so the user must set it.
  - **All three:** Beads' approach also works: user-level instructions that tell the agent to run the CLI, which detects whether the repo is set up.
- An excluded file in the repo (CLAUDE.local.md, settings.local.json) does not reach cloud or remote agent sessions that start from a fresh clone. Detached mode is necessarily local-machine-only unless the state is synced separately.

### Gaps
- I did not verify whether Codex or Copilot CLI read any `*.local.md` variant. The fetched docs name none.
- I found no kit that writes `AGENTS.override.md` for stealth purposes.

## Non-AI prior art: configurable state locations, exclusion mechanisms, env-var overrides

### Takeaway
Git itself defines the three ignore tiers: tracked `.gitignore` (shared), `$GIT_COMMON_DIR/info/exclude` (per repo, not shared), and `core.excludesFile` (per user, all repos). Mature tools keep per-working-directory state either in an env-var-relocatable directory (Terraform `TF_DATA_DIR`, Beads `BEADS_DIR`), in git refs outside the working tree (git-bug), or in a user-level store keyed by path (direnv's allow list, OpenSpec store registry).

### Cited Findings
- Git: "Patterns which are specific to a particular repository but which do not need to be shared with other related repositories (e.g., auxiliary files that live inside the repository but are specific to one user's workflow) should go into the `$GIT_COMMON_DIR/info/exclude` file." `core.excludesFile` (default `$XDG_CONFIG_HOME/git/ignore`, else `$HOME/.config/git/ignore`) is for patterns a user wants ignored everywhere. "Files already tracked by Git are not affected." — [gitignore documentation](https://git-scm.com/docs/gitignore)
- Terraform: per-working-directory data goes into `.terraform` in the current directory. `TF_DATA_DIR` overrides it "if non-empty" and must be set consistently "beginning with `terraform init`… or else Terraform may be unable to find providers, modules, and other artifacts". — [Terraform environment variables](https://developer.hashicorp.com/terraform/cli/config/environment-variables)
- git-bug: "no files are added in your project", and collaboration uses "your normal git remote… push and pull your bugs" (`git bug push/pull`). Data is a chain of commits exposed "as a git `Reference` under `refs/<namespace>/<id>`" so it can be pushed to a remote. — [git-bug README](https://github.com/git-bug/git-bug), [git-bug data model](https://github.com/git-bug/git-bug/blob/master/doc/design/data-model.md)
- Beads today stores issue data under `refs/dolt/data` on the git remote, outside normal branches. Branch protection is not affected. — [beads protected-branches doc](https://github.com/gastownhall/beads/blob/main/docs/reference/protected-branches.md)
- direnv: a per-directory `.envrc` must be authorized with `direnv allow`. The user-level `direnv.toml` `[whitelist]` (`prefix`/`exact`) trusts directory hierarchies by path from outside the repo. — [direnv man page](https://github.com/direnv/direnv/blob/master/man/direnv.1.md), [direnv.toml man page](https://github.com/direnv/direnv/blob/master/man/direnv.toml.1.md)
- Claude Code uses the user-level global excludes file for `settings.local.json` (pattern `**/.claude/settings.local.json`). — [Claude Code settings docs](https://code.claude.com/docs/en/settings)

### Inferences
- Pattern menu for shade-kit:
  - **In-repo state, made invisible with `.git/info/exclude`:** Beads stealth. Simplest; agents find files at the usual path. Lost on re-clone; shared across worktrees only for the exclude, while the files themselves are per worktree.
  - **Relocatable state directory through env var or config:** `TF_DATA_DIR`, `BEADS_DIR`, `SPECIFY_FEATURE_DIRECTORY`. Every invocation must agree, which is Terraform's stated caveat.
  - **User-level registry mapping repo → external state dir:** OpenSpec stores, direnv allow list.
  - **State in git refs outside branches:** git-bug, Beads Dolt refs. Invisible in the working tree, but pushing to the shared origin exposes it.
- Global `core.excludesFile` patterns are repo-agnostic. Path-anchored patterns for a specific repo do not work there (Beads #704), so a per-repo opt-out belongs in `.git/info/exclude`.

### Gaps
- I did not verify pre-commit (`PRE_COMMIT_HOME`), git-lfs storage config, or JetBrains `.idea/workspace.xml` conventions against sources in this pass, so no claims are made about them.

## Sharing a detached state across machines and for backup

### Takeaway
Documented patterns: (1) a separate git repo for the state that the user commits and pushes themselves (OpenSpec stores, Beads contributor planning repo `~/.beads-planning`); (2) a separate ref namespace on a remote (git-bug `refs/<namespace>/…`, Beads `refs/dolt/data`); (3) the historical Beads `beads-sync` branch with hidden worktrees in `.git/beads-worktrees/`, which was removed. For stealth users, the documented risk is that a ref-based sync defaults to the shared origin and leaks the data.

### Cited Findings
- OpenSpec: "A store is just a git repo. You commit, push, pull, and review it yourself. OpenSpec never clones, syncs, or pushes anything on its own." `--remote` records the clone URL in `.openspec-store/store.yaml` so health checks can print a fix command. Each teammate runs `git clone …` and then `openspec store register <path>`. — [OpenSpec stores user guide](https://github.com/Fission-AI/OpenSpec/blob/main/docs/stores-beta/user-guide.md)
- Beads contributor mode puts the planning repo at `~/.beads-planning` and runs `git init` on it. — [contributor-workflow example](https://github.com/gastownhall/beads/blob/main/examples/contributor-workflow/README.md)
- Beads: cross-machine sync uses "`bd dolt push` / `bd dolt pull` against `refs/dolt/data` on your git remote". `.beads/issues.jsonl` "is an export for viewers and interchange, not the source of truth or a backup". — [Beads README](https://github.com/gastownhall/beads)
- Beads legacy `sync.branch` (`beads-sync` branch + `.git/beads-worktrees/`) was removed. — [beads protected-branches doc](https://github.com/gastownhall/beads/blob/main/docs/reference/protected-branches.md)
- Risks: Dolt auto-configured git `origin` as its remote, and pushes went there without confirmation, in one case to a public repo. — [beads#5068](https://github.com/gastownhall/beads/issues/5068), [beads#3463](https://github.com/gastownhall/beads/issues/3463). `dolt.local-only: true` stops network sync. — [docs/reference/configuration.md](https://github.com/gastownhall/beads/blob/main/docs/reference/configuration.md)
- git-bug pushes its refs to "your normal git remote". — [git-bug README](https://github.com/git-bug/git-bug)

### Inferences
- For shade-kit, which by P7 never commits or pushes, the safest documented analogue is OpenSpec's model: state in a separate directory that the user may make a git repo and push to a private remote; the kit only resolves the path. Ref-based sync on the project's origin contradicts both P7 and the purpose of stealth.
- A state directory outside the repo needs a stable key per repository (path, remote URL, or ID). OpenSpec's per-machine registry shows the friction: one checkout per ID, and manual registration on each machine (#1950).

### Gaps
- I found no documented kit that keys external state by git remote URL or repo ID rather than an explicit registry or env var.
- I did not research user reports of syncing a stealth `.beads/` through a private Dolt remote.
