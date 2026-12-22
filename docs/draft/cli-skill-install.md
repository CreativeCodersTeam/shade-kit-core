# CLI commands `install`, `update`, `uninstall` – copy the embedded skills

| | |
|---|---|
| Status | Draft, 2026-12-21. Rough description, not a spec: no requirement IDs, no acceptance criteria. |
| Basis | Option 1 in `reports/Verteilungswege für Shade Kit Skills.md`: skills embedded in the CLI, written by `shade-kit install` |
| Labels | **Decided**: answered by the maintainer on 2026-12-21. **FACT**: checked in the code or in `docs/agent-capabilities.md`. **Proposed**: suggested here, to be confirmed in the spec. |

## 1. Idea

The `shade-kit` CLI carries the skills as embedded resources and copies them into the user-level skill folders of the
agents. Before a skill is written, it runs through a transformation pipeline. A manifest records for
every skill which agent has it in which directory, with its version and hash.

Skills and CLI contract then come from the same build. Installing needs no network, no Node, and no agent CLI, and
Google Antigravity needs no git ref to get the matching version.

The price: SHADE Kit maintains the agent paths itself, and a fix in a skill needs a CLI release.

## 2. Commands

| Command | What it does |
|---|---|
| `shade-kit install --agent <a>[,<a>…]` | Writes all embedded skills to the folders of the named agents (`claude`, `copilot`, `codex`, `antigravity`). Can run again; it then brings these folders up to date. |
| `shade-kit update` | Brings the skills of every agent in the manifest to the running CLI: rewrites changed skills, moves them when the folder of an agent has changed, and removes skills the CLI no longer ships. |
| `shade-kit uninstall --agent <a>[,<a>…]` | Removes the installed skills of the named agents. |

- `--agent` is required for `install` and `uninstall`; there is no agent detection. **Decided.** Without it the command
  ends as a usage error (exit code 2). The comma-separated list follows `feature list --phase`. **Proposed.**
- `update` takes no `--agent`: the manifest knows the agents. **Proposed.**
- All three support `--json` (one envelope on stdout) and `--force` (section 6), and work outside a git repository, like
  `version`. **Proposed.**
- All skills under `skills/` are shipped, including those that are still skeletons (today `shade-kit-plan`,
  `shade-kit-implement`, `shade-kit-done`, and `shade-kit-diagnose-bug`). **Decided.**
- Skills are only written by these commands, never as a side effect of another command.

## 3. Target folders

Three folders, **Decided**. Which agents read them is **FACT** (`docs/agent-capabilities.md`, row 2):

| Target | Folder | Written for `--agent` |
|---|---|---|
| `claude` | `~/.claude/skills/` | `claude` |
| `agents` | `~/.agents/skills/` | `copilot`, `codex` |
| `gemini` | `~/.gemini/config/skills/` | `antigravity` |

- Copilot CLI and Codex CLI share one folder, so they always get the same text.
- `antigravity` needs only the `gemini` folder: the App, the CLI, and the standalone IDE all read it, and the App and
  CLI prefer it over `~/.agents/skills/` (**FACT**).
- Skills are copied, not linked, which avoids the symlink problems on Windows that the report describes.
- `~` is the user profile folder of the operating system. That the agents use the same place on Windows is
  **unverified**.
- This table is part of the CLI and can change between two versions. Where a skill lies today is therefore read from
  the manifest, never derived from this table (sections 4 and 6).

## 4. Procedure

`install` and `update` work in two stages. Nothing is written until every target has been checked.

**Plan**

1. Determine the agents: from `--agent`, or from the manifest for `update`. The target table of the running CLI gives
   the **new** directory of each skill, the manifest the **recorded** one.
2. Read the embedded skills.
3. Run the pipeline for each target and compute the hash of each result, in memory.
4. Compare the result, the files on disk, and the manifest:

   | On disk | Action |
   |---|---|
   | Skill folder missing | create |
   | Same as the new result | leave the files, update the manifest entry |
   | Same as the manifest hash, new result differs | replace |
   | In the manifest, but no longer shipped, and unchanged | remove |
   | Recorded directory of an agent differs from its new one, and unchanged | move (see below) |
   | Differs from both the new result and the manifest hash | **conflict**: changed by hand |
   | Folder exists without a manifest entry and differs from the new result | **conflict**: not installed by this CLI |

5. On any conflict without `--force`: stop, list all conflicts, write nothing.

**Write**

6. Write, replace, move, and remove the skill folders.
7. Save the manifest after each change to a skill folder, so an interrupted run leaves few differences. **Proposed.**
8. Report per directory, with its agents and skills: `created`, `updated`, `unchanged`, `moved`, or `removed`.

There is no rollback, as with `init`; the next run completes the rest. A skill that was only half written then shows up
as a conflict and needs `--force`.

**Changed folder of an agent** (**Proposed**)

When a CLI version uses another folder for an agent, `update` (or `install` for this agent) moves its skills:

1. Write the skill to the new directory and record it there for the agent.
2. Remove the agent from the entry of the recorded directory.
3. Delete the files in the recorded directory only when no other agent is left in that entry. If, for example, only
   Copilot CLI gets its own folder, `~/.agents/skills/` stays in place for Codex CLI.

Both directories are checked in the plan stage: a skill changed by hand in the recorded directory, or a foreign skill
folder in the new one, is a conflict. With `--force`, the changes are not carried over: the skill in the recorded
directory is deleted, or rewritten if another agent still uses it. Going back to an older CLI works the same way in the
other direction, as long as that CLI can read the manifest.

**`uninstall`** uses the same two stages. It takes the directories from the manifest, so it also finds skills in a
folder the running CLI no longer uses. It removes the agent from the entries and deletes the files only when no other
agent is left there, for example in the shared folder `~/.agents/skills/`.

## 5. Transformation

The pipeline is an ordered chain of steps in the CLI code. Users cannot configure it, so the same CLI version always
produces the same files. **Decided.**

- **Input:** the skill name, its files, the target, and the CLI version. **Output:** the files to write.
- A step can edit a file, add one, or leave one out. It touches no disk, so it can be tested without a file system.
- A step decides by **target**, not by agent, because `agents` serves two agents.
- The first version can ship with an empty pipeline, which copies the skills unchanged.

Possible later steps:

- add agent-specific frontmatter, or a file such as Codex's `agents/openai.yaml`;
- keep only the "Agent-specific notes (P8)" that apply to the target;
- replace placeholders, for example with the CLI version.

Rules for every step (**Proposed**):

- The skill name, the folder name, and the start-check block stay unchanged. A test checks this on the pipeline output.
- `skills/` stays the only source (P8); transformed copies are never checked in.
- Text files are written as UTF-8 with LF on every platform.

## 6. Manifest

One file at user level, `~/.shade-kit/skills-manifest.json`. **Decided.** The field names are **Proposed**:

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

- **`agents`** at the top lists the agents the skills were installed for. `update` works through this list, so a skill
  that is new in a CLI version also reaches all of them.
- **`skills`** has one entry per skill and directory. **`directory`** is where the skill really lies, and the
  **`agents`** of the entry are the agents it lies there for. That both are stored for every skill is **Decided**: it
  lets a later version find and move the skills when the folder of an agent changes.
- `directory` is the absolute path in the form of the operating system. An agent is in at most one entry per skill,
  except while a move is not finished. **Proposed.**
- **`version`** is the version of the CLI that installed the skill, **Decided**. The skills have no version of their own
  (**FACT**: their frontmatter holds only `name` and `description`). When a new CLI ships a skill unchanged, only the
  version in the manifest moves on.
- **`hash`** is a SHA-256 over the paths and contents of the skill's files, in a fixed order, **after** the
  transformation. It shows changes made by hand. The hash, not the version, decides whether a skill is rewritten, so
  development builds with the same version work too.
- **`files`** lists what was written. Other files in the folder (for example `.DS_Store`) are not part of the hash and
  are never deleted.

**Protection of changes**

- A skill changed by hand stops the whole run before the first write, for all targets. `--force` overwrites it, without
  a backup. **Decided** (the missing backup: **Proposed**).
- `uninstall` treats a changed skill the same way. **Proposed.**
- The commands only touch `shade-kit-*` folders. This also holds for a `directory` from the manifest: its last part must
  be the name of the skill; otherwise the manifest counts as invalid. A `shade-kit-*` folder that is a symbolic link
  counts as not installed by this CLI. **Proposed.**
- A manifest that cannot be read stops the command with an error; it is never replaced silently. **Proposed.**

## 7. Fit with the code

- **Embedding:** `skills/**` becomes embedded resources of the Core project with their own prefix, for example
  `ShadeKit.Skills/`, like `ShadeKit.Templates/` today. A trial build with .NET 10 on macOS embedded all skills from
  outside the project folder and kept their subfolders (**FACT**). `EmbeddedTemplateSource` shows the one Windows
  detail: `\` in resource names.
- **New parts in Core:** a skill source (like `ITemplateSource`), the target table, the pipeline, the manifest store,
  and one service per command that returns an `Envelope<T>`.
- **File access:** `RepositoryFiles` already offers the operations needed below one root folder, including the check for
  links that lead outside. Its name and messages speak of a repository, so the spec decides whether to generalise it.
- **New codes**, for example `skill-modified`, `skill-not-managed`, and `manifest-invalid`, all with exit code 1.
- **`CliContract.Current` stays `1`:** the commands are new, and no skill calls them.
- **Tests:** pipeline and planning as unit tests; the commands as integration tests against a temporary user folder,
  never the real one. The user folder therefore needs its own seam. A changed target table is tested with a manifest
  that names other directories than the current table.

## 8. What this changes in existing documents

- Concept §3.1: `install` no longer says "for the detected agents" or "through each agent's own plugin/marketplace
  CLI"; `uninstall` is added.
- Concept §8 and §9: the plugin mechanism (**Proposed**) and the download from the release tag (**Proposed**) are
  replaced; the two open points on how `install` works and on Antigravity's git ref are resolved.
- `docs/work-packages.md`: C2 (agent plugins) is no longer needed for `install`; C3 and C4 change their scope and lose
  that dependency.
- `CLAUDE.md`: "No build step reads them" is no longer true for the skills. README: the command table.

## 9. Open points for the spec

- Does Claude Code also read `~/.agents/skills/`? Not documented; if it does, skills would appear twice. Needs a local
  test.
- User folders on Windows, and whether to honour variables that move an agent's configuration folder.
- Whether the mismatch message of the start check should name `shade-kit update` (spec `skill-start-check` left this
  open).
