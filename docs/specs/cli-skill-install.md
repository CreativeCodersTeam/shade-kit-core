# CLI commands `shade-kit install`, `update`, `uninstall` — install the skills for the agents

## 1. Summary

The `shade-kit` CLI carries the SHADE Kit skills as embedded resources. `shade-kit install --agent <a>[,<a>…]` copies
them into the user-level skill folders of the named agents, `shade-kit update` brings every installed agent to the
running CLI, and `shade-kit uninstall --agent <a>[,<a>…]` removes them. A manifest in the user folder records which
skill lies where, for which agents, with its version and hash. A skill that was changed by hand, or that the CLI did
not install, is never overwritten or deleted without `--force`.

## 2. Goals / Non-Goals

**Goals**

- Skills and CLI contract come from the same build. Installing needs no network, no Node, and no agent CLI.
- All four supported agents are served: Claude Code, GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity.
- A human's changes are protected: a run either checks everything and then writes, or lists all conflicts and writes
  nothing.
- A later CLI version can change the folder of an agent, add a skill, or drop one, and `update` follows.
- The skills can be adapted per target later, without a second skill source (P8).

**Non-Goals**

- No agent detection: the human names the agents.
- No plugin or marketplace mechanism, no download, no links to the skill files.
- No transformation step yet: the first version writes the skills unchanged.
- No installation into a repository, and no installation as a side effect of another command.
- No backup, no rollback, and no lock against two runs at the same time (§7).
- No git side effects (P7).

## 3. Context

- **Agent facts** (`docs/agent-capabilities.md`, row 2, checked 2026-12-06 and 2026-12-21): Claude Code reads
  `~/.claude/skills/`; Copilot CLI and Codex CLI both read `~/.agents/skills/`; the App, the CLI, and the standalone IDE
  of Google Antigravity all read `~/.gemini/config/skills/`.
- **Skills:** every skill is a folder `skills/<skill-name>/` with a `SKILL.md`; the folder name equals the `name` in
  the frontmatter and starts with `shade-kit-`. A skill has no version of its own.
- **Replaced plans:** concept §8 proposed the plugin mechanism of each agent and a download from the release tag. Both
  are replaced by this spec.

**Terms**

| Term | Meaning |
|---|---|
| agent | `claude`, `copilot`, `codex`, or `antigravity` |
| target | A skills folder the CLI writes, and the unit the transformation decides by: `claude`, `agents`, or `gemini` |
| skills folder | The folder that holds the skill folders, for example `~/.agents/skills` |
| skill folder | `<skills folder>/<skill name>` |
| user folder | The profile folder of the user as .NET reports it, written `~` here |
| entry | What the manifest records for one skill in one skill folder (§5.3) |
| new folder | The skill folder that the target table of the running CLI (FR-7) gives for an agent |
| recorded folder | The skill folder an entry names |
| result | The files of a skill after the transformation for a target |
| extra file | A file in a skill folder that is neither in the entry nor in the result |

## 4. Functional Requirements

### 4.1 Shipped skills and transformation

- **FR-1** The Core assembly embeds every file below `skills/<skill-name>/`, for every skill, including the skeletons,
  byte for byte and with its subfolders. Hidden files and folders (name starts with `.`, for example `.DS_Store`) are not
  embedded. Paths inside a skill use `/` on every platform. The skills and the files of a skill are in ordinal order.
- **FR-2** Every skill runs through a transformation pipeline before it is hashed, compared, or written. The pipeline
  is an ordered chain of steps; each step receives the files the previous one returned. A step knows the skill name,
  the files, the target, and the CLI version, and returns the files to write: it can change, add, or leave out a file.
  It decides by target, not by agent, because `agents` serves two agents. Steps are part of the CLI code and cannot be
  configured, and neither a step nor the pipeline touches the disk. The same CLI version therefore always produces the
  same files.
- **FR-3** For every shipped skill and every target, the pipeline keeps the skill name, the folder name, and the
  start-check block (spec `skill-start-check`), and its text files are UTF-8 without BOM and with LF. A step cannot
  change the skill name, because it returns only files. Tests check the rest on the pipeline output.
- **FR-4** The shipped pipeline has no steps and returns the skills unchanged.

### 4.2 Commands

- **FR-5** `install` and `uninstall` require `--agent` with a comma-separated list of agents. The list is read like
  `feature list --phase`: it is split at every comma, entries are compared ordinally and not trimmed, an empty entry is
  unknown, and an agent named more than once counts once. The list is the only form for several agents: repeating the
  option is a usage error. A missing `--agent`, an unknown agent, an unknown option, or a
  positional argument is a `usage-error` (exit 2), and nothing is written. `update` has no `--agent`.
- **FR-6** All three commands have `--json` and `--force`, ask no questions, and work inside and outside a git
  repository; they do not run git. With `--json`, stdout holds exactly one envelope. Without it, the command prints one
  heading per skills folder with its agents and one line per skill with its result, then the warnings and the error, in
  the form of `init`.
- **FR-7** The target table of the running CLI is:

  | Target | Skills folder | Agents |
  |---|---|---|
  | `claude` | `~/.claude/skills` | `claude` |
  | `agents` | `~/.agents/skills` | `copilot`, `codex` |
  | `gemini` | `~/.gemini/config/skills` | `antigravity` |

  Copilot and Codex share one copy. The table can change between CLI versions, so where a skill lies today is read from
  the manifest, never derived from the table. Environment variables that move the configuration folder of an agent, such
  as `CLAUDE_CONFIG_DIR`, are ignored.
- **FR-8** When the user folder cannot be determined (.NET returns an empty path or `/`), the command fails with
  `io-error`, and nothing is written.
- **FR-9** `install` works for the named agents: it writes every shipped skill to their new folders, moves skills that
  are recorded for them in another folder (FR-17), and removes skills that are recorded for them and no longer shipped.
  It never works for agents that are not named, except that agents that share a skills folder share its files. Running it
  again leaves equal skills alone and replaces outdated ones.
- **FR-10** `update` does the same for every agent in the top-level `agents` of the manifest, so a skill that is new in
  the CLI reaches all of them.
- **FR-11** `uninstall` works for the named agents on the recorded folders only, so it also finds skills in folders the
  running CLI no longer uses. It deletes files only when no other agent is left in the entry. After the last
  `uninstall` a manifest with empty `agents` and `skills` stays.
- **FR-12** When nothing is installed (there is no manifest, its `agents` is empty, or it holds none of the named
  agents), `update` and `uninstall` succeed with empty `directories` and the warning `nothing-installed`, and write
  nothing. When only some of the agents named for `uninstall` are installed, those are uninstalled, and one
  `nothing-installed` warning names the others.

### 4.3 Plan

- **FR-13** Every run has two stages: it plans all skill folders of all agents, and only then writes. The order of the
  checks is: arguments (FR-5), user folder (FR-8), manifest (FR-24), nothing installed (FR-12), conflicts (FR-18). A
  failed check leaves the file system unchanged.
- **FR-14** Only folders whose name is that of a skill (`shade-kit-*`) are touched, and only those that belong to a
  shipped skill or to an entry. A skills folder itself, or a folder above it such as `~/.claude`, may be a symbolic
  link; the link is followed (FR-29).
- **FR-15** The plan gives each skill folder it works on one of these states. The first match counts:

  | State | Condition |
  |---|---|
  | `missing` | Nothing exists at the path, or it is a folder without any file or link in it |
  | `foreign` | The path is a symbolic link or a file, also when there is an entry for it |
  | `current` | Every file of the result is there with the same bytes, and no file of the entry that the result does not have is left |
  | `recorded` | There is an entry, and its files on disk give the hash of the entry |
  | `modified` | There is an entry, and none of the above holds |
  | `missing` | There is no entry, and no path of the result is taken: nothing stands at or above any of them inside the folder |
  | `foreign` | There is no entry |

  Extra files do not change the state. A folder without an entry that holds nothing else, for example a `.DS_Store` that
  stayed after `uninstall`, is therefore `missing`: `install` writes the skill without `--force` and keeps these files.
  In `current`, a link at or above the path of an old file counts as that file being left. A file of the skill that is a
  symbolic link, or that lies below a symbolic link inside the skill folder, does not count as the same file. The result
  for a folder is the one for the target of the agents that use it, before the run for a recorded folder and after the
  run for a new folder; when these agents belong to different targets, it is the target of the first agent in ordinal
  order. A skill that is no longer shipped has no result, so `current` does not apply.
- **FR-16** The run follows the action table of §5.1. Both the new folder and the recorded folders of an agent are
  checked. Whether a skill is rewritten depends on its content, never on its version: when the content is equal, only the
  entry moves on to the running CLI version.
- **FR-17** When the new folder of an agent differs from its recorded folder, the skill moves: it is written to the new
  folder and recorded there, then the agent is taken out of the entry of the recorded folder, and the files there are
  deleted only when no agent is left in that entry. The same happens for a move that an earlier run left unfinished.
- **FR-18** Without `--force`, one conflict in any skill folder stops the whole run before the first write, for all
  agents. The command fails with the error `skill-conflict` (exit 1), whose message names the number of conflicts and
  `--force`, and `data` is `null`. Each conflict is one warning with the full path of the skill folder in its message:
  `skill-modified` for a skill that was changed by hand, `skill-not-managed` for a skill folder in the state `foreign`.
  The warnings are ordered by path and hold only the conflicts.
- **FR-19** A new file of a skill can meet an extra file at its path. When a skill folder in the state `recorded` must
  be rewritten and holds a different file, or a link, at or above the path of a file that is new in the result, this is
  a conflict `skill-modified`. A file with the same bytes at the path itself is no conflict.
- **FR-20** `--force` carries out the actions of §5.1 for conflicts, without a backup. A symbolic link or a file in the
  place of a skill folder is removed itself; the target of the link is never touched. The same applies to a symbolic
  link inside the skill folder that stands at, or above, the path of a file of the skill, and to a file that stands
  above such a path. When files are only deleted, nothing needs the path of a file that stands above, so such a file is
  kept (FR-21). `--force` never overrides `manifest-invalid`, `usage-error`, or `io-error`.
- **FR-21** Extra files are never deleted, also not with `--force`, unless a file of the skill needs their path. A skill
  folder and its subfolders are deleted only when they are empty. A skills folder is never deleted.

- **FR-29** Before planning, the symbolic links in the path of every skills folder are resolved, for the new folders and
  for the recorded ones. The skill folder itself is not resolved, so a linked skill folder stays `foreign` (FR-15).
  Every part of the path that exists gets its spelling from the disk, so on a volume that ignores case, two spellings of
  one folder (`~/.Agents` and `~/.agents`) are one path. A part keeps the given spelling when it does not exist, or when
  the folder above it may be entered but not listed. The run compares, writes, reports, and records only resolved paths.
  Two skills folders that lead to the same place (for example `~/.claude/skills` → `~/.agents/skills`) are therefore one
  folder shared by the agents of both, and the files stay until the last of these agents is gone. When recorded folders
  of a skill become the same folder this way, their entries are merged: the merged entry has the agents of all of them,
  and the version, hash, and files of the entry that already named the resolved path, otherwise of the first one by
  `directory`. When a link is removed later, the new folder differs from the recorded one, and the skill moves (FR-17).

### 4.4 Write

- **FR-22** Every file, including the manifest, is replaced atomically: the content is written to a temporary file in
  the same folder, which is then renamed over the target. A temporary file is deleted when writing it fails. Within a
  skill, all files of the result are written first; files of the entry that the result no longer has are deleted last.
  Windows refuses to replace or delete a read-only file, so there the CLI first clears this attribute of a regular file.
  It never does so for a link.
- **FR-23** The manifest is saved after each change to a skill folder, and at the end when only entries changed. An
  agent enters the top-level `agents` with the first save of `install`, and leaves it with the last save of
  `uninstall`. When nothing changed, the manifest is not written.
- **FR-24** A manifest that cannot be read is an `io-error`; one that breaks a rule of §5.3 is `manifest-invalid`, and
  the message names the file and the reason. Such a manifest is never replaced, also not with `--force`.
- **FR-25** A failed read or write ends the command with `io-error` naming the path. Changes made before stay: there is
  no rollback, as with `init`. Running the command again with the same CLI version completes the rest. However, a
  skill can need `--force`:
  - at once, when the run was interrupted between two of its files;
  - when a newer CLI version runs next, and the files of the skill were written, but not recorded in the manifest;
  - at once, when its files were deleted, but its entry was not, and an extra file is left in its folder.

  Such a skill shows up as `skill-modified`, or as `skill-not-managed` when it has no entry.

### 4.5 Contract and documents

- **FR-26** `CliContract.Current` stays `1`: the commands are new, and no skill calls them.
- **FR-27** The start-check block names `shade-kit update` where it tells the human to update the skills (spec
  `skill-start-check` §5.1 and every skill). README.md, `PACKAGE.md`, CLAUDE.md, the concept, and
  `docs/work-packages.md` describe the commands and no longer the plugin mechanism for `install`.
- **FR-28** No test touches the real user folder. The user folder has its own seam (`IUserFolder`). Tests that run the
  CLI as a child process and write run only on Linux and macOS, with `HOME` set to a temporary folder; on Windows .NET
  ignores `HOME` and `USERPROFILE`, so they are skipped there.

## 5. Design / Data / API

```text
shade-kit install --agent <a>[,<a>…] [--force] [--json]
shade-kit update [--force] [--json]
shade-kit uninstall --agent <a>[,<a>…] [--force] [--json]
```

### 5.1 Action table

For each skill, the run first works out which agents use which folder afterwards. Then each skill folder falls under
exactly one of the tables below. "Conflict" means: stop without `--force` (FR-18); the last two columns say what
`--force` does and which result it reports. `created`, `updated`, `unchanged`, and `removed` are the values of §5.2.

**A. The folder is the new folder of an agent the run works for, and the skill is shipped** (`install`, `update`)

| State | Action | Result | With `--force` | Result |
|---|---|---|---|---|
| `missing` | write the files, set the entry | `created` | same | `created` |
| `current` | leave the files, set the entry | `unchanged` | same | `unchanged` |
| `recorded` | replace the files, set the entry | `updated` | same | `updated` |
| `recorded`, with a different extra file at the path of a new file (FR-19) | conflict `skill-modified` | — | overwrite that file too | `updated` |
| `modified` | conflict `skill-modified` | — | overwrite the files of the result, delete the other files of the entry, set the entry | `updated` |
| `foreign`, a folder | conflict `skill-not-managed` | — | overwrite the files of the result, keep all others, set the entry | `updated` |
| `foreign`, a link or a file | conflict `skill-not-managed` | — | remove the link or file, write the files, set the entry | `updated` |

"Set the entry" adds the agents to it and records the running CLI version, the hash, and the files of the result. A
folder without an entry whose files are `current` is taken over this way. When the skill moved to this folder (FR-17),
the result is:

| The recorded folder afterwards | Result under the new folder |
|---|---|
| no agent is left there, the old copy is deleted | `moved`, whatever the state of the new folder was |
| another agent still uses it, the old copy stays | the result of table A, so `created` when the new folder was `missing` |

**B. The run takes agents out of the entry, and no agent is left** (`uninstall`; a skill no longer shipped; the
recorded folder of a move)

| State | Action | Result | With `--force` | Result |
|---|---|---|---|---|
| `missing` | drop the entry | `removed` | same | `removed` |
| `current`, `recorded` | delete the files of the skill, drop the entry | `removed` | same | `removed` |
| `modified` | conflict `skill-modified` | — | delete the files of the entry, drop the entry | `removed` |
| `foreign` (a link or a file) | conflict `skill-not-managed` | — | remove the link or file, drop the entry | `removed` |

In the state `current`, "the files of the skill" are the files of the result, otherwise the files of the entry. For
the recorded folder of a move, the result `removed` is not reported; the skill is reported once, as `moved`.

**C. The run takes agents out of the entry, and another agent is left**

| State | Action | Result | With `--force` | Result |
|---|---|---|---|---|
| `missing`, `current`, `recorded` | leave the files, take the agents out | `unchanged` | same | `unchanged` |
| `modified`, `foreign`: recorded folder of a move | conflict | — | rewrite the skill as in table A for the agents that are left | `updated` |
| `modified`, `foreign`: `uninstall`, or no longer shipped | conflict | — | leave the files, take the agents out | `unchanged` |

When the agents that are left belong to different targets, the rewritten files are those for the target of the first of
them in ordinal order.

### 5.2 Result data

The three commands share one shape:

```json
{
  "version": "1.2.0",
  "directories": [
    {
      "directory": "/Users/me/.agents/skills",
      "agents": ["codex", "copilot"],
      "skills": [
        { "name": "shade-kit-checklist", "result": "unchanged" },
        { "name": "shade-kit-new", "result": "updated" }
      ]
    }
  ]
}
```

- `version` is the version of the running CLI, as `shade-kit version` reports it.
- `directory` is the absolute path of a skills folder in the form of the operating system, with links resolved (FR-29).
- `agents` and `result` describe the state after the run. `agents` are the agents that still use the folder, and is
  empty when none is left.
- `result` is one of `created`, `updated`, `unchanged`, `moved`, `removed` (§5.1). A file kept for another agent is
  `unchanged`.
- Only skills folders with at least one skill the run worked on are listed. The recorded folder of a finished move is not
  listed for that skill, because the skill is reported once, as `moved`. Directories, agents, and skills are in
  ordinal order.

### 5.3 Manifest

`~/.shade-kit/skills-manifest.json`, UTF-8 without BOM, indented, with LF:

```json
{
  "schemaVersion": 1,
  "agents": ["claude", "codex", "copilot"],
  "skills": {
    "shade-kit-new": [
      {
        "directory": "/Users/me/.agents/skills/shade-kit-new",
        "agents": ["codex", "copilot"],
        "version": "1.2.0",
        "hash": "sha256:9f2c…",
        "files": ["SKILL.md"]
      },
      {
        "directory": "/Users/me/.claude/skills/shade-kit-new",
        "agents": ["claude"],
        "version": "1.2.0",
        "hash": "sha256:41d7…",
        "files": ["SKILL.md"]
      }
    ]
  }
}
```

| Field | Meaning | Valid when |
|---|---|---|
| `schemaVersion` | Version of the format | the integer `1` |
| `agents` | The agents the skills were installed for | an array of known agents |
| `skills` | The entries per skill | an object; every name is `shade-kit-` followed by lower-case letters a-z, digits, and hyphens only |
| `directory` | The skill folder, with the links above it resolved (FR-29) | an absolute path whose last part is exactly the skill name, also in case; unique within the skill |
| `agents` (entry) | The agents the skill lies there for | not empty, known, and all in the top-level `agents` |
| `version` | The version of the CLI that installed the skill | a string that is not empty |
| `hash` | The hash of the files after the transformation | `sha256:` and 64 lowercase hexadecimal digits |
| `files` | The files that were written | not empty; relative paths with `/`, without empty, `.`, or `..` parts |

- All fields are required. The file must be valid UTF-8 and valid JSON with an object as value. Unknown fields are
  ignored and are lost with the next save.
- Skills, entries (by `directory`), agents, and files are written in ordinal order.
- An agent is in at most one entry per skill, except while a move is not finished. Two entries that name the same agent
  are therefore valid.
- On Windows, paths are compared case-insensitively, on every other system case-sensitively.
- **Hash:** SHA-256 over the files in ordinal order of their relative paths. Each file contributes its path in UTF-8, one
  zero byte, the length of its content as a 64-bit big-endian integer, and its content.

### 5.4 Codes

| Code | Kind | Exit | When |
|---|---|---|---|
| `skill-conflict` (new) | error | 1 | FR-18 |
| `manifest-invalid` (new) | error | 1 | FR-24 |
| `skill-modified` (new) | warning, with `skill-conflict` | 1 | FR-18, FR-19 |
| `skill-not-managed` (new) | warning, with `skill-conflict` | 1 | FR-18 |
| `nothing-installed` (new) | warning | 0 | FR-12 |
| `io-error` | error | 1 | FR-8, FR-24, FR-25 |
| `usage-error` | error | 2 | FR-5 |

### 5.5 Units

Core has the namespace `CreativeCoders.ShadeKit.Core.Skills` with the subfolders `Manifest/`, `Planning/`, and
`Transformation/`; the CLI has the folders `Install/`, `Update/`, and `Uninstall/`.

| Unit | Responsibility |
|---|---|
| `ISkillSource`, `EmbeddedSkillSource`, `ShippedSkill` | The embedded skills (resource prefix `ShadeKit.Skills/`) |
| `SkillTarget` | The targets |
| `ISkillTransformation`, `SkillPipeline` | The transformation (FR-2 to FR-4) |
| `SkillManifest`, `SkillManifestStore` | The manifest and its validation |
| `SkillFiles` | File access below one root: a skills folder or `~/.shade-kit`. `RepositoryFiles` stays unchanged |
| `SkillFolderResolver` | Resolves the links and the spelling in the path of a skills folder (FR-29) |
| `SkillPlanner` | Pure: turns the disk state, the results, the manifest, and the targets into actions or conflicts |
| `SkillPlanExecutor` | Carries out a plan and saves the manifest |
| `SkillRunner` | What the three services share: the checks of FR-13, the plan, its execution, and the envelope |
| `ISkillInstallService`, `ISkillUpdateService`, `ISkillUninstallService` and their classes | Check the arguments and choose the agents |
| `IUserFolder`, `UserFolder` | The user folder |

## 6. Acceptance Criteria

- **AC-1** (FR-1) Every skill under `skills/`, including the skeletons, is embedded in the CLI, byte for byte.
- **AC-2** (FR-5, FR-7, FR-9) `install --agent a[,b]` writes all skills to the folder of each named agent; Copilot and
  Codex share one copy.
- **AC-3** (FR-5) A missing or unknown agent is a usage error (exit 2), and nothing is written.
- **AC-4** (FR-9, FR-16) Running `install` again leaves equal skills alone and replaces outdated ones.
- **AC-5** (FR-10) `update` covers every agent in the manifest: it rewrites changed skills, adds new ones, and removes
  skills that are no longer shipped.
- **AC-6** (FR-17) When the folder of an agent changes between CLI versions, its skills move; the old copy stays while
  another agent uses it.
- **AC-7** (FR-11) `uninstall` takes the folders from the manifest and deletes files only when no agent is left.
- **AC-8** (FR-13, FR-18, FR-19) A skill that was changed by hand, or that is foreign, stops the whole run before the
  first write, and all conflicts are listed.
- **AC-9** (FR-20) `--force` overwrites conflicts, without a backup.
- **AC-10** (FR-23, §5.3) The manifest has the described shape, its hashes are taken after the transformation, and it is
  saved after each skill change.
- **AC-11** (FR-24) An unreadable or invalid manifest is an error and is never replaced, also not with `--force`.
- **AC-12** (FR-14, FR-15, FR-21) Only `shade-kit-*` folders are touched, extra files are kept, and a skill folder that
  is a symbolic link counts as foreign.
- **AC-13** (FR-2 to FR-4) The pipeline is ordered, decides by target, uses no disk, and keeps the skill name, the
  folder, and the start-check block; its output is UTF-8 without BOM and with LF.
- **AC-14** (FR-6) All three commands support `--json` (exactly one envelope) and text, and work outside a git
  repository.
- **AC-15** (FR-26, FR-27) `CliContract.Current` stays `1`; the concept, the work packages, README.md, `PACKAGE.md`,
  CLAUDE.md, and the start-check block are updated.
- **AC-16** (FR-8, FR-22, FR-25) An IO failure gives `io-error`; a later run completes the rest, without a rollback.
- **AC-17** (FR-12) `update` and `uninstall` with nothing installed end with exit code 0 and the warning
  `nothing-installed`.
- **AC-18** (FR-28) No test touches the real user folder.
- **AC-19** (FR-29) Two skills folders that lead to the same place through a link are one shared folder: uninstalling the
  agent of one keeps the files for the agent of the other.

## 7. Known limits and open points

- There is no lock: two runs at the same time, or a change by hand between the plan and the write, can lose changes.
- Unverified: whether Claude Code also reads `~/.agents/skills/`. If it does, its skills appear twice when Claude Code
  and Copilot CLI or Codex CLI are both installed.
- Unverified: whether the agents use the same folders on Windows.
- An agent whose configuration folder was moved with an environment variable does not find the skills (FR-7).
- When agents of different targets share one folder through a link (FR-29), they get the same files, those for the target
  of the first agent in ordinal order. This makes a difference only once the pipeline has steps.
- A folder that holds files at the path of a file of the skill is not replaced, also not with `--force`; the run ends
  with `io-error`.
- When a CLI version turns a file of a skill into a folder of the same name, `update` reports `skill-modified` and needs
  `--force`, because new files are written before old ones are deleted (FR-22); when it turns a folder into a file, the
  run ends with `io-error`. No skill does this today.
- When a CLI version changes only the case of a file name in a skill (`skill.md` → `SKILL.md`), Windows and the default
  macOS volume take both names for the same file, and deleting the old one (FR-22) would delete the new one. No skill
  does this today.
- The links of all recorded skills folders are resolved in every run (FR-29). A link loop, or a folder without access, on
  the way to the folder of one agent therefore stops a run for another agent with `io-error`.
- Two spellings of one folder count as two folders when the folder above may not be listed, and for a Windows short name
  such as `RUNNER~1` (FR-29). `update` can then report a skill as `moved` and delete its files, and `uninstall` can
  delete files that another agent still uses. Running `install` or `update` again writes them again. Only unchanged
  skill files are affected.
- A run that is killed can leave a temporary file. It is an extra file from then on and is not deleted.
- An older CLI can read the manifest of a newer one only while the format and the agents in it are known to it;
  otherwise it reports `manifest-invalid`.

## 8. Decisions Log

Origin "user": decided or confirmed by the maintainer.

| ID | Question | Decision | Rejected alternative | Origin |
|---|---|---|---|---|
| D-2 | Behavior source | This spec; the draft is deleted | Keep the draft next to it: two sources that drift apart | user |
| D-3 | `update` / `uninstall` with nothing installed | Success with `nothing-installed` | An error: a script that cleans up would fail for a state that is already reached | user |
| D-4 | Environment variables that move an agent's folder | Ignored | Follow them: their effect on skill loading is not verified | user |
| D-5 | Start-check block | Names `shade-kit update` | Name no command: the reason, no such command, is gone | user |
| D-6 | Place of the code | `Core/Skills/` with subfolders; one CLI folder per command | A new project: Core holds all logic | user |
| D-7 | File access | New class `SkillFiles`; its root is the skills folder, so `~/.claude` may be a link | Generalise `RepositoryFiles`: many callers, and its messages speak of a repository | user |
| D-8 | Shared logic | A pure planner and one executor | Each service compares and writes itself: three copies of the rules | user |
| D-9 | Names | Prefix `Skill` (§5.5) | Command names such as `InstallService` | user |
| D-10 | Conflicts in the envelope | One error, one warning per conflict; the envelope type is unchanged | A list in `data`: a failed envelope has no data | user |
| D-11 | Result data | Grouped by skills folder, one shape for all three commands | A flat list of skills | user |
| D-12 | Text output | Every skill, one heading per folder | Only counts | user |
| D-13 | Interrupted writes | Every file is replaced atomically | Write in place: a half-written file shows up as a conflict | user |
| D-14 | `--force` on a linked skill folder | Replaces the link itself | Write through the link: changes files elsewhere, for example a checkout | user |
| D-15 | A new file meets a different file of the human | Conflict `skill-modified` | Overwrite it silently | user |
| D-16 | No user folder | `io-error` | A code of its own for a rare case | user |
| D-17 | End-to-end tests | In-process on a temporary user folder; child processes that write only on Linux and macOS | Child processes everywhere: on Windows they would write to the real user folder | user |
| D-18 | Manifest after the last `uninstall` | Stays, empty | Delete it | user |
| D-19 | Packages | None added, removed, or upgraded | — | user |
| D-20 | `agents` and `result` for shared and moved folders | The state after the run | What the command did for the named agents: hides that the files are still there | user |
| D-21 | Skill folder without any file | Counts as `missing` | A conflict: there is nothing to protect, and an interrupted run can leave such a folder | user |
| D-22 | `uninstall` of a changed skill that stays for another agent | A conflict like any other; `--force` leaves the files | Let it pass: "changed skills stop `uninstall`" would get an exception | user |
| D-23 | Skill that equals the shipped one but not the manifest hash | Not a conflict, also for `uninstall` | A conflict: an interrupted run would then need `--force` | user |
| D-24 | Links inside a skill folder | Never followed; the file counts as changed | Follow them: writes and deletes outside the skill folder | user |
| D-25 | Leftover file of the entry next to otherwise current files | `modified`, or `recorded` when the hash fits | Delete it: a change by hand in it cannot be ruled out | user |
| D-26 | Two skills folders that are the same place through a link | Links are resolved before planning, so both are one shared folder (FR-29) | Treat them as two and name a known limit: uninstalling one agent deletes the skills of the other | user |
| D-27 | Skill folder without an entry that holds only extra files, for example after `uninstall` | Counts as `missing`; `install` writes the skill and keeps the files (FR-15) | A conflict `skill-not-managed`: a `.DS_Store` would block every later `install`, although no file of the skill is in the way | user |
