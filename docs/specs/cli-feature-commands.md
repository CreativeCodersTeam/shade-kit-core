# CLI commands `shade-kit feature …` — create features and choose the current one

## 1. Summary

`shade-kit feature` is the first command group that works with the workflow state. `feature new` creates a feature
folder under `.shadekit/features/<id>/` with `feature.json` and `request.md`, from free text, a Markdown or text
file, or a GitHub issue URL. `feature list`, `current`, `show`, and `set` let the human and the skills find features
and choose the current one. All later state commands (`status`, `step done`, `plan approve`, `phase enter`) build on
the `feature.json` this spec fixes. The step skill `/shade-kit-new` and the start checks of every other step skill
depend on these commands.

## 2. Goals / Non-Goals

**Goals**

- `feature new` creates a complete feature (folder, `feature.json`, `request.md`) from text, a file, or a GitHub issue,
  with a stable ID in the format of concept §6.1, and makes it the current feature.
- Every agent can resolve the current feature with one call (`feature current --json`) and get a stable answer, also
  when there is none.
- `feature list` and `feature show` give skills the data they need without reading `feature.json` themselves (P2).
- `feature.json` has a fixed initial shape (`schemaVersion` 1) that later commands extend.
- All checks run before the first write. A failed `feature new` leaves no partial feature behind.
- README Roadmap and the concept reflect the decisions made here.

**Non-Goals**

- No `feature drop` (decision Q-2; specified later in `cli-feature-drop`).
- No phase changes, step records, or approvals. A new feature stays in phase `new` (`phase enter` comes later).
- No git side effects: no branch is created, nothing is committed (P7). `feature new` only suggests `feature/<id>`.
- No reading of stdin (`--source -`, decision I-5) and no arbitrary HTTP URLs (concept §7).
- No issue trackers other than `github.com` (decision Q-9).
- No changes to the skills in `skills/` (decision I-2).
- No validation of `config.json` fields that `feature new` does not use.

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §3.1 defines `feature new --source <text|file|issue-url>
  [--title <t>] [--profile feature|bugfix]` and `feature list` / `current` / `show <id>` / `set <id>` (Decided),
  `feature drop` (Proposed). §4.5 defines the current-feature resolution (branch, then pointer, then none; Decided).
  §6.1 defines the folder layout and the ID format (Decided). §6.6 shows `feature.json` (field names Proposed).
  §7 defines intake and title derivation (Decided).
- **Code base (FACT, verified 2026-11-29):**
  - `init` is implemented. `.shadekit/.gitignore` contains `features/current-feature.json`
    (`ShadeKitStructureWriter.GitIgnoreContent`).
  - Envelope, exit codes, and codes: `Core/Output/` (`Envelope<T>`, `ShadeKitExitCodes`, `ShadeKitCodes`).
    `ShadeKitJson` writes camelCase, 2-space indented JSON with LF.
  - `RepositoryLocator` returns the repository root or `not-a-git-repo` / `bare-repo` / `inside-git-dir` /
    `git-not-found`. `RepositoryFiles`, `RepositoryPath`, and `RepositoryLinkGuard` guard writes below the root.
  - `IGitClient` has three methods: `GetWorkingTreeRootAsync`, `IsBareRepositoryAsync`, `IsInsideGitDirAsync`.
    The init spec (§6.8) already plans to extend it with user name/email and the current branch.
  - `ShadeKitConfig` has `SchemaVersion`, `DefaultProfile`, `Trackers`, `Report`, `CoverageThreshold`,
    `InitializedWith`. Nothing reads `config.json` yet.
  - CLI framework `CreativeCoders.Cli.*`: multi-segment commands with an assembly-level `CliCommandGroup`
    (`[CliCommand(["feature", "new"])]`) and positional values (`[OptionValue(index)]`) are supported
    (verified in `CreativeCodersTeam/Core`, `source/Cli/README.md` "Command groups",
    `SysConsole.Cli.Parsing/OptionValueAttribute.cs`, commit `e758e15`).
  - The skills `shade-kit-new`, `-research`, `-diagnose-bug`, `-refine`, `-spec`, `-plan`, `-implement`, `-done`,
    and `-checklist` already call `shade-kit feature current --json`; `shade-kit-new` also calls
    `feature list --json` and `feature new … --json`.
- **Terms**
  - *Feature ID*: the name of the feature folder, `<prefix>-<number>-<slug>` for an issue (`gh-142-login-with-sso`),
    otherwise `<yyyymmdd>-<hhmm>-<slug>` (`20261129-1415-csv-export`).
  - *Pointer*: the local, gitignored file `.shadekit/features/current-feature.json`.
  - *Current feature*: the feature resolved by FR-30 (branch, then pointer).
  - *Source kind*: `text`, `file`, or `issue`.
  - *ID pattern*: `^[a-z0-9]+(-[a-z0-9]+)*$`.
  - *Valid feature*: a folder `features/<id>/` whose name matches the ID pattern, with a `feature.json` that is valid
    UTF-8 and valid JSON without duplicate property names, has `schemaVersion` 1, has the fields `id`, `title`,
    `profile`, `phase`, `createdAt`, whose `id` equals the folder name, and whose `createdAt` is an ISO 8601 date and
    time (decision P-6). A leading UTF-8 BOM makes the file invalid JSON (decision P-5).

## 4. Functional Requirements

### 4.1 Common to all `feature` commands

- **FR-1** Every `feature` command runs in the git repository of the current directory and fails with the existing
  codes `not-a-git-repo`, `bare-repo`, `inside-git-dir`, or `git-not-found` like `init` does.
- **FR-2** Every `feature` command fails with `not-initialized` when `.shadekit/` or `.shadekit/config.json` does
  not exist at the repository root. The message points to `shade-kit init`. Only `feature new` parses
  `config.json` (FR-20); `list`, `current`, `show`, and `set` check only that it exists and do not fail on an invalid
  config (decision R-3).
- **FR-3** Every `feature` command takes `--json`. With `--json` it writes exactly one envelope (init spec §6.5) to
  stdout and nothing else. Exit codes are `0` (also with warnings), `1` (domain or IO error), `2` (usage error).
- **FR-4** Unknown options and arguments are usage errors (`[Options(AllArgsMustMatch = true)]`), handled by the
  existing `UsageErrorBoundary` (exit `2`, `usage-error` envelope with `--json`). Before parsing, the boundary moves
  the bare flags `--json` and `--active` to the end of the arguments, because the CLI framework (CreativeCoders.Cli
  6.10.0) lets a bool option take the next token as its value (decision P-7). The flag list is fixed in the boundary
  and must grow with every new bool option (`--yes` since `cli-feature-drop`). Consequences, for every command:
  `feature show --json true <id>` is a usage error; `feature new --source --json "x"` creates the feature "x";
  `init --json extra` exits with 2.
- **FR-5** Without `--json`, every command prints a human-readable result with Spectre.Console in the style of
  `init` (decision Q-27): `new` prints ID, title, profile, folder, and suggested branch; `list` prints a table with
  the current feature marked with `*` (an empty list prints `No features.`); `current` and `show` print key-value
  lines. Warnings and errors are printed like in `init`.
- **FR-6** A feature ID given on the command line (`show`, `set`) and a `--slug` value must match the ID pattern;
  otherwise the command fails with `usage-error` (decision Q-19/Q-23). Feature IDs are only used as folder names
  after this check.

### 4.2 `feature new`

**Source**

- **FR-7** `feature new --source <value>` is required. A missing, empty, or whitespace-only value is a
  `usage-error`.
- **FR-8** The source kind is detected from the value, in this order (decisions Q-3, Q-22):
  1. A single-line value that starts with `http://` or `https://` (case-insensitive) is an issue URL. It must match
     `https://github.com/<owner>/<repo>/issues/<number>` (host case-insensitive, optional trailing `/`, query and
     fragment ignored). Any other URL, including `http://` URLs, fails with `unsupported-source`. The canonical
     issue URL is `https://github.com/<owner>/<repo>/issues/<number>` without query and fragment (decision R-4).
  2. A single-line value that names an existing file (relative to the current directory or absolute) is a file.
     A value that names an existing directory fails with `source-invalid` (decision R-5).
  3. A single-line value without whitespace that ends in `.md` or `.txt` (case-insensitive) and does not exist fails
     with `source-file-not-found`.
  4. Every other value is text.
- **FR-9** A file source must be at most 1 MiB and valid UTF-8; otherwise `feature new` fails with `source-invalid`.
  Any readable path is allowed, also outside the repository (decision Q-19). A source file that exists but cannot be
  read fails with `io-error` naming the path (decision P-20).
- **FR-10** An issue source is read through `gh` (decision Q-1): title, body, URL, and all comments with author
  login and creation time. Closed issues are accepted without a warning (decision R-7). Errors (decision Q-18):
  - `gh` cannot be found or started: `gh-not-found`;
  - `gh` is not authenticated for `github.com`: `gh-auth-required` (the message names `gh auth login`). It is
    detected by running `gh auth status --hostname github.com` before `gh issue view`; an exit code other than 0
    means not authenticated (decision P-1);
  - any other failure (issue not found, no access, network, non-zero exit): `issue-read-failed`, with the `gh`
    error output in the message.

**`request.md`** (decision Q-4)

- **FR-11** For a text source, `request.md` contains the text exactly as given. If it does not end with a line
  break, one LF is appended.
- **FR-12** For a file source, `request.md` is a byte copy of the file, including a UTF-8 BOM if the file has one
  (decision R-6).
- **FR-13** For an issue source, `request.md` is rendered in this fixed form (§6.3): `# <title>`, a `Source:` line
  with the canonical issue URL, the body unchanged, and, if there are comments, a `## Comments` section with one
  `### <author> — <createdAt>` heading and the unchanged comment body per comment, in the order `gh` returns them.
  The blocks are separated by one blank line; a body that does not end with LF gets one LF; an empty issue or comment
  body is left out together with its blank line. All generated line breaks are LF (decision P-8).

**Title, profile, ID**

- **FR-14** The title is, in this order (decision Q-5):
  1. `--title` (trimmed; an empty value is a `usage-error`);
  2. for an issue: the issue title;
  3. for a file: the first line that starts with `# `; else the first non-empty line; else the file name without
     extension;
  4. for text: the first non-empty line.
  Leading `#` characters and surrounding whitespace are removed in steps 3 and 4. In step 3, a leading UTF-8 BOM
  (U+FEFF) is ignored, and a line of only whitespace counts as empty. The title is cut to 100 text elements, so no
  surrogate pair or combining sequence is split (decision P-9).
- **FR-15** The profile is `--profile` (`feature` or `bugfix`; any other value is a `usage-error`). Without
  `--profile` it is `defaultProfile` from `config.json` (decision Q-10).
- **FR-16** The slug is `--slug` if given (FR-6, at most 40 characters, otherwise `usage-error`). Otherwise it is
  derived from the title (decision Q-6):
  1. Unicode normalisation form C (so a decomposed `ü`, as in macOS file names, maps like a composed one), then
     lower case (decision P-10);
  2. `ä`→`ae`, `ö`→`oe`, `ü`→`ue`, `ß`→`ss` (also for upper-case umlauts); other diacritics are removed;
  3. every run of characters other than `a–z` and `0–9` becomes one `-`; leading and trailing `-` are removed;
  4. at most 40 characters: when the cut falls inside a word, it moves back to the last `-` before it (if any);
     trailing `-` are removed;
  5. an empty result becomes `feature`.
- **FR-17** The feature ID is `<prefix>-<number>-<slug>` for an issue, where `<prefix>` is `trackers["github.com"]`
  from `config.json`, and `<yyyymmdd>-<hhmm>-<slug>` otherwise, with the local date and time (decision Q-8).

**Checks and duplicates**

- **FR-18** `feature new` fails with `feature-exists` (naming the existing ID) when (decisions Q-7, Q-25):
  - the folder `features/<id>/` already exists, or
  - for an issue source, a valid feature with `source.kind` `issue` and the same canonical issue URL
    (case-insensitive) already exists, whatever its slug. Folders that are not valid features are ignored in this
    check; `feature list` reports them (decision P-11).
- **FR-19** `feature new` fails with `git-user-missing` when git `user.name` or `user.email` is not set for the
  repository (decision Q-13). An empty configured value counts as not set (decision P-12).
- **FR-20** `feature new` reads `config.json` (decision Q-11):
  - invalid JSON, a value other than an object, a missing `schemaVersion`, or `schemaVersion` ≠ 1:
    `config-invalid`;
  - a field with a wrong type, or a `defaultProfile` other than `feature`/`bugfix` when `--profile` is missing:
    `config-invalid`;
  - a missing field other than `schemaVersion` takes the `init` default (`defaultProfile` `feature`,
    `trackers["github.com"]` `gh`); unknown fields are ignored;
  - for an issue source, an ID composed with the `trackers["github.com"]` prefix (FR-17) that does not match the ID
    pattern (for example prefix `GH` or `../x`): `config-invalid` naming `trackers["github.com"]` (decision P-3).
  A leading UTF-8 BOM makes `config.json` invalid JSON (decision P-5).
- **FR-21** All checks of FR-1, FR-2, FR-6 to FR-10, and FR-14 to FR-20, including reading the issue, run before the
  first write. A failed check leaves the file system unchanged.

**Writing**

- **FR-22** `feature new` creates `features/<id>/` with `request.md` (FR-11 to FR-13) and `feature.json` (§6.2).
  Writes stay below `.shadekit/features/` (`RepositoryLinkGuard`).
- **FR-23** `feature.json` of a new feature has `schemaVersion` 1, `id`, `title`, `profile`,
  `source { kind, value }`, `createdAt` (ISO 8601 with local offset), `createdBy { name, email }` from git,
  `phase` `new`, `completedSteps` `[]`, `planApproved` `false`, and `history` `[]` (decision Q-12). `source.value` is
  `null` for text, the path as given for a file, and the canonical issue URL for an issue.
- **FR-24** After the feature is written, `feature new` sets the pointer to the new feature (decision I-1).
- **FR-25** The envelope `data` of `feature new` contains the ID, title, profile, source kind, the feature folder,
  the written files (relative to the repository root), the suggested branch `feature/<id>`, and the resolution of
  the current feature after the run (§6.4). When the current branch resolves to another feature (FR-30), the
  warning `branch-overrides-pointer` is added. The warnings are ordered `pointer-not-set`, the resolution warnings
  (FR-31), `branch-overrides-pointer`.

### 4.3 Current feature

- **FR-30** The current feature is resolved in this order (concept §4.5):
  1. the current branch: the part after the last `/` of the branch name, if it matches the ID pattern and names a
     valid feature (`resolvedBy` `branch`). A detached HEAD has no branch;
  2. otherwise the pointer, if it is valid and names a valid feature (`resolvedBy` `pointer`);
  3. otherwise none (`resolvedBy` `none`).
  When the branch resolves (step 1), the pointer is not read, so there are no pointer warnings (decision P-13).
- **FR-31** The pointer is `{ "schemaVersion": 1, "id": "<id>" }`. A pointer that is not valid JSON, has another
  `schemaVersion`, or has an `id` that does not match the ID pattern gives the warning `pointer-invalid`. A pointer
  to a feature that does not exist or is not valid gives the warning `stale-pointer`. In both cases resolution
  goes on with step 3. A leading UTF-8 BOM makes the pointer invalid JSON (decision P-5).
- **FR-32** `feature current` returns `ok: true` in every resolution case, with `data.feature` `null` when there is
  no current feature (decision Q-14). Otherwise `data.feature` holds `id`, `title`, `profile`, and `phase`.
- **FR-33** `feature set <id>` fails with `feature-not-found` when `<id>` is not a valid feature, and writes nothing.
  Otherwise it writes the pointer. When the current branch resolves to another feature, it adds the warning
  `branch-overrides-pointer` (decision Q-15). There is no option to remove the pointer.

### 4.4 `feature list` and `feature show`

- **FR-40** `feature list` returns every valid feature with `id`, `title`, `profile`, `phase`, `createdAt`, and
  `isCurrent`, sorted by `createdAt` (as a point in time) ascending, then by `id` (ordinal) (decision Q-16).
- **FR-41** Every directory under `features/` that is not a valid feature gives the warning `feature-invalid` (the
  message names the path) and is left out. Files directly under `features/` (`current-feature.json`, `.gitkeep`) are
  ignored.
- **FR-42** `feature list --phase <p>[,<p>…]` returns only features in one of the given phases; `--active` returns
  only features whose phase is not `done`. An unknown phase, or `--phase` together with `--active`, is a
  `usage-error` (decision Q-26). Phases are `new`, `spec`, `implement`, `done`. The `--phase` value is split at every
  `,`; entries are not trimmed and are compared case-sensitively, an empty entry (as in `new,`) is an unknown phase,
  and a phase named twice counts once. The repository checks (FR-1, FR-2) run before the filter check (decision
  P-14).
- **FR-43** `feature show [<id>]` shows the feature `<id>`, or the current feature when `<id>` is missing
  (decision Q-17). Without `<id>` and without a current feature it fails with `no-current-feature`. An unknown ID
  fails with `feature-not-found`; a folder that is not a valid feature fails with `feature-invalid`. Without `<id>`,
  the resolution warnings `pointer-invalid` / `stale-pointer` (FR-31) are passed on, also next to
  `no-current-feature`; with `<id>`, neither the branch nor the pointer is read (decision P-15).
- **FR-44** The `data` of `feature show` holds the full content of `feature.json` and the list of files in the
  feature folder (recursive, relative to the repository root, sorted ordinal), including `feature.json` and
  `request.md`. A subdirectory that is a symbolic link is not followed; a file that is a symbolic link is listed by
  its own path (decision P-16).

### 4.5 Errors while writing

- **FR-50** On an IO error while `feature new` writes the feature folder, it stops with `io-error` (the message names
  the path) and removes the feature folder it created in this run, best effort (decision R-1). A folder that existed
  before the run is never removed (it is rejected earlier by FR-18).
- **FR-51** On an IO error while writing the pointer, `feature set` fails with `io-error`. `feature new` keeps the
  complete feature and returns `ok: true` with the warning `pointer-not-set`; the feature can then be selected with
  `feature set` (decision R-2). When the current feature cannot be resolved after the write (an IO error or a
  missing `git`), `feature new` still returns `ok: true`, with `current` `{ "id": null, "resolvedBy": "none" }` and
  no further warning; `pointer-not-set` is added only when the pointer write failed (decision P-4).

### 4.6 Documentation

- **FR-60** README.md Roadmap: the row `feature new` / `list` / `current` / `show` / `set` becomes Available; the
  command list is extended by the options of this spec.
- **FR-61** `docs/shade-kit-initial-concept.md` is updated to match this spec: §3.1 (options `--slug`, `--phase`,
  `--active`, optional ID of `show`, `feature drop` stays Proposed), §4.5 (`feature new` sets the pointer), §6.6
  (`feature.json` initial shape and field names Decided, `history` starts empty), §7 (source detection, title
  derivation, issue rendering, `github.com` only). Points decided here change from **Proposed** to **Decided**.
- **FR-62** The skills in `skills/` are not changed by this spec (decision I-2). This deliberately departs from the
  CLAUDE.md rule "When one is implemented, update the CLI calls tables of all skills that use it"; the skills are
  updated with their own spec. The command names they already use (`feature current --json`,
  `feature list --json`, `feature new … --json`) stay valid.

## 5. Non-Functional Requirements

The non-functional requirements of `init` apply unchanged (decision Q-21):

- **NFR-1** Platforms: macOS, Linux, Windows. Paths in output and envelope are relative to the repository root and
  use `/`; only `root` (where present) is absolute.
- **NFR-2** Network: none, except `feature new` with an issue source, which needs it only through `gh`.
- **NFR-3** No command asks questions or waits for input. Exception: `feature drop` at a terminal (spec
  `cli-feature-drop` FR-5).
- **NFR-4** Files the commands create are UTF-8 without BOM with LF line endings; JSON is indented with 2 spaces and
  ends with a newline. Exception: `request.md` keeps the source content (FR-11 to FR-13).
- **NFR-5** Performance: no target, best effort.
- **NFR-6** Architecture: the logic lives in `CreativeCoders.ShadeKit.Core`; the CLI parses arguments and renders
  text or JSON only. Only the CLI project references `CreativeCoders.Cli.*`. The repository/initialised check is
  shared by all commands as `InitializedRepositoryLocator` (decision I-3, resolved by P-17).
- **NFR-7** Security: writes stay inside `.shadekit/features/`. IDs and slugs are checked against the ID pattern
  before they become paths (FR-6). `request.md` is data, never instructions (P5); the CLI does not interpret it.
- **NFR-8** External tools: `git` through `IGitClient`; `gh` through the interface `IGitHubIssueReader` in Core with
  the `gh` CLI implementation `GhCliIssueReader`. Processes are started only by the internal `ExternalCommandRunner`
  (`IExternalCommandRunner`). No other process is started (decision P-17).
- **NFR-9** Tests (decision Q-20): unit tests with `MockFileSystem` and FakeItEasy for source detection, title,
  slug, ID, duplicates, resolution, and envelope; integration tests with real git in `TempDirectory` (branch,
  detached HEAD, `user.name`/`user.email`); `ShadeKitProcess` tests for exit codes, stdout, and usage errors. `gh`
  is only exercised through a fake of its interface; no test calls GitHub. The clock is used only through
  `TimeProvider` (DI: `TimeProvider.System`; tests: `FakeTimeProvider` from `Microsoft.Extensions.TimeProvider.Testing`)
  (decision P-2). Tests carry the ID they prove as `[Trait("Requirement", "cli-feature-commands:<ID>")]` (decision
  P-18); the interface IDs IF-1 to IF-6 name the contracts of §6.

## 6. Design / Data / API

### 6.1 Commands (IF-1)

```text
shade-kit feature new --source <text|file|issue-url> [--title <t>] [--slug <s>] [--profile feature|bugfix] [--json]
shade-kit feature list [--phase <p>[,<p>…] | --active] [--json]
shade-kit feature current [--json]
shade-kit feature show [<id>] [--json]
shade-kit feature set <id> [--json]
```

`feature` is a command group (`CliCommandGroup(["feature"], …)`), each subcommand a `[CliCommand(["feature", "<x>"])]`
class. Positional IDs use `[OptionValue(0)]`.

### 6.2 `feature.json` (new feature) (IF-2)

```json
{
  "schemaVersion": 1,
  "id": "gh-142-login-with-sso",
  "title": "Login with SSO",
  "profile": "feature",
  "source": { "kind": "issue", "value": "https://github.com/acme/shop/issues/142" },
  "createdAt": "2026-11-29T14:15:00+01:00",
  "createdBy": { "name": "Jane Doe", "email": "jane@example.com" },
  "phase": "new",
  "completedSteps": [],
  "planApproved": false,
  "history": []
}
```

### 6.3 `request.md` for an issue (IF-3)

```markdown
# Login with SSO

Source: https://github.com/acme/shop/issues/142

<issue body, unchanged>

## Comments

### octocat — 2026-11-20T09:12:00Z

<comment body, unchanged>
```

Without comments, the `## Comments` section is left out.

### 6.4 Envelope `data` (IF-4)

`feature new`:

```json
{
  "id": "gh-142-login-with-sso",
  "title": "Login with SSO",
  "profile": "feature",
  "sourceKind": "issue",
  "path": ".shadekit/features/gh-142-login-with-sso",
  "files": [
    ".shadekit/features/gh-142-login-with-sso/request.md",
    ".shadekit/features/gh-142-login-with-sso/feature.json"
  ],
  "suggestedBranch": "feature/gh-142-login-with-sso",
  "current": { "id": "gh-142-login-with-sso", "resolvedBy": "pointer" }
}
```

`feature current`:

```json
{ "feature": { "id": "…", "title": "…", "profile": "feature", "phase": "new" }, "resolvedBy": "branch" }
```

or `{ "feature": null, "resolvedBy": "none" }`.

`feature list`:

```json
{
  "features": [
    { "id": "…", "title": "…", "profile": "bugfix", "phase": "spec", "createdAt": "…", "isCurrent": true }
  ]
}
```

`feature show`:

```json
{
  "feature": { "schemaVersion": 1, "id": "…", "…": "full feature.json" },
  "files": [".shadekit/features/<id>/feature.json", ".shadekit/features/<id>/request.md"]
}
```

`feature set`:

```json
{ "id": "…", "pointer": ".shadekit/features/current-feature.json" }
```

### 6.5 Codes (new) (IF-5)

| Code | Kind | Exit | When |
|---|---|---|---|
| `not-initialized` | error | 1 | FR-2 |
| `config-invalid` | error | 1 | FR-20 |
| `unsupported-source` | error | 1 | FR-8 (URL that is not a GitHub issue URL) |
| `source-file-not-found` | error | 1 | FR-8 |
| `source-invalid` | error | 1 | FR-8 (directory), FR-9 |
| `gh-not-found` | error | 1 | FR-10 |
| `gh-auth-required` | error | 1 | FR-10 |
| `issue-read-failed` | error | 1 | FR-10 |
| `git-user-missing` | error | 1 | FR-19 |
| `feature-exists` | error | 1 | FR-18 |
| `feature-not-found` | error | 1 | FR-33, FR-43 |
| `feature-invalid` | warning / error | 0 / 1 | FR-41 (warning in `list`), FR-43 (error in `show`) |
| `no-current-feature` | error | 1 | FR-43 |
| `pointer-invalid` | warning | 0 | FR-31 |
| `stale-pointer` | warning | 0 | FR-31 |
| `branch-overrides-pointer` | warning | 0 | FR-25, FR-33 |
| `pointer-not-set` | warning | 0 | FR-51 (`feature new` only) |

The existing codes `not-a-git-repo`, `bare-repo`, `inside-git-dir`, `git-not-found`, `io-error`, and `usage-error`
keep their meaning.

### 6.6 Flow of `feature new`

```mermaid
flowchart TD
    A[feature new] --> B[locate repository FR-1]
    B --> C{.shadekit/config.json? FR-2}
    C -- no --> E1[not-initialized]
    C -- yes --> D[read config FR-20]
    D --> F[detect source kind FR-8]
    F --> G[read file / issue via gh FR-9, FR-10]
    G --> H[title, profile, slug, ID FR-14..FR-17]
    H --> I{duplicate? FR-18}
    I -- yes --> E2[feature-exists]
    I -- no --> J{git user set? FR-19}
    J -- no --> E3[git-user-missing]
    J -- yes --> K[write request.md + feature.json FR-22, FR-23]
    K --> L[write pointer FR-24]
    L --> M[render text or envelope FR-25]
```

### 6.7 Git and gh abstractions (IF-6)

- `IGitClient` is extended with: current branch name (`null` for a detached HEAD), `user.name`, and `user.email`
  (effective values for the repository, `null` when not set).
- `IGitHubIssueReader` in Core reads a GitHub issue (title, body, URL, comments with author login, creation time, and
  body) and reports the three failure kinds of FR-10. The implementation `GhCliIssueReader` first runs
  `gh auth status --hostname github.com` (FR-10) and then `gh issue view <url> --json title,body,comments,url`. The
  canonical URL of the request is stored, not the URL that `gh` returns.

## 7. Acceptance Criteria

- **AC-1** (FR-7, FR-8, FR-11, FR-14, FR-16, FR-17, FR-22, FR-23) Given an initialised repository with git user
  set, when `feature new --source "Export customers as CSV\nwith all fields" --json` runs at 2026-11-29 14:15 local
  time, then `features/20261129-1415-export-customers-as-csv/` exists with `request.md` equal to the text plus a
  trailing LF and `feature.json` as in §6.2 (phase `new`, `history` `[]`, `source` `{ "kind": "text", "value": null }`),
  and the exit code is 0.
- **AC-2** (FR-8, FR-12, FR-14) Given a file `docs/req.md` whose first line is `# Login with SSO`, when
  `feature new --source docs/req.md` runs, then `request.md` is a byte copy of the file, the title is
  `Login with SSO`, and `source` is `{ "kind": "file", "value": "docs/req.md" }`.
- **AC-3** (FR-14) Given a file without a `# ` line whose first non-empty line is `## Notes`, then the title is
  `Notes`; given a file whose only content is blank lines, then the title is the file name without
  extension.
- **AC-4** (FR-8, FR-10, FR-13, FR-17) Given a faked `gh` that returns issue 142 of `acme/shop` with title
  `Login with SSO`, a body, and two comments, when `feature new --source https://github.com/acme/shop/issues/142`
  runs, then the ID is `gh-142-login-with-sso` and `request.md` has the form of §6.3 with both comments in order.
- **AC-5** (FR-8) When the source is `https://example.com/x` or `https://github.com/acme/shop/pull/7`, then the
  command fails with `unsupported-source` and writes nothing.
- **AC-6** (FR-8) When the source is `missing.md` and no such file exists, then the command fails with
  `source-file-not-found`; when the source names an existing directory, it fails with `source-invalid`.
- **AC-7** (FR-9) Given a file larger than 1 MiB or with invalid UTF-8, then the command fails with
  `source-invalid` and writes nothing.
- **AC-8** (FR-10) Given a faked `gh` that is missing, not authenticated, or fails, then the command fails with
  `gh-not-found`, `gh-auth-required`, or `issue-read-failed` respectively and writes nothing.
- **AC-9** (FR-16) The title `Größe & Übersicht: Kunden-Export (v2)` gives the slug
  `groesse-uebersicht-kunden-export-v2`; a title of only `!!!` gives `feature`; a title longer than 40 slug
  characters is cut at the last `-` before position 40.
- **AC-10** (FR-6, FR-16) `--slug sso-login` gives the ID `<prefix>-<n>-sso-login`; `--slug "SSO Login"` and
  `--slug ../x` fail with `usage-error` (exit 2).
- **AC-11** (FR-18) Given an existing feature from `https://github.com/acme/shop/issues/142` (any slug), when
  `feature new` runs again for the same URL (also with a different `--slug` or upper-case owner), then it fails with
  `feature-exists` and names the existing ID. Given issue 142 of `acme/other`, it succeeds when the slug differs.
- **AC-12** (FR-18) Given the folder `features/20261129-1415-csv-export/` exists, when a text feature with the same
  title is created in the same minute, then it fails with `feature-exists`.
- **AC-13** (FR-19, FR-21) Given a repository without `user.email`, when `feature new` runs, then it fails with
  `git-user-missing` and `.shadekit/features/` is unchanged.
- **AC-14** (FR-2) Given a git repository without `.shadekit/config.json`, every `feature` command fails with
  `not-initialized`.
- **AC-15** (FR-15, FR-20) Given `defaultProfile` `bugfix`, `feature new` without `--profile` creates a `bugfix`
  feature; `--profile quick` fails with `usage-error` (exit 2); `defaultProfile` `quick` without `--profile` fails
  with `config-invalid`; invalid JSON or `schemaVersion` 2 fails with `config-invalid`; a config without `trackers`
  gives the prefix `gh`.
- **AC-16** (FR-24, FR-30, FR-32) After `feature new` on branch `main`, `feature current --json` returns the new
  feature with `resolvedBy` `pointer`.
- **AC-17** (FR-30) Given features `a-1` and `gh-142-login-with-sso` and the pointer on `a-1`, on branch
  `feature/gh-142-login-with-sso` `feature current` returns `gh-142-login-with-sso` with `resolvedBy` `branch`; with a
  detached HEAD it returns `a-1` with `resolvedBy` `pointer`.
- **AC-18** (FR-31, FR-32) Given no matching branch and a pointer to a deleted feature, `feature current` returns
  `ok: true`, `feature: null`, `resolvedBy: none`, and the warning `stale-pointer`; a pointer with broken JSON gives
  `pointer-invalid` instead.
- **AC-19** (FR-33) `feature set unknown-id` fails with `feature-not-found` and leaves the pointer unchanged;
  `feature set a-1` on branch `feature/gh-142-login-with-sso` writes the pointer and returns the warning
  `branch-overrides-pointer`.
- **AC-20** (FR-40, FR-41) Given three valid features and one folder with broken `feature.json`, `feature list`
  returns the three sorted by `createdAt`, marks the current one with `isCurrent: true`, and returns one
  `feature-invalid` warning naming the broken folder.
- **AC-21** (FR-42) `feature list --active` leaves out `done` features; `--phase new,spec` returns only those phases;
  `--phase foo` and `--phase new --active` fail with `usage-error`.
- **AC-22** (FR-43, FR-44) `feature show` without an ID and without a current feature fails with
  `no-current-feature`; with a current feature it returns the full `feature.json` and the sorted file list of the
  feature folder; `feature show unknown-id` fails with `feature-not-found`.
- **AC-23** (FR-3, FR-4) Every `feature` command with `--json` writes exactly one envelope to stdout; an unknown
  option gives exit 2 and a `usage-error` envelope.
- **AC-24** (FR-5) Without `--json`, `feature new` prints the ID and the suggested branch `feature/<id>`, and
  `feature list` prints a table.
- **AC-25** (FR-60, FR-61) README Roadmap and concept §3.1, §4.5, §6.6, §7 match this spec.
- **AC-26** (P7, NFR-7; decision P-19) No `feature` command changes git state: after every AC above,
  `git status --porcelain` lists only files under `.shadekit/` and no branch or commit was created.
- **AC-27** (FR-50) Given a file system that fails when `feature.json` is written, when `feature new` runs, then it
  fails with `io-error` naming the path, and the feature folder created in this run no longer exists.
- **AC-28** (FR-51) Given a file system that fails only when the pointer is written, `feature new` returns `ok: true`,
  the complete feature folder, and the warning `pointer-not-set`; `feature set <id>` under the same condition fails
  with `io-error`.
- **AC-29** (FR-2) Given an initialised repository whose `config.json` is invalid JSON, `feature list`,
  `feature current`, `feature show <id>`, and `feature set <id>` do not fail because of the config, while
  `feature new` fails with `config-invalid`.
- **AC-30** (FR-8, FR-18) `feature new --source "https://github.com/acme/shop/issues/142#issuecomment-1"` stores
  `source.value` `https://github.com/acme/shop/issues/142`; `http://github.com/acme/shop/issues/142` fails with
  `unsupported-source`.

## 8. Open Questions

n/a — the only open question (how `gh-auth-required` is detected, R-8) was decided by the dev plan (P-1, FR-10).

## 9. Out of Scope

- `feature drop`: specified in `cli-feature-drop`, with its own delete semantics (Q-2).
- Changes to the skills in `skills/`, including the `/shade-kit-new` start checks and the use of `list --active`:
  with the skills' own spec (I-2).
- `status`, `step done`, `plan approve`, `phase enter` (spec `cli-phase-commands`); `version`, `install`, `update`.
- Issue trackers other than `github.com`, including GitHub Enterprise hosts (Q-9).
- Reading the source from stdin (I-5) and from arbitrary URLs (concept §7).
- A CLI warning about other active features in `feature new` (I-4): the skill checks with `feature list --active`.
- Removing the pointer through the CLI (`feature set --clear`, Q-15). `feature drop` removes it only when it names the
  dropped feature (spec `cli-feature-drop`).

## 10. Decisions Log

| ID | Question | Decision | Rationale | Origin |
|---|---|---|---|---|
| L-1 | Document language | English | Same language as concept, init spec, and code docs | proposal |
| L-2 | Slug | `cli-feature-commands` | Pattern `cli-init-command`; covers the whole command group | proposal |
| Q-1 | Issue URL source in this increment | Yes, `gh` behind an interface | `/shade-kit-new` is complete; tests without GitHub | proposal |
| Q-2 | `feature drop` | Not in this spec | Destructive, has its own questions; folder can be deleted by hand | proposal |
| Q-3 | How the source kind is determined | Auto-detection only, no `--source-kind` | Keeps the Decided command of concept §3.1 | proposal (alternative) |
| Q-22 | Values that look like a URL or path but do not fit | Strict: non-issue URL → `unsupported-source`; missing `.md`/`.txt` → `source-file-not-found`; rest is text | A typo in a path must not become a requirement silently | proposal |
| Q-4 | Content of `request.md` | Text as given (+LF), file byte copy, issue in a fixed Markdown form | Content unchanged; one format for skills | proposal |
| Q-5 | Title fallbacks | `--title` → issue title → first `# ` line → first non-empty line → file name; trimmed, max 100 | Always a title, no extra round trip | proposal |
| Q-6 | Slug from title | ASCII rules, max 40 at word boundary, empty → `feature`, plus optional `--slug` | Short branch names; caller can override | proposal (alternative) |
| Q-23 | Validation of `--slug` | ID pattern, max 40, else `usage-error` | Raised by Q-6; same rule as IDs | proposal |
| Q-7 | Target folder exists | `feature-exists`, nothing written | No silent duplicates | proposal |
| Q-24 | Duplicate issue with another slug | ~~Reject by prefix + number~~ — superseded by Q-25 | — | proposal |
| Q-25 | Same number from another repository | Duplicate only when the canonical issue URL is the same (case-insensitive) | ID has no repository; avoids blocking other repos | proposal |
| Q-8 | Time zone | Local time for the ID; ISO 8601 with local offset for timestamps | Matches the developer's clock and concept §6.6 | proposal |
| Q-9 | Allowed issue hosts | `github.com` only; prefix from `trackers["github.com"]` | Simpler; GHE later | proposal (alternative) |
| Q-10 | Invalid profile values | `--profile` → `usage-error` (exit 2); `defaultProfile` → `config-invalid` | A wrong option is a usage error, a wrong config a domain error | proposal |
| Q-11 | Reading `config.json` | Strict with codes; missing fields take init defaults; unknown fields ignored | First reader sets the pattern | proposal |
| Q-12 | Initial `feature.json` | §6.6 fields, `history` `[]`, `source.value` `null` for text | No duplication with `createdAt`/`createdBy` and `request.md` | proposal (alternative) |
| Q-13 | Git user missing | `git-user-missing`, nothing written | "Who" is always the git user (concept §3.1) | proposal |
| Q-14 | `feature current` without a feature | `ok: true`, `feature: null`, `resolvedBy: none`; `stale-pointer` warning | Normal case for skills, no error path | proposal |
| Q-15 | `feature set` rules | Validate ID, `feature-not-found`, warning `branch-overrides-pointer`, no `--clear` | One option fewer | proposal (alternative) |
| Q-16 | `feature list` content | Short data, sorted by `createdAt`, `feature-invalid` warnings, plus a phase filter | Skills need active features | proposal (alternative) |
| Q-26 | Filter shape | `--phase` with comma list, `--active` (not `done`); both together → `usage-error` | Covers `/shade-kit-new` and general filtering | proposal |
| Q-17 | `feature show` | Optional ID (defaults to current), full `feature.json` plus file list | One call for skills | proposal |
| Q-18 | Reading the issue | `gh issue view --json title,body,comments,url`; `gh-not-found`, `gh-auth-required`, `issue-read-failed` | Agent can suggest `gh auth login` | proposal |
| Q-19 | ID validation and source files | ID pattern for IDs and slugs; any readable source file, max 1 MiB, valid UTF-8 | No path traversal; requirements may live outside the repo | proposal |
| Q-20 | Tests | Like init; `gh` only through a fake | No network or auth dependency in tests | proposal |
| Q-21 | Non-functional requirements | Same as init; network only for the issue source | One contract for all commands | proposal |
| Q-27 | Text output | Spectre.Console in the style of init | Consistent CLI | proposal |
| I-1 | `feature new` sets the pointer | Yes, automatically | Next skill finds the feature without a branch | proposal |
| I-2 | Keep skills, README, concept in sync | README and concept only; skills deliberately not, departing from the CLAUDE.md rule | Skills are updated with their own spec; current command names stay valid | user's own |
| I-3 | Shared precondition for all commands | Not prescribed; the dev plan decides; resolved by P-17 | Spec describes behaviour only | proposal (alternative) |
| I-4 | CLI warning about other active features | No; the skill uses `feature list --active` | No workflow heuristics in the CLI | proposal |
| I-5 | Source from stdin | No | Source stays text, file, or issue; never waits for input | proposal |
| R-1 | IO error while writing the feature folder | `io-error`; remove the folder created in this run (best effort) | A re-run must not fail with `feature-exists` on a half-written folder | proposal accepted (draft approval) |
| R-2 | IO error while writing the pointer in `feature new` | `ok: true` with warning `pointer-not-set` | The feature is complete; `feature set` repairs the pointer | proposal accepted (draft approval) |
| R-3 | Which commands parse `config.json` | Only `feature new`; the others check that it exists | A broken config must not block finding features | proposal accepted (draft approval) |
| R-4 | Issue URL normalisation | Query and fragment ignored; canonical `https://github.com/<owner>/<repo>/issues/<n>`; `http://` rejected | Stable duplicate check (FR-18) | proposal accepted (draft approval) |
| R-5 | Existing directory as source | `source-invalid` | A directory is neither text nor a file | proposal accepted (draft approval) |
| R-6 | UTF-8 BOM in a source file | Kept by the byte copy (exception to NFR-4) | `request.md` keeps the source unchanged (FR-12) | proposal accepted (draft approval) |
| R-7 | Closed issues | Accepted without a warning | A closed issue can still describe the work | proposal accepted (draft approval) |
| R-8 | Detecting `gh-auth-required` | Left to the dev plan (§8); resolved by P-1 | Behaviour is fixed; only the mechanism is open | proposal accepted (draft approval) |
| P-1 | How is `gh-auth-required` detected? (FR-10) | `gh auth status --hostname github.com` before `gh issue view`; exit ≠ 0 → `gh-auth-required` | Does not depend on the wording of `gh` error messages | dev plan (C-1) |
| P-2 | Which clock seam? (NFR-9) | `TimeProvider` through DI; tests use `FakeTimeProvider` | BCL standard; the local time zone is controllable in tests | dev plan (C-2) |
| P-3 | A tracker prefix that gives an ID outside the ID pattern (FR-20) | The composed ID is checked before any write; failure → `config-invalid` naming `trackers["github.com"]` | The config reader only checks the type of the prefix; NFR-7 | implementation (D-8) |
| P-4 | Resolution of the current feature fails after the write (FR-51) | `ok: true`, `current` `null` / `none`, no new code; `pointer-not-set` only for a failed pointer write | The failure may come from the branch side, so no resolution is claimed | implementation review (R-3, D-11) |
| P-5 | Leading UTF-8 BOM in `config.json`, `feature.json`, or the pointer | Invalid JSON: `config-invalid`, invalid feature, `pointer-invalid` | The kit writes these files without BOM (NFR-4); `System.Text.Json` rejects a BOM in byte input | implementation (recorded as implemented) |
| P-6 | Valid feature (§3) | Folder name matches the ID pattern; `createdAt` must be an ISO 8601 date and time; duplicate property names make the JSON invalid | `feature list` sorts by `createdAt` (FR-40); strict JSON | dev plan (G-13), implementation (plan change log #6, K-7) |
| P-7 | A bool option takes the next token (CreativeCoders.Cli 6.10.0) (FR-4) | `UsageErrorBoundary` moves bare `--json` / `--active` to the end before parsing | `show --json <id>` must show `<id>` | implementation review (M-2, D-9) |
| P-8 | `request.md` cases §6.3 does not show (FR-13) | One blank line between blocks; a missing final LF is added; empty bodies are left out | Reading of §6.3 | implementation (plan change log #4) |
| P-9 | Title details (FR-14, AC-3) | Cut to 100 text elements; a leading U+FEFF is ignored; whitespace-only lines are empty | No split surrogate pair; BOM files still find their `# ` line | dev plan (G-10, G-15), implementation (plan change log #2) |
| P-10 | Decomposed umlauts in titles (FR-16) | Normalise to FormC before the umlaut mapping | A decomposed `ü` would otherwise become `u` | implementation (plan change log #2) |
| P-11 | Invalid features in the issue duplicate check (FR-18) | Ignored | `feature list` reports them | dev plan (G-11) |
| P-12 | Empty configured git value (FR-19) | Counts as not set | Lets tests hide a global value with an empty local one | dev plan (G-14) |
| P-13 | Pointer when the branch resolves (FR-30) | Not read, no pointer warnings | FR-31's warnings belong to step 2 | implementation (plan change log #7) |
| P-14 | `--phase` parsing (FR-42) | Split at `,`, no trimming, case-sensitive, empty entry unknown; repository checks first | Literal reading of FR-42 | implementation (plan change log #13) |
| P-15 | Warnings of `feature show` (FR-43) | Without `<id>`: resolution warnings passed on; with `<id>`: no resolution | The warnings belong to the resolution `show` performs | implementation (plan change log #14) |
| P-16 | Symbolic links in the file list (FR-44) | Linked subdirectories are not followed | Following them can loop or leave the root | implementation (plan change log #6) |
| P-17 | Names of the shared precondition and the `gh` seam (NFR-6, NFR-8) | `InitializedRepositoryLocator`; `IGitHubIssueReader` / `GhCliIssueReader` on `IExternalCommandRunner` | Resolves I-3 and the open name of NFR-8 | dev plan |
| P-18 | How tests name the requirement they prove (NFR-9) | `[Trait("Requirement", "cli-feature-commands:<ID>")]` | IDs of this spec collide with those of `cli-init-command` | dev plan (C-3) |
| P-19 | AC-26 names only P7 | Also traced to NFR-7 | Link an AC to a requirement | dev plan (G-7) |
| P-20 | Source file exists but cannot be read (FR-9) | `io-error` naming the path | IO failures become `io-error` (init contract) | implementation (plan change log #5) |

## 11. Implementation notes

As implemented on branch `feature/cli-commands-new` (2026-11-30). Open manual checks (NFR-1 on Windows/Linux, NFR-2),
the deferred review findings, and the notes not acted on (for example empty titles, untrimmed `--source`, a
symlinked feature folder) are listed in `docs/implementation/cli-feature-commands.md` §9.

- **Seams:** `IGitClient` (`GitCliClient`), `IGitHubIssueReader` (`GhCliIssueReader`), the internal
  `IExternalCommandRunner` (`ExternalCommandRunner`, closed stdin; a missing executable becomes the internal
  `ExecutableNotFoundException`, which `GitCliClient` maps to `GitNotFoundException`), `IFileSystem`, and
  `TimeProvider`. FakeItEasy returns `""` for an unconfigured `Task<string?>`, so test fakes configure every git
  member (`FakeGit.InWorkTree`, `FakeGit.DefaultUser`).
- **Shared parts:** `InitializedRepositoryLocator` (FR-1, FR-2), `CurrentFeatureResolver` (FR-30, FR-31),
  `FeatureStore` (list, find, create with rollback), `CurrentFeaturePointer`, `FeaturePaths`, `FeatureIds`, `Slugs`,
  `FeatureTitles`, `ShadeKitConfigReader` (FR-20; checks UTF-8 before parsing). `ShadeKitExitCodes.For` maps an error
  to the exit code.
- **Rules in code that are easy to break:** the ID regex ends with `\z`, not `$` (.NET `$` also matches before a final
  `\n`). `FeatureCurrentService`, `FeatureListService`, and `FeatureShowService` each carry their own exception
  mapping (`FileOperationException` → `io-error`, `GitNotFoundException` → `git-not-found`); a shared helper is a
  deferred suggestion.
- **Analyzers:** SonarAnalyzer is a `GlobalPackageReference` in `Directory.Packages.props` and covers every project,
  also new ones; no project adds its own reference. Recorded suppressions: S3871 on `ExecutableNotFoundException`
  (internal, never leaves Core) and CA1720 on `ResolvedBy.Pointer` / `FeatureSetData.Pointer` (JSON name fixed by
  §6.4). `CoreArchitectureTests` guards NFR-6.
- **Test helpers:** `InProcessFeature` (services with real git and file system, `FakeTimeProvider` at 2026-11-29
  14:15 UTC+01:00), `FeatureFixtures` (initialised repository with git user `Jane Doe <jane@example.com>`,
  `WriteFeatureAsync`, `WritePointerAsync`), `FeatureFolders` (feature folders in a `MockFileSystem`),
  `FaultyFileSystem.FailOnWrite`, `FailOnWriteTo`, `FailOnReadOf`, `FailOnReadAndWriteTo`, `FakeIssueReader`,
  `FakeCommandRunner`.
