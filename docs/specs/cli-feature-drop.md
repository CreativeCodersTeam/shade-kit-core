# CLI command `shade-kit feature drop` — delete an unwanted feature

## 1. Summary

`shade-kit feature drop <id>` deletes the folder of an unwanted feature, `.shadekit/features/<id>/`. It deletes nothing
without a confirmation: `--yes` on the command line, or a "yes" of the human at a terminal. When the local pointer
names the dropped feature, the pointer is deleted too. The command never changes git.

## 2. Goals / Non-Goals

**Goals**

- A feature created by mistake, or no longer wanted, can be removed with one command, in every phase.
- An agent cannot delete a feature by accident: without `--yes` a `--json` call only says what would be deleted.
- A broken feature folder (`feature-invalid` in `feature list`) can be removed the same way.
- README, package readme, concept, and CLAUDE.md match this spec.

**Non-Goals**

- No undo and no trash folder. Git restores committed files; files that were never committed are gone.
- No deletion of a branch that names the feature, no commit, no staging (P7).
- No dropping of several features in one call, and no default for `<id>`, also not the current feature.
- No check whether files are committed (decision D-5).
- No changes to the skills in `skills/`; no skill calls `feature drop`.

## 3. Context

- The concept (`docs/shade-kit-initial-concept.md`) §3.1 listed `feature drop <id>` as Proposed; the spec
  `cli-feature-commands` left it out (decision Q-2) because deleting has its own questions. This spec answers them.
- The terms *feature ID*, *pointer*, *current feature*, *ID pattern*, and *valid feature* are those of
  `cli-feature-commands` §3.
- **FACT (verified 2026-12-17, .NET 10 on macOS):** the recursive directory delete of .NET does not follow symbolic
  links. A link below the folder, or a folder that is itself a link, is removed as a link; its target stays.

## 4. Functional Requirements

- **FR-1** FR-1 to FR-6 of `cli-feature-commands` apply: repository checks, `not-initialized` (`config.json` is not
  parsed), `--json` with exactly one envelope, unknown arguments, text output, and the ID pattern (`usage-error`). The
  flag `--yes` can stand anywhere, also before `<id>`.
- **FR-2** `<id>` names the folder `features/<id>/`. The feature can be in any phase, also `done` (decision D-3), and
  does not have to be a valid feature (decision D-13). Without such a folder the command fails with
  `feature-not-found`.
- **FR-3** Every check runs before the confirmation, and the confirmation comes before the first deletion. A failed
  check or a missing confirmation leaves the file system unchanged.
- **FR-4** The deletion is confirmed by `--yes`, or by the answer "yes" to a question on the terminal (decision D-2).
  With `--yes` the command asks nothing.
- **FR-5** The question is asked only without `--json` and only when standard input and standard output are both a
  terminal (decision D-6). It accepts `y` and `n`; its default answer is "no". This is the one exception to NFR-3 of
  `cli-feature-commands` ("No command asks questions or waits for input").
- **FR-6** Without a confirmation, because the question cannot be asked or the answer is "no", the command fails with
  `confirmation-required` (exit 1, decision D-7).
- **FR-7** The question and the `confirmation-required` message name the feature ID, the title and the phase (or that
  the folder holds no valid feature), the folder with the number of its files, and whether it is the current feature.
  Both say that files that are not committed to git cannot be restored (decision D-5). Control characters, text
  direction characters, and line separators in the title and the phase are replaced by spaces, so a title cannot hide
  the question.
- **FR-8** The command deletes `features/<id>/` with everything in it, whether or not it is committed. Symbolic links
  are removed, never followed. Read-only files are deleted too. A path that leads outside the repository through a
  link fails with `io-error`.
- **FR-9** After the folder, the command deletes the pointer when it is valid and names `<id>` (decision D-4). Every
  other pointer, also an invalid one, stays as it is.
- **FR-10** When the dropped feature was the current feature (`cli-feature-commands` FR-30), by branch or by pointer,
  the warning `current-feature-dropped` is added. When the branch named it, the message says that the branch still
  exists. Resolution warnings (`pointer-invalid`, `stale-pointer`) that existed before the run are not passed on.
- **FR-11** When the folder cannot be deleted completely, the command fails with `io-error` naming the path, and the
  pointer stays as it is. Some files may be gone by then; running the command again finishes the deletion, also when
  `feature.json` is already gone (FR-2).
- **FR-12** When the folder is deleted but the pointer cannot be, the command succeeds with `pointerRemoved` `false`
  and the warning `stale-pointer` (decision D-14), as `feature new` does for a failed pointer write.
- **FR-13** The envelope `data` has the fields of §5.2. `title` and `phase` are `null` when the folder held no valid
  feature. `files` lists the files of the folder before the deletion, in the form of `feature show` (FR-44 there).
- **FR-14** The warnings are ordered `current-feature-dropped`, `stale-pointer`.
- **FR-15** Documentation: README.md, `PACKAGE.md`, CLAUDE.md, and concept §3.1 and §4.5 describe the command. The
  sentence "There is no command that removes the pointer" in concept §4.5 is replaced.
- **FR-16** After a "yes" at the terminal the command reads the feature, its files, the pointer, and the branch again,
  because they can have changed while the question was open. FR-2 and FR-9 to FR-13 apply to this second state.

The non-functional requirements of `cli-feature-commands` apply, except NFR-3 for the question of FR-5. The CLI
contract number stays `1`: no existing call changes.

## 5. Design / Data / API

### 5.1 Command

```text
shade-kit feature drop <id> [--yes] [--json]
```

### 5.2 Envelope `data`

```json
{
  "id": "gh-142-login-sso",
  "title": "Login with SSO",
  "phase": "spec",
  "path": ".shadekit/features/gh-142-login-sso",
  "files": [
    ".shadekit/features/gh-142-login-sso/feature.json",
    ".shadekit/features/gh-142-login-sso/request.md"
  ],
  "pointerRemoved": true
}
```

### 5.3 Codes

| Code | Kind | Exit | When |
|---|---|---|---|
| `confirmation-required` (new) | error | 1 | FR-6 |
| `current-feature-dropped` (new) | warning | 0 | FR-10 |
| `feature-not-found` | error | 1 | FR-2 |
| `io-error` | error | 1 | FR-8, FR-11, and an unreadable pointer or `feature.json` |
| `stale-pointer` | warning | 0 | FR-12 |

### 5.4 Confirmation

Core asks through the interface `IConfirmationPrompt` (decisions D-9, D-10). The CLI implements it with
Spectre.Console as `ConsoleConfirmationPrompt`, which answers "no" without asking when there is no terminal.

## 6. Acceptance Criteria

- **AC-1** (FR-2, FR-8, FR-13) `feature drop a-1 --yes` deletes `features/a-1/`, keeps every other feature, and returns
  the fields of §5.2. The same works in every phase and for a folder with a broken `feature.json`.
- **AC-2** (FR-1) With `--json` stdout holds exactly one envelope; without it the result is text.
- **AC-3** (FR-3 to FR-7) Without `--yes`, a call with `--json` or without a terminal fails with
  `confirmation-required` and asks nothing; at a terminal "yes" deletes and "no" fails. In every failure the folder is
  unchanged.
- **AC-4** (FR-9, FR-10, FR-12) A pointer to the feature is deleted with the warning `current-feature-dropped`; another
  pointer stays byte-identical; a pointer that cannot be deleted gives `stale-pointer`.
- **AC-5** (FR-1, FR-2) An ID outside the ID pattern fails with `usage-error` (exit 2), an unknown one with
  `feature-not-found`.
- **AC-6** (FR-8, FR-11) A folder that cannot be deleted gives `io-error` and keeps the pointer; a folder that is a link
  out of the repository gives `io-error` and its target stays.
- **AC-7** (P7) No branch, commit, or index entry changes, also when the current branch names the feature.
- **AC-8** (FR-16) When the pointer names another feature by the time the human answers "yes", the folder is deleted and
  the pointer stays; when the folder is gone by then, the command fails with `feature-not-found`.

## 7. Open Questions

None.

## 8. Decisions Log

| ID | Question | Decision | Rationale | Origin |
|---|---|---|---|---|
| D-2 | Confirmation | `--yes`, or the human's answer at a terminal | Deleting is final for uncommitted files | user's own |
| D-3 | Allowed phases | All, also `done` | — | user's own |
| D-4 | Pointer that names the feature | Deleted, with a warning when it was the current feature | No leftover `stale-pointer` | user's own |
| D-5 | Uncommitted files | No special case; question, message, and docs point it out | A feature created by mistake is usually uncommitted | proposal |
| D-6 | When to ask | Only at a terminal and without `--json` | Agents and CI must not hang; one envelope on stdout | proposal |
| D-7 | Answer "no" | `confirmation-required`, exit 1 | The exit code tells that the feature still exists | proposal |
| D-8 | Place of this spec | Its own file | The spec of the command group is closed | proposal |
| D-9 | Who asks | An interface in Core, implemented in the CLI | One pass through the checks | user's own |
| D-10 | Name of the interface | `IConfirmationPrompt`, not tied to `feature drop` | Usable by later commands | user's own |
| D-11 | Warning code | `current-feature-dropped`, for branch and pointer | Names what happened | proposal |
| D-12 | Envelope `data` | Feature, files, `pointerRemoved` | After the deletion the caller cannot look anything up | proposal |
| D-13 | Broken feature folder | Can be dropped | Those are the folders one wants to get rid of; a half-failed deletion can be finished | proposal |
| D-14 | Pointer cannot be deleted | Success with `stale-pointer` | The feature is gone; same line as `cli-feature-commands` FR-51 | proposal |
| D-20 | State after the question | Read again after a "yes" (FR-16) | Another session can change the pointer while the question is open | review |
