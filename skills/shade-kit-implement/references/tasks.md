# Tasks: saved state, second attempt, "Not done", way back, regression test

Read this file before the first task of the run (`SKILL.md`, steps 5 to 8). It holds for both modes; in subagent mode
the main agent does everything this file describes, except writing the code and the tests of a task.

## Save the state before each task

Nothing is committed, so git cannot tell the changes of one task from those before it. Before anything of a task is
written, save the state of the whole repository, whatever the current folder is:

1. Make a new temporary folder outside the repository (`mktemp -d`; PowerShell:
   `New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) (New-Guid))`), and note its path.
2. Write the output of this command into it, and use exactly this command again for every comparison:

   ```text
   git status --porcelain -z --untracked-files=all -- ':/' ':(top,exclude).shadekit'
   ```

   It names every file that differs from `HEAD` or is untracked, from any folder, with its path relative to the
   repository root, without the artifacts and without ignored files. `-z` ends each entry with NUL and keeps names with
   spaces or umlauts as they are; without it git quotes them, and a copy loop misses them.
3. Copy every file of the list into the folder, under that path and with its mode (`cp -p`). Check that every listed
   file that still exists has its copy.

The saved state has two uses:

- **The diff of the task:** compare the list and the files as they are now with the saved list and the copies. A changed
  file that was not in the saved list is compared with `HEAD` (`git diff HEAD -- ':/<path>'`).
- **The way back** when the task becomes "Not done".

Delete the folder, by its noted path, once the task is ticked, once the restore below is checked, or when the run stops.

## Second attempt

The second attempt quotes the failure of the first one. It either goes on from the first attempt or starts from the
saved state. Remove what the first attempt left and the second does not use, before you check the task.

## The question after the second failure

Show the last failure and offer the three options of `SKILL.md`, step 6. Say what "Not done" means here, with IDs:

- The code and the tests of the task go back to the state before the task.
- The tasks that depend on it, directly or through another task, are marked "Not done" with it. Name them.
- Which acceptance criteria then have no passing test, so that DOD-03 fails. DOD-04 accepts the reason.
- In `bugfix` also DOD-10, and DOD-01 when the regression test stays red (below).

## "Not done"

The human's answer is the acceptance that DOD-04 asks for. Then, each point in a later command than the one before it,
after you looked at its result:

1. **Restore only what the task changed.** Find it with the diff of the task. A changed file that neither you nor the
   subagent wrote, also not through a command, is the human's: name it and leave it alone. Never use a git command that
   writes:

   | Changed by the task | Way back |
   |---|---|
   | A file with a copy | Write the copy back. |
   | A tracked file that had no change before the task | Write the output of `git cat-file --filters HEAD:<path>` back; it only reads, and it keeps line endings and filters. When the task deleted the file or changed its mode, set the mode `git ls-tree --full-tree HEAD -- <path>` shows (`100755`: executable). |
   | A file the task created | Delete it. |
   | A dependency the task added | Its manifest and lock file go back like any other file; remove an installed package with the stack's own tool. |

2. **Check.** The `git status` list and every file with a copy are again as saved, apart from files you left alone.
   Build and tests are as green as before the task: code nobody finished and a test that breaks the build would stop
   every task after it.
3. **Mark** in `plan.md`; the checkboxes stay open:

   ```text
     - Not done: <reason with the last failure> (accepted by <git user>, <yyyy-mm-dd>)
     - Not done: depends on <T-nnn> (accepted by <git user>, <yyyy-mm-dd>)
   ```

   The first line goes below the task that failed, the second below every task that depends on it; `<T-nnn>` is the
   task that failed, also for an indirect dependent (git user: `git config user.name`, or "unknown git user").

   When a dependency the human allowed went back with the task, add a new deviation line that says so (`SKILL.md`,
   step 10); the line that added it stays.
4. **Delete** the saved state.

**What you cannot restore safely** you name to the human, who decides; never guess. Examples: a file that both the task
and the human changed; a task that an earlier call began, whose files are there although it is not ticked, so that the
state saved in this call already holds them; a file that git ignores (for example `.env`), which the saved state does not
hold.

## Way back to a "Not done" task

The human can ask for a "Not done" task again, in the call or at the question of `SKILL.md`, step 1. Once the questions
before the first write are answered, remove the "Not done" text of this task and of every task that was marked only
because of it. They are open tasks again and run like any other. The report names this way for every "Not done" task:
call `/shade-kit-implement` and ask for the task.

An open task that depends on a task that was "Not done" before this call (for example one the plan added later) cannot
start. Ask: take the "Not done" task up again, or mark this one "Not done: depends on <T-nnn>" too.

## Regression test (`bugfix`)

- `T-001` is a task of its own. It is ticked when the test failed for the diagnosed reason and the run is recorded.
- When only the fix is "Not done", the regression test stays, because it belongs to `T-001`. It stays red: that is no
  regression and starts no fix round. `references/verification-run.md` says how both are recorded. DOD-01, DOD-03, and
  DOD-10 then fail; say so at the question and in the report.
- A manual `T-001` is always the main agent's, also in subagent mode: run the reproduction by hand before the fix,
  after it, and again in every verification, because later rounds change the code. Record both results.
