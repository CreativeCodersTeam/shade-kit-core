# Git mechanisms for keeping `.shadekit/` out of commits (detached mode)

Evidence conventions used below:
- **[Local experiment]** = reproduced on 2026-12-08 with `git version 2.54.0 (Apple Git-157)` on macOS in a throw-away repo
  (main worktree + linked worktree + submodule + bare clone). These are verified behaviors of that git version, not
  documentation statements. Windows/Linux were not run locally.
- Everything else carries a source URL. Unverified items are in the Gaps subsections.

## 1. In-tree but ignored: `.gitignore` vs `.git/info/exclude` vs global `core.excludesFile` vs self-ignoring `.shadekit/.gitignore`

### Takeaway
`$GIT_COMMON_DIR/info/exclude` is git's officially intended place for "repository-specific, not shared" ignore patterns,
it is local (never committed, never cloned) and is shared by all linked worktrees; a self-ignoring `.shadekit/.gitignore`
containing `*` (the jj pattern) works without touching any file outside `.shadekit/` and also travels with the directory
into every worktree/copy. Both keep files on disk inside the working tree, so `git clean -x/-X -d`, `git stash -a`, and
`git add -f` remain hazards.

### Cited Findings
- Ignore pattern precedence (highest to lowest): command line; `.gitignore` in the path's directory or any parent up to
  the top level; `$GIT_COMMON_DIR/info/exclude`; the file named by `core.excludesFile`. Within one level the last matching
  pattern wins. — [gitignore docs](https://git-scm.com/docs/gitignore)
- Official guidance: patterns "which should be version-controlled and distributed ... via clone" go in `.gitignore`;
  patterns "specific to a particular repository but which do not need to be shared ... (e.g., auxiliary files that live
  inside the repository but are specific to one user's workflow) should go into the `$GIT_COMMON_DIR/info/exclude`
  file"; patterns a user wants ignored "in all situations" go into `core.excludesFile`. — [gitignore docs](https://git-scm.com/docs/gitignore)
- The current gitignore page names the file `$GIT_COMMON_DIR/info/exclude` (not `$GIT_DIR/info/exclude`). —
  [gitignore docs](https://git-scm.com/docs/gitignore); gitrepository-layout: the `info` directory "is ignored if
  $GIT_COMMON_DIR is set and "$GIT_COMMON_DIR/info" will be used instead." — [gitrepository-layout](https://git-scm.com/docs/gitrepository-layout)
- **[Local experiment]** In a linked worktree, `git rev-parse --git-path info/exclude` returned
  `<main>/.git/info/exclude` (common dir), while `git rev-parse --git-dir` returned `<main>/.git/worktrees/wt`. A
  `.shadekit/` line added via that path made `git check-ignore -v` report `<main>/.git/info/exclude:7:.shadekit/` in
  BOTH the main and the linked worktree. => one entry covers all worktrees of a repo.
- **[Local experiment]** Submodule: inside `sub/`, `.git` is a gitfile `gitdir: ../.git/modules/sub`, and
  `git rev-parse --git-path info/exclude` returned `<super>/.git/modules/sub/info/exclude` — i.e. a submodule has its
  own exclude file; an entry in the superproject's exclude does not apply inside the submodule.
- **[Local experiment]** A fresh `git clone` gets only the default template `info/exclude` (no custom lines): the entry
  is lost on re-clone and must be re-created by the tool (e.g. on every `init`/`status`).
- Default `core.excludesFile` is `$XDG_CONFIG_HOME/git/ignore`, or `$HOME/.config/git/ignore` if `XDG_CONFIG_HOME` is
  unset or empty. — [gitignore docs](https://git-scm.com/docs/gitignore)
  - Inference: writing to the global excludes file changes behavior for every repo of the user (and a user may have set
    `core.excludesFile` to a custom path, so the tool must read `git config core.excludesFile` rather than assume the
    default). It is the most invasive of the three for a tool to write.
- "Files already tracked by Git are not affected" by ignore rules; to stop tracking use `git rm --cached` and then add
  the pattern. — [gitignore docs](https://git-scm.com/docs/gitignore); same in
  [Git FAQ](https://git-scm.com/docs/gitfaq) ("I asked Git to ignore various files, yet they are still tracked").
  - Consequence: switching an existing repo whose `.shadekit/` is already committed to detached mode requires
    `git rm --cached -r .shadekit` + a commit — i.e. a commit the tool must not make (P7); the human must do it.
- "It is not possible to re-include a file if a parent directory of that file is excluded." — [gitignore docs](https://git-scm.com/docs/gitignore)
  (relevant if a team wants to commit only part of `.shadekit/`).
- "Git does not follow symbolic links when accessing a `.gitignore` file in the working tree"; the pattern `foo/`
  "will not match a regular file or a symbolic link `foo`". — [gitignore docs](https://git-scm.com/docs/gitignore)
  - Consequence: if `.shadekit` becomes a symlink, an exclude line `.shadekit/` (trailing slash) does NOT ignore it; use
    `/.shadekit` (no trailing slash).
- Self-ignoring directory precedent: Jujutsu's manual colocation steps include `echo '/*' > .jj/.gitignore` with the
  comment "Ignore the .jj directory in Git"; `jj git colocation enable` "automates" that process. —
  [jj git-compatibility](https://docs.jj-vcs.dev/latest/git-compatibility/)
- **[Local experiment]** With only `.shadekit/.gitignore` containing `*` (no other ignore rule): `git check-ignore -v`
  reports `.shadekit/.gitignore:1:*` for `.shadekit/a` and for `.shadekit/.gitignore` itself; `git status --porcelain`
  shows nothing; `git status --ignored` shows `!! .shadekit/`; `git add -A` adds nothing. Note `git check-ignore .shadekit`
  (the directory path itself) prints nothing because the pattern applies to entries inside the directory.
- Beads (issue tracker for AI agents) precedent: `bd init --stealth` adds `.beads/` to `.git/info/exclude` so Beads files
  stay out of commits; `--setup-exclude` configures `.git/info/exclude` only ("for forks"). The same CLI reference's flag
  table instead describes `--stealth` as "global gitattributes and gitignore, no local repo tracking" — the docs
  contradict themselves. — [beads bd init reference](https://beads.gascity.com/cli-reference/init.md);
  [Beads stealth-mode guide (third-party Mintlify mirror)](https://www.mintlify.com/steveyegge/beads/guides/stealth-mode)

Risks of every in-tree-ignored variant:
- `git clean`: default removes only untracked, non-ignored files; `-x` also removes ignored files; `-X` removes only
  ignored files; without `-d` git clean does not recurse into untracked directories; `clean.requireForce` defaults to
  true so `-f` is required; git refuses to remove untracked nested git repositories "unless a second -f is given". —
  [git-clean docs](https://git-scm.com/docs/git-clean)
  - **[Local experiment]** With `.shadekit/` ignored (exclude or self-`*`): `git clean -n -d` → nothing;
    `git clean -n -X` → nothing (no `-d`); `git clean -n -dX` and `git clean -n -dx` → `Would remove .shadekit/`.
    `git clean -fdx` (a common "pristine build" command) therefore deletes the whole detached state.
  - Inference: a `.shadekit/` that is itself a nested git repo (contains `.git`) survives `git clean -fdx` (needs `-ffdx`).
- **[Local experiment]** `git stash -u` on a repo whose only change is the ignored `.shadekit/` → "No local changes to
  save" (state untouched); `git stash -a` (`--all`, includes ignored files) moved `.shadekit/` into the stash and removed
  it from disk until `git stash pop`.
- **[Local experiment]** `git add .shadekit` on an ignored path fails (exit 1, hint "Use -f if you really want to add
  them"); `git add -f .shadekit/a` stages it anyway. After that, ignore rules no longer apply to the tracked file
  (see gitignore "already tracked" rule above).

### Inferences
- Ranking for detached mode: (1) self-ignoring `.shadekit/.gitignore` with `*` — zero changes outside `.shadekit/`,
  survives in any worktree once created there, robust against users editing `.git/info/exclude`, works in submodules and
  in sandboxes that block `.git/` writes; (2) `info/exclude` via `git rev-parse --git-path info/exclude` — no file in the
  tree, but must be written inside `.git/` (blocked by some agent sandboxes, see §3) and is lost on re-clone; both can be
  combined (belt and braces). Committed `.gitignore` contradicts "not visible in the repo". Global excludes file is too
  invasive for a per-repo mode.
- Because the state remains a plain directory at the working-tree root, the CLI's discovery (`git rev-parse
  --show-toplevel` + `.shadekit/`) and the skills' direct Markdown writes keep working unchanged — this is the
  lowest-change detached mode. The cost is the `git clean -dx`/`stash -a` deletion hazard and "one state per worktree".
- In linked worktrees an in-tree `.shadekit/` exists separately per worktree (each worktree has its own working tree), so
  per-worktree state divergence is inherent to in-tree storage, whichever ignore mechanism is used.

### Gaps
- Did not verify IDE behavior (Rider/VS Code "show ignored files", search exclusion of ignored folders); no authoritative
  source fetched.
- Behavior on Windows (`core.autocrlf`, case-insensitive matching of `.shadekit` vs `.ShadeKit` through `core.ignoreCase`)
  not tested.

## 2. `git update-index --skip-worktree` / `--assume-unchanged`

### Takeaway
Unsuitable on two independent grounds: the git docs explicitly say these bits do not work for ignoring changes to
tracked files, and they only apply to paths that are already in the index (i.e. `.shadekit/` would already be committed,
which is exactly what detached mode must avoid).

### Cited Findings
- "Users often try to use the assume-unchanged and skip-worktree bits to tell Git to ignore changes to files that are
  tracked. This does not work as expected, since Git may still check working tree files against the index when
  performing certain operations. In general, Git does not provide a way to ignore changes to tracked files, so alternate
  solutions are recommended." — [git-update-index NOTES](https://git-scm.com/docs/git-update-index)
- `--assume-unchanged` is a performance promise ("the user promises not to change the file"), helpful on filesystems
  with slow lstat; "Git will fail (gracefully) in case it needs to modify this file in the index e.g. when merging in a
  commit". — [git-update-index](https://git-scm.com/docs/git-update-index)
- skip-worktree low-level flags "predated" `git sparse-checkout`, which is "strongly encourage[d]" instead. —
  [git-update-index](https://git-scm.com/docs/git-update-index)
- Git FAQ "How do I ignore changes to a tracked file?": "Git doesn't provide a way to do this ... It's tempting to try to
  use certain features of `git update-index`, namely the assume-unchanged and skip-worktree bits, but these don't work
  properly for this purpose and shouldn't be used this way." — [Git FAQ](https://git-scm.com/docs/gitfaq)
- **[Local experiment]** `git update-index --skip-worktree .shadekit/a` on an untracked file → `fatal: Unable to mark
  file .shadekit/a` (the bits require an index entry).

### Inferences
- These bits are local-only index flags; they would hide edits but the files (and their history) would still be in the
  shared repo — the opposite of detached mode. Reject.

### Gaps
- None material.

## 3. Out-of-tree storage inside `.git/` (`--git-dir` / `--git-common-dir`)

### Takeaway
A directory such as `$(git rev-parse --path-format=absolute --git-common-dir)/shadekit` is invisible to commits,
untouched by `git clean`, `stash`, and `gc`, and shared by all worktrees; but it is lost on re-clone, lives in a
per-submodule location, and — decisively for an AI-agent tool — OpenAI Codex's sandbox keeps `.git/` read-only even in
writable workspace roots, so agents (and the CLI started by them) may be unable to write artifacts there.

### Cited Findings
- Precedents: git-lfs default storage is "`lfs` in Git repository directory (usually `.git/lfs`)"; a non-absolute
  `lfs.storage` "is relativized to inside of Git repository directory". — [git-lfs-config](https://github.com/git-lfs/git-lfs/blob/main/docs/man/git-lfs-config.adoc)
- Linked worktree layout: each linked worktree has a private `$GIT_DIR/worktrees/<id>`; inside it `$GIT_DIR` points to
  that private dir and `$GIT_COMMON_DIR` to the main `.git`; "`git rev-parse --git-path` uses either `$GIT_DIR` or
  `$GIT_COMMON_DIR` depending on the path"; "do not make any assumption about whether a path belongs to `$GIT_DIR` or
  `$GIT_COMMON_DIR` ... Use `git rev-parse --git-path` to get the final path." — [git-worktree DETAILS](https://git-scm.com/docs/git-worktree)
- gitrepository-layout: "most of files in $GIT_DIR are per-worktree with a few known exceptions. All files under
  _common_ however will be shared"; `info`, `hooks`, `logs` (except `logs/HEAD`), `worktrees`, `config` use
  `$GIT_COMMON_DIR`. — [gitrepository-layout](https://git-scm.com/docs/gitrepository-layout)
- **[Local experiment]** For an unknown name, `git rev-parse --git-path shadekit` in a linked worktree returned the
  PER-WORKTREE path `<main>/.git/worktrees/wt/shadekit`, not the common dir. In the main worktree it returned the relative
  path `.git/shadekit`; `--path-format=absolute` makes it absolute. => For shared state use
  `git rev-parse --path-format=absolute --git-common-dir` + `/shadekit`; for per-worktree state use `--git-dir`.
- Per-worktree admin dirs are deleted: a worktree deleted without `git worktree remove` has its admin files "eventually
  ... removed automatically (see `gc.worktreePruneExpire`)", or via `git worktree prune`. — [git-worktree](https://git-scm.com/docs/git-worktree)
  - Inference: state kept in `--git-dir` of a linked worktree disappears with the worktree; state in the common dir
    survives.
- **[Local experiment]** A file at `.git/shadekit/state.json` survived `git gc --prune=now --aggressive` unchanged (gc
  ignores unknown files in `$GIT_DIR`).
- gitrepository-layout does not document third-party files in `$GIT_DIR` (no statement either way); the only
  convention it mentions for porcelains is `info/exclude`. — [gitrepository-layout](https://git-scm.com/docs/gitrepository-layout)
- Submodules: the working tree has a gitfile `gitdir: <path>`, "usually managed via the git submodule and git worktree
  commands". — [gitrepository-layout](https://git-scm.com/docs/gitrepository-layout)
  - **[Local experiment]** In a submodule, `--git-dir` and `--git-common-dir` both resolve to
    `<super>/.git/modules/sub`; `--show-superproject-working-tree` gives the superproject root. A `.git/`-stored state
    would be per-submodule unless the tool deliberately walks up to the superproject.
- **[Local experiment]** Bare repo: `git rev-parse --is-bare-repository` = `true`, `--git-dir` = `.`, and
  `--show-toplevel` fails with "fatal: this operation must be run in a work tree". The same failure occurs when the
  current directory is inside `.git/` (`--is-inside-git-dir` = `true`). => The CLI must keep requiring a work tree.
- Jujutsu colocated repos put `.jj` next to `.git` at the top level (not inside `.git`); jj commits get "a ref starting
  with `refs/jj/` to prevent GC"; `git-worktree` is listed as unsupported (jj has its own workspaces). —
  [jj git-compatibility](https://docs.jj-vcs.dev/latest/git-compatibility/)
- AI agent sandbox: OpenAI Codex permission profiles that extend `:workspace` keep "the workspace root's `.git`,
  `.agents`, `.codex`, and `.aws` paths read-only"; "paths such as .git/, .agents/, .codex/, and .aws/ within a workspace
  root are read-only ... unless you explicitly override those rules". — [Codex permissions](https://learn.chatgpt.com/docs/permissions.md)
  (redirected from developers.openai.com/codex/permissions). A third-party mirror adds that this is enforced recursively
  (e.g. `.git/hooks`). — [Mintlify mirror of Codex sandboxing](https://www.mintlify.com/openai/codex/architecture/sandboxing)
  (unofficial; recursion not confirmed in official text I fetched).
- Codex `workspace-write`: "The agent can read files, edit within the workspace, and run routine local commands inside
  that boundary"; "writable roots let you extend the places it can modify". — [Codex sandboxing](https://learn.chatgpt.com/docs/sandboxing.md)

### Inferences
- Storing `.shadekit` inside `.git/` conflicts with the skill design where agents write Markdown artifacts directly
  (CLAUDE.md "Skills write the Markdown artifacts in `.shadekit/features/<id>/` directly"): under default Codex
  workspace-write, both the agent's file edits and a `shade-kit` child process spawned by the agent would be denied
  writes into `.git/`. This is the strongest practical argument against `.git/`-internal storage for this tool.
- Agents also routinely avoid/are discouraged from reading `.git/` internals; artifacts there are less discoverable to
  humans (hidden, inside the git admin dir).
- Choosing `--git-common-dir` gives one shared state across worktrees (matches today's single-feature-set semantics
  only if features are not branch-specific); `--git-dir` gives per-worktree state that is pruned with the worktree.

### Gaps
- Did not verify Claude Code's or GitHub Copilot CLI's sandbox rules for writes into `.git/` (no source fetched).
  Unverified.
- Did not fetch git-branchless, git-absorb, git-bug cache docs for their exact `.git/` subpaths (git-bug's design doc
  fetched does not mention a `.git/git-bug` cache). Unverified.
- Whether git-lfs uses the common dir in linked worktrees is not stated in the fetched lfs-config doc.

## 4. Out-of-tree storage in user directories (XDG / `%LOCALAPPDATA%` / `~/Library/Application Support`)

### Takeaway
User-level storage is invisible to git and survives `git clean`, but requires a repo-identity key; every key choice has
failure modes (path hash breaks on move/rename, remote URL collides across clones, root commit is shared by forks and
all clones, a `git config --local` id is lost on re-clone and is shared across worktrees). It also sits outside the
workspace, which agent sandboxes typically do not allow writing to by default.

### Cited Findings
- XDG Base Directory Specification 0.8 (8 May 2021): `$XDG_DATA_HOME` default `$HOME/.local/share` ("user-specific data
  files"); `$XDG_CONFIG_HOME` default `$HOME/.config`; `$XDG_STATE_HOME` default `$HOME/.local/state`, for "state data
  that should persist between (application) restarts" but "not important or portable enough to the user that it should
  be stored in $XDG_DATA_HOME"; `$XDG_CACHE_HOME` default `$HOME/.cache`; "All paths set in these environment variables
  must be absolute" — relative ones are invalid and ignored. — [XDG Base Directory spec](https://specifications.freedesktop.org/basedir/latest/)
  - Inference: spec/plan/dev artifacts written by humans/agents are "important" user data → `$XDG_DATA_HOME`, not
    `$XDG_STATE_HOME` or cache.
- .NET `SpecialFolder.LocalApplicationData`: "application-specific data that is used by the current, non-roaming user";
  `ApplicationData` is the roaming equivalent; `UserProfile`: "Applications should not create files or folders at this
  level". — [Environment.SpecialFolder](https://learn.microsoft.com/en-us/dotnet/api/system.environment.specialfolder)
- .NET 8 breaking change on macOS: `ApplicationData` changed from `$HOME/.config` and `LocalApplicationData` from
  `$HOME/.local/share` to `NSApplicationSupportDirectory` (`Library/Application Support`). —
  [.NET 8 GetFolderPath on Unix](https://learn.microsoft.com/en-us/dotnet/core/compatibility/core-libraries/8.0/getfolderpath-unix)
  - **[Local experiment]** On this Mac with .NET runtime 11.0.0 (via `dotnet fsi`), both `LocalApplicationData` and
    `ApplicationData` returned `/Users/chris/Library/Application Support`.
- **[Local experiment]** `git config --local shadekit.id abc` in the main worktree is visible from a linked worktree
  (`git -C ../wt config --get shadekit.id` → `abc`) — the repo config is shared. Per git-worktree: "By default, the
  repository config file is shared across all worktrees"; per-worktree values need `extensions.worktreeConfig=true` and
  `git config --worktree` (file at `git rev-parse --git-path config.worktree`), and "Older Git versions will refuse to
  access repositories with this extension". — [git-worktree CONFIGURATION FILE](https://git-scm.com/docs/git-worktree)
  - Note: writing a repo-id into `.git/config` is itself a write into `.git/` (same sandbox issue as §3).
- **[Local experiment]** A fresh clone does not carry `.git/config` custom keys or `info/exclude` lines (only
  default template) — so a config-stored repo id is lost on re-clone (inferred from the clone output; `.git/config` of a
  clone is generated fresh).

### Inferences
- Key options:
  - Working-tree path hash: stable per checkout, distinct per worktree and per clone; breaks on move/rename (orphaned
    state); case/symlink normalization needed (`Path.GetFullPath`, macOS `/var`→`/private/var`).
  - Remote URL: same for all clones and forks with the same origin → unintended sharing; missing for local-only repos;
    URL forms vary (ssh vs https).
  - Root commit hash: identical for all clones/forks; ambiguous for repos with several roots; absent in empty repos.
  - `git config --local shadekit.id` (random UUID): survives move/rename; shared by worktrees; lost on re-clone; needs a
    write into `.git/config`.
  - Hybrid (UUID in `.shadekit`-pointer file or git config + path fallback) is the usual compromise.
- The skills' "write artifacts in `.shadekit/features/<id>/`" assumption breaks unless the CLI returns the absolute
  state path in its `--json` envelope; AI agents then write outside the repo, which Codex workspace-write does not allow
  without `writable_roots` (see §3 source).
- Advantage: survives `git clean -fdx`, `git stash -a`, branch switches, worktree removal; enables a single place for
  backups.

### Gaps
- Linux mapping of `SpecialFolder.LocalApplicationData`/`ApplicationData` (expected `$XDG_DATA_HOME`/`~/.local/share`
  and `$XDG_CONFIG_HOME`/`~/.config`) was not verified from an official source in this session — unverified.
- Windows `%LOCALAPPDATA%` path not verified locally.
- No precedent tool documentation fetched for repo-keyed user-dir state (e.g. direnv's allow list, pre-commit cache).

## 5. Storing state in git objects without commits on normal branches (custom refs, orphan branch, notes)

### Takeaway
A custom ref namespace (`refs/shadekit/*`) holding commits built with `hash-object`/`mktree`/`commit-tree`/`update-ref`
is GC-safe, not cloned/fetched by default, and shared across worktrees — but it still creates commit objects (in tension
with P7 "never commits"), makes the state non-editable as plain files for agents, and shows up in `git log --all`.

### Cited Findings
- git-bug stores entities as chains of commits exposed as "`refs/<namespace>/<id>`"; each edit session is a JSON blob in
  a tree; the reference "can later be used to push our data to a git remote". — [git-bug data model](https://github.com/git-bug/git-bug/blob/master/doc/design/data-model.md)
- Jujutsu keeps its commits alive with refs "starting with `refs/jj/` to prevent GC". — [jj git-compatibility](https://docs.jj-vcs.dev/latest/git-compatibility/)
- Refs: "all refs starting with `refs/` are shared" across worktrees, except `refs/bisect`, `refs/worktree`,
  `refs/rewritten`. — [git-worktree REFS](https://git-scm.com/docs/git-worktree)
  - Inference: `refs/worktree/shadekit` would give per-worktree object-based state; `refs/shadekit/*` shared state.
- **[Local experiment]** A commit created via `git hash-object -w` → `git mktree` → `git commit-tree` →
  `git update-ref refs/shadekit/state` survived `git gc --prune=now`; it does not appear on any branch, but DOES appear
  in `git log --all`. A `git clone` of that repo contained only `refs/heads/*` and `refs/remotes/origin/*` — no
  `refs/shadekit/*` (not transferred by default).
- Beads also documents a separate sync-branch approach for protected branches (page referenced in search but the fetched
  URL returned 404). — unverified.

### Inferences
- `commit-tree` + `update-ref` are commits in the git sense even though no branch moves; whether this violates P7 ("the
  kit never commits, pushes, or creates branches") is a policy question — an orphan branch clearly "creates branches" and
  is ruled out; a custom ref namespace is borderline.
- Agents/skills could no longer edit Markdown artifacts with plain file tools; the CLI would need to materialize/
  serialize files on every step → large redesign. `git push --mirror` or `--all`-style tooling and some GUIs will expose
  the refs.
- git notes attach data to existing commits (not to features) — a poor fit for feature folders.

### Gaps
- Did not fetch git-notes docs; default notes ref (`refs/notes/commits`) and default (non-)transfer of notes on
  fetch/push are unverified here.
- Behavior of `git push --mirror` / hosting providers with custom refs not verified.

## 6. Nested separate git repo, symlink/junction, `core.worktree` / `GIT_DIR` tricks

### Takeaway
A symlink `.shadekit` → external dir keeps discovery unchanged but has Windows privilege problems (Developer Mode or
admin required; junctions work unprivileged for directories) and needs an ignore pattern without trailing slash. A
nested git repo inside `.shadekit/` gives independent versioning/sharing of the state and protection from `git clean
-fdx` (needs `-ff`), but the outer repo sees it as an untracked nested repo (must still be ignored) and the tool must
never commit in it itself (P7).

### Cited Findings
- Windows: `CreateSymbolicLinkW` flag `SYMBOLIC_LINK_FLAG_ALLOW_UNPRIVILEGED_CREATE` (0x2) allows "creation of symbolic
  links when the process is not elevated. Developer Mode must first be enabled on the machine before this option will
  function." — [CreateSymbolicLinkW](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-createsymboliclinkw)
- Enabling Developer Mode "requires administrator access" and "If your device is owned by an organization, this option
  may be disabled." — [Windows developer settings](https://learn.microsoft.com/en-us/windows/apps/get-started/enable-your-device-for-development)
- Git for Windows: symlink creation needs `SeCreateSymbolicLinkPrivilege`, "by default assigned only to Administrators
  and guarded by UAC"; since Windows 10 1703 Developer Mode allows it without elevation; Git for Windows "disables
  support for symbolic links by default" (`core.symlinks`); "Directory junctions can be created by non-administrator
  users by default" (`mklink /j`). — [Git for Windows: Symbolic Links](https://gitforwindows.org/symbolic-links.html)
- gitignore `foo/` does not match a symlink `foo`; `.gitignore` files are not read through symlinks. — [gitignore docs](https://git-scm.com/docs/gitignore)
- `git clean` refuses to remove untracked nested git repositories "unless a second -f is given". — [git-clean](https://git-scm.com/docs/git-clean)
- Gitfile mechanism (`.git` file with `gitdir: <path>`) lets a working tree point to a repository elsewhere. —
  [gitrepository-layout](https://git-scm.com/docs/gitrepository-layout)
- `core.worktree` "should never be shared" between worktrees; with `extensions.worktreeConfig` it must live in
  `config.worktree`. — [git-worktree CONFIGURATION FILE](https://git-scm.com/docs/git-worktree)

### Inferences
- A separate state repo (e.g. `$XDG_DATA_HOME/shadekit/<repo-id>.git`) with `.shadekit` as its work tree via
  `git --git-dir=... --work-tree=.shadekit` keeps `.git` out of `.shadekit` (no nested-repo detection) and allows the
  human to version/share/back up state independently — but the human, not the tool, must commit there (P7).
- .NET: `Directory.CreateSymbolicLink` on Windows without Developer Mode/elevation fails; a junction fallback requires
  P/Invoke or `mklink /j` (not verified in .NET docs here). Symlink resolution also affects path comparisons
  (CLAUDE.md already notes `/var` → `/private/var`).
- Some agent sandboxes resolve symlinks and may deny writes when the target is outside writable roots (Codex
  workspace-write boundary, §3) — unverified for symlink specifically.

### Gaps
- No source fetched on how `System.IO.Directory.CreateSymbolicLink` / `FileSystemInfo.LinkTarget` behave for junctions
  on Windows.
- Agent sandbox handling of symlinks pointing outside the workspace: not verified.

## 7. Detecting at runtime whether `.shadekit/` is ignored / tracked (for `status`/`doctor`)

### Takeaway
Use `git ls-files` to detect tracked content and `git check-ignore` (with `--no-index` when tracked files exist) to
detect ignore coverage; use `-v` to report which source (exclude file, `.gitignore`, global) is responsible.

### Cited Findings
- **[Local experiment]** `git check-ignore -q <path>` exit codes: `0` = ignored, `1` = not ignored; it also returns `0`
  for a non-existent path under an ignored pattern (pure pattern match). `-v` prints `<source>:<line>:<pattern>\t<path>`,
  e.g. `.git/info/exclude:7:.shadekit/` or `.shadekit/.gitignore:1:*` — this identifies the mechanism in effect.
- **[Local experiment]** For a file that is tracked (after `git add -f`), `git check-ignore -v .shadekit/a` printed
  nothing with exit `1` (index wins), while `git check-ignore -v --no-index .shadekit/a` reported the matching pattern
  with exit `0`. Matches the gitignore rule "Files already tracked by Git are not affected" — [gitignore docs](https://git-scm.com/docs/gitignore)
- **[Local experiment]** `git ls-files --error-unmatch .shadekit` exits `0` if anything under `.shadekit` is tracked
  (also staged-only), `1` otherwise. `git status --porcelain --ignored` shows `!! .shadekit/` when fully ignored,
  `?? .shadekit/` when untracked and not ignored.
- **[Local experiment]** Check a probe path inside the directory (e.g. `.shadekit/config.json`), not the directory
  itself: with a self-ignoring `.shadekit/.gitignore`, `git check-ignore .shadekit` reports nothing although all
  contents are ignored.
- Exclude file location must be resolved with `git rev-parse --git-path info/exclude` (common dir in linked worktrees);
  never assume `.git/info/exclude` because in worktrees/submodules `.git` is a gitfile. — [git-worktree DETAILS](https://git-scm.com/docs/git-worktree);
  [gitrepository-layout](https://git-scm.com/docs/gitrepository-layout); confirmed by [Local experiment] in §1/§3.
- `git rev-parse --path-format=absolute` makes `--git-path`/`--git-common-dir` output absolute (main worktree otherwise
  returns relative `.git/...`). — [Local experiment]

### Inferences
- Suggested `doctor` states: tracked (`ls-files` hit) → "committed mode" or warn "detached but tracked — human must
  `git rm --cached -r .shadekit` and commit"; untracked & not ignored → warn "at risk of `git add -A`"; ignored → report
  source via `check-ignore -v --no-index`; also warn that `git clean -fdx`/`git stash -a` will remove it.
- All checks are read-only git calls, compatible with P7 and with sandboxes that forbid `.git/` writes.

### Gaps
- Exit-code behavior not tested on Windows; `--path-format` minimum git version not looked up (believed 2.31, unverified).
