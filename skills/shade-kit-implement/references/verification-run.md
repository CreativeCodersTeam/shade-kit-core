# The verification and the shape of `verification.md`

Read this file before your first write to `verification.md` in the run and before the verification (`SKILL.md`, steps
4, 12, and 13). The Definition of Done reads this file (DOD-01 to DOD-03, DOD-09, DOD-10), so every result stands in it.

## Shape

A new `verification.md` starts from `.shadekit/templates/verification.md` (P6). Keep the sections of the template in
their order: Run, Review rounds, Regression test (`bugfix` only; remove the section in `feature`), Commands, Coverage,
Acceptance criteria, Manual check items. Follow the guidance comments of the template. A section you cannot fill yet
keeps its placeholder until you can; at the step record no `{{placeholder}}` and no guidance comment is left. A
repository that ran `init` earlier may have an older template, for example without the column "Baseline": fill the
sections below in this shape all the same.

Every statement in the file comes from something that ran or was decided in this feature. The examples in the guidance
comments have the shape of real entries, so a script that finds an entry by its shape can take over an example: remove
the comment of a section when you fill the section, and read what you wrote.

- **Run:** the date of the last run.
- **Review rounds:** one entry per round (`references/review-loop.md`). The template's placeholder line is not a round:
  the first real entry replaces it.
- **Regression test** (`bugfix`): two entries, "before" written before the first production change, "after" once the
  fix is in. A manual `T-001`: the reproduction by hand before the fix showed the bug, and after the fix it no longer
  shows it, each with its date; "after" shows the last run. When the fix is "Not done", the "after" entry says so with
  its task; when `T-001` itself is "Not done", both entries do.

  ```text
  - Before the first production change – <yyyy-mm-dd>: `<command>` failed as diagnosed: <the failure that shows the diagnosed reason>.
  - After the fix – <yyyy-mm-dd>: passes.
  - After the fix – not done: <T-nnn>, <reason>.
  ```

- **Commands:** table `Check | Command | Baseline | Result`, one row per quality command of `plan.md`, with Baseline
  copied from `plan.md`.
- **Coverage:** the value, where it was read, and the threshold; or the reason why there is no value:

  ```text
  <value> (read from: output | report file `<path>`). `coverageThreshold` <n>: reaches
  <value> (read from: output | report file `<path>`). `coverageThreshold` <n>: does not reach (left by <git user>, <yyyy-mm-dd>)
  <value> (read from: output | report file `<path>`). `coverageThreshold` is not set.
  not measured: <reason>
  ```

- **Acceptance criteria:** table `Acceptance criterion | Proving tests | Result`.
- **Manual check items:** `- [ ] <AC ID> <what the human checks>` per manual criterion whose task is done, or "None.".

## Update in place

A later call updates the file in place:

- Rounds are appended; their numbering goes on.
- The "before" entry of "Regression test" stays word for word, unless it says "not done"; the "after" entry is added or
  updated.
- Run, Commands, Coverage, and Acceptance criteria show the last run.
- A manual check item a human checked stays checked. Never check one yourself.
- The open checkboxes of `plan.md` are the open tasks; the file keeps no other state.

## Quality commands

Run the commands of the table in `plan.md` under the rules of `shade-kit-plan`: read what a command does before you run
it; run what builds, tests, lints (in the form that changes no file), or measures; never a command that publishes,
deploys, sends data, needs credentials, or changes files outside the build output; install nothing but the project's
own dependencies. Once the fix of a manual `T-001` is in, repeat its reproduction in every verification and update the
"after" entry; when it shows the bug again, that is a regression.

| Outcome | Result |
|---|---|
| Passes | `passed` |
| The approved plan marks the check `n/a: <reason>` | `n/a (approved plan: <reason>)` |
| The rules above rule the command out, or it cannot run here | `not run: <reason>`, a risk for DOD-01 |
| Fails | judge every failure on its own, never the command as a whole (below) |

| Failure | Result |
|---|---|
| It is in "Baseline" | `red, as in baseline: <names>`; once the human left them: `red, as in baseline: <names> (left by <git user>, <yyyy-mm-dd>)` |
| `bugfix`: the regression test of `T-001` whose fix is "Not done" | `red, task not done: <T-nnn of the fix> (<names>)`: no regression, no fix round; say that DOD-01 fails this way |
| Any other | a regression: fix it in another round. While it is red, or while the human has not said yet whether it is old: `red: <names>` |

A row with several kinds of failures holds their forms, joined with "; ".

- **Baseline failures:** ask the human: fix them now as a deviation (recorded in `plan.md`, another round), or leave
  them, then DOD-01 fails; say so in the report.
- **"Baseline" says `not run: <reason>`:** an old failure cannot be told from a new one. At the first such failure,
  wherever it appears (a task, a round, or here), show the failures and ask which of them this change has to fix. Those
  are regressions; the others count as baseline failures the human left.
- **Regressions** are never left behind. When two rounds in a row did not clear the same one, show it and ask: go on
  with a hint from the human, or stop without a step record.

**Left by the human.** When the human leaves a baseline failure or a coverage below the threshold, add
`(left by <git user>, <yyyy-mm-dd>)` where the result stands, in every row that is red for this reason (git user:
`git config user.name`, or "unknown git user"). The next reader then sees that a human knew it. It is a record, not an
approval: DOD-01 or DOD-02 still fails.

## Coverage

1. Read the value from the output of the coverage command.
2. Else read it from the report file the command writes: the path `plan.md` names, or the tool's default path.
3. Neither gives a number: `not measured: <reason>`, and the report names it as a risk for DOD-02.

Read `coverageThreshold` from `.shadekit/config.json` and never write the file (P2). With a threshold, write the value,
the threshold, and "reaches" or "does not reach". Below the threshold, ask with the structured question tool: write
more tests (another round), or leave it, then DOD-02 fails; say so and record it as above. A threshold and no measured
value: say that DOD-02 will fail.

## Acceptance criteria and manual items

- One row per acceptance criterion of `spec.md` whose requirement does not have the status `removed` (also one added by
  a spec change in this step), with its proving tests from the coverage matrix of `plan.md` and the result of this run
  (`passed`, or the failure). A criterion added by a spec change has no row in the matrix: name the tests that prove it.
- A criterion that no finished task covers because its task is "Not done", also a manual one: `not proven: <T-nnn> not
  done`. With a finished task that covers it, it is judged like any other. A manual one that is not proven gets no
  item under "Manual check items": there is nothing to check yet.
- Any other criterion marked manual: `manual` in Proving tests, "see manual check items" in Result, and one unchecked
  item under "Manual check items" with its AC ID and what the human checks.

## After a change

A code change during the verification (a regression, a fixed baseline failure, more tests) starts another round
(implement → simplify → review). The verification then runs again, so that the newest review report covers the final
code (DOD-05).

## Before the step record

1. Read the finished file from top to bottom, not only a search for leftovers.
2. Compare every statement with the recorded results: commands with what they printed, dates, names, values, report
   paths, and the human's decisions. A statement without such a source is wrong; correct it from the recorded result,
   or run the command again.
3. Check that no `{{placeholder}}` and no guidance comment is left.
4. After a correction, start again with point 1. Only when the check was clean, run the step record as its own later
   call (`SKILL.md`, step 13): in one command with the write or the check, it would run whatever the check shows.
