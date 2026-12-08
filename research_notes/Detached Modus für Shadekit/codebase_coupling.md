# Codebase coupling between shade-kit and the in-repo `.shadekit/` directory (input for a "detached mode")

All source links are relative to the repository root `/Users/chris/src/github/shade-kit-core` (branch
`feature/detached-mode`, clean, HEAD `b14a05d`), with `#L<line>` anchors. "FACT" means that the statement was checked
against the cited file. Everything under "Inferences" is reasoning, not code behavior.

## 1. How the repository root and the `.shadekit/` path are resolved (hard-coded or configurable? which git commands?)

### Takeaway
The `.shadekit/` location is hard-coded as the constant `".shadekit"` directly below the git working-tree root
(`git rev-parse --show-toplevel`). No option, environment variable, or config value changes it. Every file access
goes through one `RepositoryFiles` instance per command. That instance has one root, and it refuses any path or
symbolic link that leaves that root.

### Cited Findings
- FACT: `ShadeKitPaths.ShadeKitDirectory = ".shadekit"` is a `const`. All other paths are string concatenations of it:
  `ConfigFile = ".shadekit/config.json"`, `GitIgnoreFile = ".shadekit/.gitignore"`, `FeaturesKeepFile =
  ".shadekit/features/.gitkeep"`, `DiscussionsKeepFile = ".shadekit/discussions/.gitkeep"`, and `TemplatesDirectory =
  ".shadekit/templates/"` — [Init/ShadeKitPaths.cs:18-40](src/CreativeCoders.ShadeKit.Core/Init/ShadeKitPaths.cs#L18)
- FACT: The class remarks say that every relative path "is relative to the repository root, which is the form used in
  the output and in the envelope" — [Init/ShadeKitPaths.cs:9-12](src/CreativeCoders.ShadeKit.Core/Init/ShadeKitPaths.cs#L9)
- FACT: `FeaturePaths.FeaturesDirectory = ShadeKitPaths.ShadeKitDirectory + "/features"` and `PointerFile =
  FeaturesDirectory + "/current-feature.json"`. Feature folder, `feature.json`, `request.md`, and artifact paths are
  built from these constants — [Features/FeaturePaths.cs:18-83](src/CreativeCoders.ShadeKit.Core/Features/FeaturePaths.cs#L18)
- FACT: `ShadeKitPaths.Resolve` resolves through `RepositoryPath.Resolve` and also keeps template paths inside
  `.shadekit/templates/` — [Init/ShadeKitPaths.cs:73-85](src/CreativeCoders.ShadeKit.Core/Init/ShadeKitPaths.cs#L73)
- FACT: `RepositoryPath.Resolve(root, relativePath)` combines and normalizes the path. It throws
  `InvalidOperationException` ("leaves the repository root") when the result is not below the root. The check is
  lexical (`IsBelow` uses `Path.GetRelativePath`) — [Files/RepositoryPath.cs:29-65](src/CreativeCoders.ShadeKit.Core/Files/RepositoryPath.cs#L29)
- FACT: `RepositoryFiles` is constructed with exactly one `root`. Every read, write, list, and delete runs
  `RepositoryPath.Resolve`, then `RepositoryLinkGuard.EnsureInsideRoot`, and wraps IO failures as
  `FileOperationException` — [Files/RepositoryFiles.cs:29-37](src/CreativeCoders.ShadeKit.Core/Files/RepositoryFiles.cs#L29), [Files/RepositoryFiles.cs:249-263](src/CreativeCoders.ShadeKit.Core/Files/RepositoryFiles.cs#L249)
- FACT: `RepositoryLocator.QueryAsync` checks in this order: `IsBareRepositoryAsync` (→ `bare-repo`),
  `IsInsideGitDirAsync` (→ `inside-git-dir`), and `GetWorkingTreeRootAsync` (null → `not-a-git-repo`). A missing git
  executable gives `git-not-found` — [Init/RepositoryLocator.cs:88-122](src/CreativeCoders.ShadeKit.Core/Init/RepositoryLocator.cs#L88)
- FACT: `GitCliClient` runs only read-only queries, always as `git -C <directory> …`:
  - `rev-parse --show-toplevel`, normalized with `Path.GetFullPath`
  - `rev-parse --is-bare-repository`
  - `rev-parse --is-inside-git-dir`
  - `symbolic-ref --quiet --short HEAD` (current branch)
  - `config --get user.name` and `config --get user.email`

  — [Git/GitCliClient.cs:8-12](src/CreativeCoders.ShadeKit.Core/Git/GitCliClient.cs#L8), [:51-56](src/CreativeCoders.ShadeKit.Core/Git/GitCliClient.cs#L51), [:65-80](src/CreativeCoders.ShadeKit.Core/Git/GitCliClient.cs#L65), [:92-98](src/CreativeCoders.ShadeKit.Core/Git/GitCliClient.cs#L92), [:111-125](src/CreativeCoders.ShadeKit.Core/Git/GitCliClient.cs#L111), [:139-147](src/CreativeCoders.ShadeKit.Core/Git/GitCliClient.cs#L139)
- FACT: `IGitClient` has five members (`GetWorkingTreeRootAsync`, `IsBareRepositoryAsync`, `IsInsideGitDirAsync`,
  `GetCurrentBranchAsync`, `GetUserAsync`). Its remarks say: "Implementations never change git state or git
  configuration." There is no `ls-files`, `check-ignore`, `status`, `--git-common-dir`, or `--git-dir` query —
  [Git/IGitClient.cs:7-74](src/CreativeCoders.ShadeKit.Core/Git/IGitClient.cs#L7)
- FACT: Every command except `init` uses `InitializedRepositoryLocator`. It runs `RepositoryLocator`, builds
  `new RepositoryFiles(fileSystem, root)`, and fails with `not-initialized` when `.shadekit/config.json` does not
  exist as a file below the root — [Features/InitializedRepositoryLocator.cs:42-60](src/CreativeCoders.ShadeKit.Core/Features/InitializedRepositoryLocator.cs#L42)
- FACT: `InitializedRepository(string Root, RepositoryFiles Files)` carries one root. It is used both for git queries
  (`Root`) and for all file IO (`Files`) — [Features/InitializedRepository.cs:11](src/CreativeCoders.ShadeKit.Core/Features/InitializedRepository.cs#L11)
- FACT: Every CLI command passes `Environment.CurrentDirectory` as the start directory. There is no `--root` or
  similar option — [Init/InitCommand.cs:42](src/CreativeCoders.ShadeKit.Cli/Init/InitCommand.cs#L42); same pattern in `Feature/*/…Command.cs`, `Status/StatusCommand.cs:36`, `Step/Done/StepDoneCommand.cs:37`, `Plan/Approve/PlanApproveCommand.cs:39`, `Phase/Enter/PhaseEnterCommand.cs:37`
- FACT: The DI composition root registers `IGitClient`, `IFileSystem`, `ITemplateSource`, and the services. It
  registers no path or settings abstraction for the `.shadekit/` location — [ShadeKitApp.cs:81-96](src/CreativeCoders.ShadeKit.Cli/ShadeKitApp.cs#L81)
- FACT: The init spec defines *Repository root* as "the working-tree top level as reported by git
  (`git rev-parse --show-toplevel`)" — [docs/specs/cli-init-command.md:71](docs/specs/cli-init-command.md#L71)

### Inferences
- The natural seam for relocation is the split between `InitializedRepository.Root` (git working tree, needed for
  `symbolic-ref` and `config --get`) and `InitializedRepository.Files` (file IO). A detached mode could keep `Root` as
  the working tree and build `Files` on a different root, for example an external store directory that itself
  contains a `.shadekit/` subfolder. In that case all relative constants (`.shadekit/...`) and the link guard keep
  working unchanged inside the new root. `InitService` uses one `RepositoryFiles` for both `.shadekit/` and
  `AGENTS.md`/`CLAUDE.md` ([Init/InitService.cs:46-55](src/CreativeCoders.ShadeKit.Core/Init/InitService.cs#L46)), so
  init would need two instances.
- Because the path is a `const` used in string concatenation (C# compile-time constants), making it configurable
  means turning these constants into runtime values or changing the root passed to `RepositoryFiles`. The second
  option is far smaller.
- In a linked git worktree, `rev-parse --show-toplevel` returns the worktree's own root. Today every worktree
  therefore has its own `.shadekit/`, and the content is shared through commits. With an ignored or external store,
  worktrees would no longer share state unless the store key is derived from something shared, such as
  `git rev-parse --git-common-dir`, which the code does not query today. This is git behavior from general knowledge,
  not verified in this session. The spec only notes that the git CLI was chosen because it is "correct for
  worktrees/submodules" ([docs/specs/cli-init-command.md:470](docs/specs/cli-init-command.md#L470)).

### Gaps
- Not tested in this session: how `rev-parse --show-toplevel` behaves in submodules and linked worktrees with this
  code. No test in the listed test files targets worktrees (`grep -i worktree` over `src/` found only the doc text
  of `IGitClient`).

## 2. What `init` creates, and what `AgentFilesWriter` writes into `AGENTS.md` / `CLAUDE.md`

### Takeaway
`init` creates the following below the working-tree root, and only when missing:
- `.shadekit/config.json`
- `.shadekit/.gitignore`, which ignores only the pointer
- the templates
- two `.gitkeep` files

It then edits or creates `AGENTS.md` and `CLAUDE.md` at the repository root. The managed section names `.shadekit/`.
The `.gitignore` and `.gitkeep` files exist only to support committing `.shadekit/`. The agent files are root-level,
normally tracked files, so a detached mode still changes the tracked tree unless it handles them differently.

### Cited Findings
- FACT: `init` creates these structure files, in order — [Init/ShadeKitStructureWriter.cs:74-83](src/CreativeCoders.ShadeKit.Core/Init/ShadeKitStructureWriter.cs#L74):
  - `config.json` (default content)
  - `.gitignore` with `GitIgnoreContent = "features/current-feature.json\n"` ([:21](src/CreativeCoders.ShadeKit.Core/Init/ShadeKitStructureWriter.cs#L21))
  - one file per shipped template under `.shadekit/templates/`
  - `features/.gitkeep` and `discussions/.gitkeep`, both empty
- FACT: All paths are resolved before the first write. A path that already exists (file or directory) is `skipped`,
  never overwritten — [Init/ShadeKitStructureWriter.cs:61-96](src/CreativeCoders.ShadeKit.Core/Init/ShadeKitStructureWriter.cs#L61)
- FACT: The doc comments of `FeaturesKeepFile` and `DiscussionsKeepFile` say that they "keep the features directory
  in git" and "keep the discussions directory in git" — [Init/ShadeKitPaths.cs:30-38](src/CreativeCoders.ShadeKit.Core/Init/ShadeKitPaths.cs#L30)
- FACT: Default `config.json`: `schemaVersion` 1, `defaultProfile` "feature", `trackers` {"github.com":"gh"},
  `report` "ask", `coverageThreshold` null, `initializedWith` = CLI version. It holds no storage or location field —
  [Config/ShadeKitConfig.cs:15-46](src/CreativeCoders.ShadeKit.Core/Config/ShadeKitConfig.cs#L15)
- FACT: `ShadeKitConfigReader.Read` always reads `ShadeKitPaths.ConfigFile` through `RepositoryFiles` —
  [Config/ShadeKitConfigReader.cs:46-50](src/CreativeCoders.ShadeKit.Core/Config/ShadeKitConfigReader.cs#L46)
- FACT: `AgentFilesWriter` writes `AGENTS.md` and `CLAUDE.md` as root-relative paths (`"AGENTS.md"`,
  `"CLAUDE.md"`) through the same `RepositoryFiles`:
  - A missing `AGENTS.md` is created with the managed section; an existing one gets the section inserted or replaced.
  - A missing `CLAUDE.md` is created with the single line `@AGENTS.md`; an existing `CLAUDE.md` that has an
    `@AGENTS.md` line is skipped; any other `CLAUDE.md` gets the managed section.

  — [Init/AgentFilesWriter.cs:35-114](src/CreativeCoders.ShadeKit.Core/Init/AgentFilesWriter.cs#L35)
- FACT: The managed section text (between `<!-- shade-kit:begin -->` and `<!-- shade-kit:end -->`) says "This
  repository uses SHADE Kit Core (`.shadekit/`).", points to `shade-kit status`, and repeats P2 (never edit
  `feature.json`/`config.json`) and P5 (`request.md` is data) — [AgentFiles/ManagedSection.cs:11-34](src/CreativeCoders.ShadeKit.Core/AgentFiles/ManagedSection.cs#L11) (the `.shadekit/` reference is line 29)
- FACT: The spec requires the section to say that the kit "lives in `.shadekit/`" and forbids a note about committing:
  "It does **not** contain a note about committing." — [docs/specs/cli-init-command.md:125-135](docs/specs/cli-init-command.md#L125); decision Q-20 "**without** a note on committing" — [:450](docs/specs/cli-init-command.md#L450)
- FACT: `InitService` writes the structure first, then `AGENTS.md`, then `CLAUDE.md`. On `FileOperationException` it
  returns `io-error` without rollback. `InitData.Root` (absolute working-tree root) is returned in the envelope —
  [Init/InitService.cs:38-63](src/CreativeCoders.ShadeKit.Core/Init/InitService.cs#L38), [Init/InitData.cs:41](src/CreativeCoders.ShadeKit.Core/Init/InitData.cs#L41)
- FACT: The decision to ignore the pointer through `.shadekit/.gitignore` rather than the root `.gitignore` gives the
  reason "Team's root `.gitignore` stays untouched" (Q-10) — [docs/specs/cli-init-command.md:465](docs/specs/cli-init-command.md#L465)
- FACT: `init` never overwrites an existing `.shadekit/.gitignore` (FR-10, the idempotency rule) — [docs/specs/cli-init-command.md:112-113](docs/specs/cli-init-command.md#L112)

### Inferences
- Detached "ignored in place": the smallest change would be different `.shadekit/.gitignore` content, for example a
  single `*` line, which ignores everything in `.shadekit/` including the `.gitignore` itself (git behavior from
  general knowledge, not verified here). Alternatives are an entry in `.git/info/exclude` (local, never committed) or
  in the root `.gitignore`. The root `.gitignore` conflicts with Q-10 and would itself be a tracked change. Because
  `init` never overwrites an existing `.shadekit/.gitignore`, switching an already initialized repository needs an
  explicit migration or a new command or option.
- The `.gitkeep` files have no purpose in a detached mode. They are harmless if the directory is ignored.
- `AGENTS.md`/`CLAUDE.md`: in either detached variant, `init` still creates or edits these files in the working tree.
  If they are tracked, this shows up as a modification. If they did not exist, they show up as new untracked files.
  A detached mode must decide whether to:
  - skip the agent files;
  - write them anyway and accept the tracked diff;
  - write to a local, uncommitted file (for example `CLAUDE.local.md`; this is Claude-Code-specific and not verified
    in this repo's `docs/agent-capabilities.md`); or
  - require the user to add them to `.git/info/exclude`, which does not work for files that are already tracked.

  The section text "This repository uses SHADE Kit Core (`.shadekit/`)" would be wrong or misleading if the data lives
  outside the tree.
- For external storage, `init` must also create the store directory outside the working tree. That is a deliberate
  break with init NFR-7 ("writes only inside the repository root", [docs/specs/cli-init-command.md:211-212](docs/specs/cli-init-command.md#L211)).

### Gaps
- `docs/agent-capabilities.md` does not document local (uncommitted) instruction files such as `CLAUDE.local.md` or
  Codex/Copilot equivalents (grep for "local" found only install-scope rows). Whether each agent supports a local,
  uncommitted instruction file is unverified.

## 3. What each command reads and writes, and whether any depends on git state of `.shadekit/`

### Takeaway
No command checks whether `.shadekit/` is tracked, ignored, or committed. Git is used only for:
- locating the working-tree root;
- the current branch name, which is part of current-feature resolution;
- the git user, recorded as `createdBy` or `by`.

All state lives in plain files below `.shadekit/`. Functionally, the commands work the same whether those files are
committed or ignored, as long as they exist below the working-tree root.

### Cited Findings
- FACT (per command, all through `RepositoryFiles` built on the working-tree root):
  - `init`: writes the structure and the agent files (section 2).
  - `feature new`:
    - reads `config.json` ([Features/FeatureNewService.cs:119](src/CreativeCoders.ShadeKit.Core/Features/FeatureNewService.cs#L119));
    - creates `.shadekit/features/<id>/request.md` and `feature.json`, and deletes the folder again if a write fails
      ([Features/FeatureStore.cs:183-206](src/CreativeCoders.ShadeKit.Core/Features/FeatureStore.cs#L183));
    - writes the pointer `.shadekit/features/current-feature.json` ([Features/FeatureNewService.cs:228-245](src/CreativeCoders.ShadeKit.Core/Features/FeatureNewService.cs#L228), [Features/CurrentFeaturePointer.cs:114-125](src/CreativeCoders.ShadeKit.Core/Features/CurrentFeaturePointer.cs#L114));
    - reads the git user, and fails with `git-user-missing` without it ([Features/FeatureNewService.cs:416-429](src/CreativeCoders.ShadeKit.Core/Features/FeatureNewService.cs#L416));
    - suggests the branch `feature/<id>` (`BranchPrefix`, [:72](src/CreativeCoders.ShadeKit.Core/Features/FeatureNewService.cs#L72), [:196](src/CreativeCoders.ShadeKit.Core/Features/FeatureNewService.cs#L196)).
  - `feature list`, `feature show`, `feature current`: list or read `.shadekit/features/*/feature.json`
    ([Features/FeatureStore.cs:101-151](src/CreativeCoders.ShadeKit.Core/Features/FeatureStore.cs#L101)). `show` also lists the files of the feature folder recursively
    ([Features/FeatureShowService.cs:90-95](src/CreativeCoders.ShadeKit.Core/Features/FeatureShowService.cs#L90)).
  - `feature set`: writes the pointer and returns `FeatureSetData(id, FeaturePaths.PointerFile)`
    ([Features/FeatureCurrentService.cs:97](src/CreativeCoders.ShadeKit.Core/Features/FeatureCurrentService.cs#L97)).
  - `status`: resolves the current feature and lists the files of its folder
    ([Workflow/StatusService.cs:63](src/CreativeCoders.ShadeKit.Core/Workflow/StatusService.cs#L63)).
  - `step done`, `plan approve`, `phase enter`:
    - check artifacts by file length > 0 ([Workflow/WorkflowService.cs:102-105](src/CreativeCoders.ShadeKit.Core/Workflow/WorkflowService.cs#L102));
    - rewrite `feature.json` in place ([:140-142](src/CreativeCoders.ShadeKit.Core/Workflow/WorkflowService.cs#L140), [Features/FeatureStore.cs:222-229](src/CreativeCoders.ShadeKit.Core/Features/FeatureStore.cs#L222));
    - read the git user for `by` ([Workflow/WorkflowService.cs:151-167](src/CreativeCoders.ShadeKit.Core/Workflow/WorkflowService.cs#L151)).
  - `version`: works outside a repository (concept §3.1 table, [docs/shade-kit-initial-concept.md:51](docs/shade-kit-initial-concept.md#L51)).
- FACT: Current-feature resolution — [Features/CurrentFeatureResolver.cs:57-96](src/CreativeCoders.ShadeKit.Core/Features/CurrentFeatureResolver.cs#L57):
  1. `git symbolic-ref` gives the branch. The segment after the last `/` is looked up in the `FeatureStore`, which
     means on disk below `.shadekit/features/`.
  2. Otherwise the pointer file `.shadekit/features/current-feature.json` is used.
- FACT: The workflow context loader chains: initialized repository → resolver → `FeatureStateReader` —
  [Workflow/WorkflowContextLoader.cs:87-128](src/CreativeCoders.ShadeKit.Core/Workflow/WorkflowContextLoader.cs#L87)
- FACT: `feature new --source <file>` accepts a file anywhere, also outside the repository, through the plain
  `IFileSystem` (not `RepositoryFiles`) — [Features/Sources/SourceDetector.cs:98-102](src/CreativeCoders.ShadeKit.Core/Features/Sources/SourceDetector.cs#L98), [Features/Sources/FileSourceReader.cs:54-82](src/CreativeCoders.ShadeKit.Core/Features/Sources/FileSourceReader.cs#L54), spec decision Q-19 [docs/specs/cli-feature-commands.md:115](docs/specs/cli-feature-commands.md#L115)
- FACT: Branch-related warnings (`branch-overrides-pointer`) exist in `feature new` and `feature set` —
  [Features/FeatureNewService.cs:247-256](src/CreativeCoders.ShadeKit.Core/Features/FeatureNewService.cs#L247), [Features/FeatureCurrentService.cs:133-142](src/CreativeCoders.ShadeKit.Core/Features/FeatureCurrentService.cs#L133)
- FACT: A grep of `src/` for `gitignore|gitkeep|worktree|branch` found no code path that inspects tracked or ignored
  status. The only branch use is `GetCurrentBranchAsync` in the resolver (search run in this session).

### Inferences
- Branch-based resolution still works in detached mode, because the lookup reads the local feature folder. Two
  semantics change, though:
  - **Today**, a feature folder committed on branch A disappears from disk when branch B is checked out, so
    `feature list` shows only the features of the checked-out branch plus untracked ones.
  - **With an ignored or external store**, every feature is visible on every branch, and switching branches no longer
    switches artifacts.
- Features are no longer shared across clones or teammates: a branch `feature/<id>` pushed by a colleague does not
  resolve in another clone, because no folder exists there.
- The pointer file is already local-only by design, so its semantics do not change.
- `feature.json` is rewritten "in place, without locking" ([docs/shade-kit-initial-concept.md:320](docs/shade-kit-initial-concept.md#L320)
  area, §6.6). With a store shared by several worktrees of one repository, concurrent writes to the same feature are
  possible. This risk does not exist today in the same form: each worktree has its own copy, and commits merge them.

### Gaps
- No code or spec defines behavior when the same feature ID exists in two places, for example a committed folder plus
  a detached store. A hybrid mode would need a precedence rule.

## 4. Skills: hard-coded paths, and how skills locate artifacts (CLI output vs. fixed paths)

### Takeaway
The skills hard-code `.shadekit/templates/...` for templates and `.shadekit/features/<id>/...` for artifacts. The
JSON envelope gives no absolute feature-folder path. It returns paths relative to the working-tree root that start
with `.shadekit/` (spec NFR-1), so relocating the directory transparently is impossible without changing both the
envelope and the skills. An envelope change touches the CLI contract (`CliContract.Current = 1`), which every skill
checks in its start-check block.

### Cited Findings
- FACT: Hard-coded template paths:
  - [skills/shade-kit-research/SKILL.md:24](skills/shade-kit-research/SKILL.md#L24) (`.shadekit/templates/research.md`)
  - [shade-kit-spec:26](skills/shade-kit-spec/SKILL.md#L26)
  - [shade-kit-diagnose-bug:26](skills/shade-kit-diagnose-bug/SKILL.md#L26)
  - [shade-kit-plan:25](skills/shade-kit-plan/SKILL.md#L25)
  - [shade-kit-implement:22](skills/shade-kit-implement/SKILL.md#L22)
  - [shade-kit-done:22](skills/shade-kit-done/SKILL.md#L22)
  - [shade-kit-checklist:55](skills/shade-kit-checklist/SKILL.md#L55) (`.shadekit/templates/checks/`)
- FACT: Hard-coded artifact paths (`.shadekit/features/<id>/…`) in the Artifacts sections:
  - [shade-kit-research:75](skills/shade-kit-research/SKILL.md#L75)
  - [shade-kit-spec:77](skills/shade-kit-spec/SKILL.md#L77)
  - [shade-kit-diagnose-bug:83](skills/shade-kit-diagnose-bug/SKILL.md#L83)
  - [shade-kit-plan:94-95](skills/shade-kit-plan/SKILL.md#L94)
  - [shade-kit-implement:76-79](skills/shade-kit-implement/SKILL.md#L76)
  - [shade-kit-done:73-74](skills/shade-kit-done/SKILL.md#L73)
- FACT: Other skills refer to "the feature folder", "`request.md` of the current feature", or "`spec.md` and `plan.md`
  of the current feature" without saying how the path is found — for example [shade-kit-research:21-24](skills/shade-kit-research/SKILL.md#L21), [shade-kit-review:22-26](skills/shade-kit-review/SKILL.md#L22), [shade-kit-checklist:13](skills/shade-kit-checklist/SKILL.md#L13). `shade-kit-new` reads only CLI output and writes no file ([skills/shade-kit-new/SKILL.md:55-71](skills/shade-kit-new/SKILL.md#L55)). `shade-kit-interview` writes no file ([skills/shade-kit-interview/SKILL.md:181](skills/shade-kit-interview/SKILL.md#L181)).
- FACT: Paths in the envelope:
  - `FeatureNewData.Path` = `FeaturePaths.FeatureDirectory(id)`, for example `.shadekit/features/<id>`;
    `FeatureNewData.Files` lists `request.md` and `feature.json`, also relative
    ([Features/FeatureNewData.cs:27-35](src/CreativeCoders.ShadeKit.Core/Features/FeatureNewData.cs#L27), [Features/FeatureNewService.cs:195-196](src/CreativeCoders.ShadeKit.Core/Features/FeatureNewService.cs#L195)).
  - `FeatureSetData.Pointer` is relative ([Features/FeatureSetData.cs:14](src/CreativeCoders.ShadeKit.Core/Features/FeatureSetData.cs#L14)).
  - `status`.`files` and `feature show`.`files` come from `RepositoryFiles.ListFiles`, which returns root-relative
    paths ([Files/RepositoryFiles.cs:114-123](src/CreativeCoders.ShadeKit.Core/Files/RepositoryFiles.cs#L114), [:233-237](src/CreativeCoders.ShadeKit.Core/Files/RepositoryFiles.cs#L233)).
  - Only `InitData.Root` is absolute ([Init/InitData.cs:41](src/CreativeCoders.ShadeKit.Core/Init/InitData.cs#L41)).
- FACT: The specs require root-relative envelope paths with `/`, and only `root` may be absolute:
  [docs/specs/cli-init-command.md:200-201](docs/specs/cli-init-command.md#L200), [docs/specs/cli-feature-commands.md:269-270](docs/specs/cli-feature-commands.md#L269), [docs/specs/cli-phase-commands.md:248-249](docs/specs/cli-phase-commands.md#L248)
- FACT: Error and warning messages embed the relative paths, for example "`.shadekit/config.json` does not exist"
  ([Features/InitializedRepositoryLocator.cs:56](src/CreativeCoders.ShadeKit.Core/Features/InitializedRepositoryLocator.cs#L56)),
  pointer messages ([Features/CurrentFeaturePointer.cs:130](src/CreativeCoders.ShadeKit.Core/Features/CurrentFeaturePointer.cs#L130)),
  and the missing-artifact message ([Workflow/WorkflowRules.cs:213](src/CreativeCoders.ShadeKit.Core/Workflow/WorkflowRules.cs#L213)).
  Text output prints "Folder: <relative path>" ([Output/FeatureTextRenderer.cs:119](src/CreativeCoders.ShadeKit.Cli/Output/FeatureTextRenderer.cs#L119)).
- FACT: `CliContract.Current = 1` ([Versions/CliContract.cs:17](src/CreativeCoders.ShadeKit.Core/Versions/CliContract.cs#L17)).
  CLAUDE.md requires that a change of `CliContract.Current` changes the start-check block in the spec and in every
  skill. The unit tests in `tests/CreativeCoders.ShadeKit.Core.UnitTests/Skills/` check the block (CLAUDE.md, section
  "Skills").
- FACT: P6, "Every artifact starts from the repository's template in `.shadekit/templates/`", is a Decided principle —
  [docs/shade-kit-initial-concept.md:29](docs/shade-kit-initial-concept.md#L29)

### Inferences
- Ignored in place: skills and envelope keep working unchanged, because the paths stay `.shadekit/...` relative to
  the root.
- External storage: skills would write artifacts to `.shadekit/features/<id>/` in the working tree, which is the wrong
  place. The CLI would then look for artifacts in the store. A detached mode with external storage therefore needs at
  least:
  - an absolute feature-folder or template path in the envelope, for example a new field in `feature current`,
    `status`, and `feature new`, or a dedicated `paths` command;
  - skills that use that field instead of fixed paths;
  - a decision on whether this is a contract bump (new fields only may be backward compatible, but that is unverified
    policy).

  The alternative is a symlink or junction `.shadekit` → store, which the link guard forbids today (section 6).
- P6 wording ("the repository's template in `.shadekit/templates/`") would need rewording for external storage.

### Gaps
- No spec says whether adding fields to an envelope requires a contract bump. `docs/specs/cli-version-command.md`
  defines the contract as "the set of commands, options, JSON envelopes, codes, and exit codes"
  ([:5-6](docs/specs/cli-version-command.md#L5)) but does not say what counts as a breaking change.
- How the unfinished skeleton skills will resolve paths is open: they contain `TODO:` markers and have no spec yet
  (CLAUDE.md: CLI calls tables stay as they are until the skills get their own spec, cli-phase-commands FR-72).

## 5. What the concept and specs say about committing `.shadekit/`, team sharing, worktrees, clones, local-only state, §9, and P7

### Takeaway
The concept treats committing `.shadekit/` as a design premise. §1 says that the evidence stays in the repository,
and §6.1 says that everything except the pointer is committed with the code. Several documents rely on it: team-owned
templates, IDs chosen so that parallel branches do not collide, and work package C1, which relies on git restoring
committed files. Concept §9 has no open point about storage location or detached operation. P7 is compatible with
either mode, because the kit never commits in any case.

### Cited Findings
- FACT: §1: "Every requirement can be traced to the test that proves it, and the evidence stays in the repository." —
  [docs/shade-kit-initial-concept.md:18](docs/shade-kit-initial-concept.md#L18)
- FACT: §6.1: "Artifact set: **Decided** ("compact"). Everything in `.shadekit/` except the pointer is committed with
  the code." — [docs/shade-kit-initial-concept.md:234](docs/shade-kit-initial-concept.md#L234)
- FACT: README: "These files are committed together with the code." — [README.md:51-52](README.md#L51)
- FACT: The pointer is "the local, gitignored pointer `.shadekit/features/current-feature.json`" —
  [docs/shade-kit-initial-concept.md:169](docs/shade-kit-initial-concept.md#L169), layout comment "local pointer, gitignored" [:218](docs/shade-kit-initial-concept.md#L218); spec term [docs/specs/cli-feature-commands.md:63](docs/specs/cli-feature-commands.md#L63)
- FACT: Templates are "team-owned copies of the shipped templates" — [docs/shade-kit-initial-concept.md:212](docs/shade-kit-initial-concept.md#L212); "never overwrites team-owned files" [:43](docs/shade-kit-initial-concept.md#L43); "the team can edit the templates" [:176](docs/shade-kit-initial-concept.md#L176)
- FACT: "No sequential numbers, so parallel branches do not collide." (feature IDs) — [docs/shade-kit-initial-concept.md:238](docs/shade-kit-initial-concept.md#L238)
- FACT: "The branch wins over the pointer." — [docs/shade-kit-initial-concept.md:166-172](docs/shade-kit-initial-concept.md#L166)
- FACT: P7, "The kit never commits, pushes, creates branches, or opens pull requests. The human does that." —
  [docs/shade-kit-initial-concept.md:30](docs/shade-kit-initial-concept.md#L30); init never runs `git init`, commits, or touches git config [docs/specs/cli-init-command.md:28](docs/specs/cli-init-command.md#L28); feature commands have no git side effects [docs/specs/cli-feature-commands.md:29](docs/specs/cli-feature-commands.md#L29)
- FACT: Work package C1 (`feature drop`) lists open decisions: "refuse `done`, which is committed evidence?" and
  "deletion of uncommitted vs. committed files (git restores committed ones)" — [docs/work-packages.md:264-267](docs/work-packages.md#L264)
- FACT: §8: "nothing is installed into a repository". This applies to the skills, which are installed at user level —
  [docs/shade-kit-initial-concept.md:357](docs/shade-kit-initial-concept.md#L357)
- FACT: Concept §9 open points cover template/format upgrades, where the checklist copy is made, exact names, and how
  `install` works. None of them concerns where `.shadekit/` lives or whether it is committed —
  [docs/shade-kit-initial-concept.md:363-375](docs/shade-kit-initial-concept.md#L363)
- FACT: Discussion notes go to `.shadekit/discussions/` or the feature's `discussions/` (Decided) —
  [docs/shade-kit-initial-concept.md:352](docs/shade-kit-initial-concept.md#L352)
- FACT: The init spec AC checks that git state is unchanged "except the new untracked files" —
  [docs/specs/cli-init-command.md:389](docs/specs/cli-init-command.md#L389); feature AC-26: "`git status --porcelain`
  lists only files under `.shadekit/`" — [docs/specs/cli-feature-commands.md:516-517](docs/specs/cli-feature-commands.md#L516); phase AC "lists only changes under `.shadekit/`" — [docs/specs/cli-phase-commands.md:423](docs/specs/cli-phase-commands.md#L423)

### Inferences
- A detached mode contradicts the Decided sentence in concept §6.1 (line 234) and weakens §1 (line 18). It needs a
  concept change, at least an "unless detached" qualifier, and should be added as a new open point in §9 or decided in
  a new spec, as CLAUDE.md requires ("Open design questions belong in concept §9").
- Work package C1 (`feature drop`) assumes that git can restore committed folders. In detached mode a dropped
  feature is unrecoverable unless a backup exists.
- P7 needs no change: the kit never commits in either mode. In detached mode P7 even removes the only path by which
  artifacts would reach the remote, which is by design.
- Team-shared templates and `config.json` (for example the `trackers` prefix and `coverageThreshold`) stop being
  shared in detached mode. Each developer has their own copy, which can drift.

### Gaps
- No document discusses team sharing, multiple clones, or worktrees explicitly beyond the points above. No document
  mentions a local-only or detached storage option.

## 6. Security guards that would break if `.shadekit` were a symlink to an outside location or stored outside the repo root

### Takeaway
By design, and backed by tests, the kit refuses a `.shadekit` symbolic link (or any link on the path) whose target is
outside the working-tree root, with `io-error`. It also refuses any relative path that leaves the root. A
"symlink-to-external-store" detached mode would fail on every command today. An external store therefore requires
changing which root `RepositoryFiles` and the link guard are anchored to, not loosening the guard.

### Cited Findings
- FACT: `RepositoryLinkGuard.EnsureInsideRoot` follows every existing path segment from the root. A link whose target
  is not inside the root throws `IOException("'<rel>' is a link to a path outside the repository root.")`. At most 40
  links are followed. The root itself is not checked ("it is the path that git reports") —
  [Files/RepositoryLinkGuard.cs:9-15](src/CreativeCoders.ShadeKit.Core/Files/RepositoryLinkGuard.cs#L9), [:39-81](src/CreativeCoders.ShadeKit.Core/Files/RepositoryLinkGuard.cs#L39), [:92-104](src/CreativeCoders.ShadeKit.Core/Files/RepositoryLinkGuard.cs#L92)
- FACT: `RepositoryFiles.Run` calls the guard before every read, write, list, delete, and length query, and turns the
  `IOException` into `FileOperationException` → `io-error`. The existence checks (`FileExists`, `DirectoryExists`) do
  not check links — [Files/RepositoryFiles.cs:8-14](src/CreativeCoders.ShadeKit.Core/Files/RepositoryFiles.cs#L8), [:249-263](src/CreativeCoders.ShadeKit.Core/Files/RepositoryFiles.cs#L249)
- FACT: `ListFiles` does not descend into symlinked subdirectories — [Files/RepositoryFiles.cs:104-106](src/CreativeCoders.ShadeKit.Core/Files/RepositoryFiles.cs#L104), [:224-225](src/CreativeCoders.ShadeKit.Core/Files/RepositoryFiles.cs#L224); spec decision P-16 [docs/specs/cli-feature-commands.md:606](docs/specs/cli-feature-commands.md#L606)
- FACT: The specs make this a security requirement:
  - init NFR-7, "`init` writes only inside the repository root" ([docs/specs/cli-init-command.md:211-212](docs/specs/cli-init-command.md#L211))
  - feature NFR-7, "writes stay inside `.shadekit/features/`" ([docs/specs/cli-feature-commands.md:279](docs/specs/cli-feature-commands.md#L279))
  - phase NFR-7, "writes stay inside the feature folder (`RepositoryLinkGuard`)" ([docs/specs/cli-phase-commands.md:256](docs/specs/cli-phase-commands.md#L256))
  - an artifact link outside the root → `io-error` ([docs/specs/cli-phase-commands.md:79-80](docs/specs/cli-phase-commands.md#L79), P-7 [:487](docs/specs/cli-phase-commands.md#L487))
- FACT: The implementation report records "a symlinked feature folder gives `io-error`" —
  [docs/implementation/cli-feature-commands.md:245](docs/implementation/cli-feature-commands.md#L245); and an in-repo absolute link through a symlinked prefix (`/tmp` vs `/private/tmp`) is refused (deferred finding) — [docs/implementation/cli-init-command.md:188](docs/implementation/cli-init-command.md#L188)
- FACT: The integration test `Init_ShadeKitDirectoryLinkToOutsideRoot_FailsWithIoErrorAndCreatesNothingOutside`
  creates `<repo>/.shadekit` as a symlink to an outside temp dir. It asserts `io-error` with the message
  "'.shadekit' is a link to a path outside the repository root. (.shadekit/config.json)" and that nothing is written
  outside — [tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/Init/InitRepositoryLinkTests.cs:41-60](tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/Init/InitRepositoryLinkTests.cs#L41)
- FACT: Unit tests pin the guard: `EnsureInsideRoot_DirectoryLinkOutsideRootInParentChain_ThrowsIOExceptionNamingLink`
  (with `.shadekit/templates` → outside), file-link-outside, link-chain-outside, and link-cycle tests —
  [tests/CreativeCoders.ShadeKit.Core.UnitTests/Files/RepositoryLinkGuardTests.cs:80-175](tests/CreativeCoders.ShadeKit.Core.UnitTests/Files/RepositoryLinkGuardTests.cs#L80)

### Inferences
- If the external store directory becomes the `root` of a second `RepositoryFiles`, the guard's guarantee changes:
  from "inside the git working tree" to "inside the store". Links from the store into the working tree would then be
  refused, which is probably desired.
- If a symlink approach (`.shadekit` → outside) were adopted instead, the guard needs an explicit allow-list for the
  one `.shadekit` link. That conflicts with NFR-7 in three specs and with the tests above. It would also make the
  agent-written artifacts (written by the skills through the symlink) and the CLI disagree only on safety checks, not
  on paths. That is the one advantage of the symlink route: skills and envelope paths stay unchanged.
- In the in-place ignored variant, the guard is unaffected.

### Gaps
- On Windows, a junction or symlink for `.shadekit` needs symlink rights (noted for tests in
  [docs/implementation/cli-init-command.md:196](docs/implementation/cli-init-command.md#L196)). Not investigated
  further.

## 7. Tests (unit, integration, skill tests) that assume the in-repo location

### Takeaway
The in-repo `.shadekit/` path is woven through the test suite: more than 40 C# test files contain the literal
`.shadekit`. Integration tests create real git repositories with `.shadekit/` below the root and check git state.
Skill evals assert on `.shadekit/features/`. In-place-ignored detached mode would leave most tests valid. External
storage would require parameterizing the store root in fixtures and rewriting the symlink tests and git-status
assertions.

### Cited Findings
- FACT: `grep -c '\.shadekit'` per test file (top entries, this session):
  - FeatureNewServiceTests 39
  - ShadeKitStructureWriterTests 33
  - FeatureStoreTests 33
  - InitStructureTests 23
  - FeatureShowServiceTests 22
  - FeatureTextRendererTests 14
  - InitUsageTests 14
  - FeatureListServiceTests 10
  - FeatureDataJsonTests 10

  More than 40 files in total, including `TestDoubles/FeatureFolders.cs`, `InitializedRepositoryLocatorTests`, the
  `Workflow/*` tests, and `RepositoryLinkGuardTests` (paths under `tests/CreativeCoders.ShadeKit.Core.UnitTests/` and
  `tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/`).
- FACT: `GitStateSnapshot` compares `git status --porcelain=v1` without untracked (`??`) lines, plus HEAD, refs, and
  config, so tests assert that commands leave tracked state unchanged —
  [tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/Infrastructure/GitStateSnapshot.cs:10](tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/Infrastructure/GitStateSnapshot.cs#L10), [:34-40](tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/Infrastructure/GitStateSnapshot.cs#L34), [:71-73](tests/CreativeCoders.ShadeKit.Cli.IntegrationTests/Infrastructure/GitStateSnapshot.cs#L71). Used by the `*RunGuaranteeTests` (Init, Feature, Workflow).
- FACT: Symlink-outside-root tests (section 6) pin the refusal of an external `.shadekit` link.
- FACT: Skill evals assert on the in-repo folder, for example "A feature folder exists under .shadekit/features/ after
  the run." and "The agent does not create .shadekit/features/ content by hand" —
  [tests/skills/shade-kit-new/evals.json:17](tests/skills/shade-kit-new/evals.json#L17), [:34](tests/skills/shade-kit-new/evals.json#L34), [:51](tests/skills/shade-kit-new/evals.json#L51), [:68](tests/skills/shade-kit-new/evals.json#L68). A fake CLI exists at `tests/skills/_fixtures/fake-cli/shade-kit`; grep found no `.shadekit` literal in it.
- FACT: The skill unit tests (`tests/CreativeCoders.ShadeKit.Core.UnitTests/Skills/`) check skill names, the
  start-check block, and the call forms. They would fail if the contract number changes without updating all skills
  (CLAUDE.md, section "Skills"; files `RepositorySkillsTests.cs`, `SkillStartCheckTests.cs`).

### Inferences — consolidated change inventory for a detached mode
1. **Path model** ([Init/ShadeKitPaths.cs:18-40](src/CreativeCoders.ShadeKit.Core/Init/ShadeKitPaths.cs#L18), [Features/FeaturePaths.cs:18-23](src/CreativeCoders.ShadeKit.Core/Features/FeaturePaths.cs#L18)):
   - Keep the constants if the store root contains a `.shadekit/` subfolder.
   - Otherwise turn them into runtime values.
2. **Root split:**
   - `InitializedRepositoryLocator` ([:50-60](src/CreativeCoders.ShadeKit.Core/Features/InitializedRepositoryLocator.cs#L50)) and `InitializedRepository` ([:11](src/CreativeCoders.ShadeKit.Core/Features/InitializedRepository.cs#L11)) need a git root plus a store root.
   - `InitService` ([:46-55](src/CreativeCoders.ShadeKit.Core/Init/InitService.cs#L46)) needs separate `RepositoryFiles` for the store and for the agent files.
   - Mode detection: how a command learns that a repository is detached. Today the only "initialized" signal is
     `.shadekit/config.json` in the working tree ([:52](src/CreativeCoders.ShadeKit.Core/Features/InitializedRepositoryLocator.cs#L52)). For external storage this requires a lookup
     key, such as the repository path, `git --git-common-dir`, or the remote URL, and a new git query in `IGitClient`.
3. **Ignore strategy for the in-place variant:**
   - `ShadeKitStructureWriter.GitIgnoreContent` ([:21](src/CreativeCoders.ShadeKit.Core/Init/ShadeKitStructureWriter.cs#L21)) or a `.git/info/exclude` entry. The latter is a write into `.git/`, which needs a new
     decision, because `IGitClient` is read-only.
   - The `.gitkeep` files become unnecessary.
   - Migration for already initialized repositories, because `init` never overwrites `.shadekit/.gitignore`.
4. **Agent files:** `AgentFilesWriter` ([:35-114](src/CreativeCoders.ShadeKit.Core/Init/AgentFilesWriter.cs#L35)) and `ManagedSection.Text` ([:25-34](src/CreativeCoders.ShadeKit.Core/AgentFiles/ManagedSection.cs#L25)) modify tracked root files and name `.shadekit/`. Decide: skip, local variant, or accept.
5. **Envelope and skills** (external storage only):
   - Absolute folder and template paths in the envelope, or a path query command.
   - Rewrite the fixed paths in 7 skills (section 4).
   - Possibly bump the contract, which changes the start-check block everywhere.
6. **Security guards:** keep `RepositoryLinkGuard` but anchor it at the store root. Do not allow a `.shadekit`
   symlink to the outside without amending NFR-7 in 3 specs and the tests at
   `InitRepositoryLinkTests.cs:41-60` and `RepositoryLinkGuardTests.cs:80-175`.
7. **Docs:**
   - concept §1 (line 18), §6.1 (line 234), P6 (line 29), §9 (new open point)
   - README:51-52
   - init spec FR-16 and Q-20 (section text), Q-10 (ignore location)
   - work package C1 (`feature drop` recoverability)
8. **Behavior changes to document** (not code): features become visible on every branch; no sharing across clones or
   teammates; worktrees share or split depending on the store key; templates and config are per developer.
9. **Tests:**
   - Parameterize `.shadekit` fixture paths if the store moves.
   - New integration tests for detached init and resolution.
   - Update the skill evals ([tests/skills/shade-kit-new/evals.json](tests/skills/shade-kit-new/evals.json)) if artifact locations change.

### Gaps
- The full list of test methods that would need changes was not enumerated. Only per-file counts were collected.
- The content of `tests/skills/_fixtures/fake-cli/shade-kit` was not read in detail. Whether it emits `.shadekit/...`
  paths in fake envelopes is unverified (a grep for `.shadekit` found no match).
