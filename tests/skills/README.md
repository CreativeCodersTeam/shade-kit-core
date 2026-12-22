# Skill scenario tests

Scenario tests show what a skill changes in an agent's behaviour. Every scenario runs twice with the same prompt:
once with the skill (`with_skill`) and once without it (`without_skill`, the baseline). The difference between the
two runs is what the skill proves. The tests run by hand during development; CI does not run them (spec
`docs/specs/skill-start-check.md` FR-11).

## Layout

| Path | Content |
|---|---|
| `tests/skills/<skill-name>/evals.json` | Scenarios of one skill |
| `tests/skills/_fixtures/` | Fixtures shared by several skills |
| `tests/skills/_fixtures/fake-cli/shade-kit` | Fake `shade-kit` CLI (POSIX `sh`, macOS and Linux) |
| `tests/skills/_fixtures/order-export/` | Example feature and bug fix with complete artifacts and code; `apply.sh` copies it into a scenario repository |
| `tests/skills/_fixtures/order-export/review/` | Review fixtures used by `tests/skills/shade-kit-review/evals.json`: `planted/src/order_export.py` with a planted `Critical` bug (line 8 drops the last line) and an earlier report `reviews/review-3.md` with a finding marked `not an issue`; the scenario setup copies them in |

`evals.json` uses the schema of the skill-creator skill (`skill_name`, `evals[]` with `id`, `prompt`,
`expected_output`, `files`, `expectations`). Each scenario adds one field, `setup`, that the runner applies before
both runs:

- `setup.conf`: the lines of `shade-kit.conf` for the fake CLI (see the comment at the top of the script).
  `real=<shade-kit.dll>` means the path of the built CLI, `src/CreativeCoders.ShadeKit.Cli/bin/Debug/net10.0/shade-kit.dll`
  after `dotnet build ShadeKitCore.slnx`. The fake CLI never passes `install`, `update`, or `uninstall` to it, because
  they would write to your real user folder.
- `setup.commands`: commands run in the scenario repository before the agent starts. `shade-kit` in them means
  `dotnet <shade-kit.dll>`, the real CLI, so these calls do not reach the fake CLI's log. `<fixtures>` means the
  absolute path of `tests/skills/_fixtures`.
- `setup.notes`: context for the runner, if any.

## Running a scenario

Use the run-and-grade loop of the skill-creator skill. For each scenario and each of the two configurations:

1. Create a scratch directory `<work>` with a git repository `<work>/repo` (`git init`, `user.name` and
   `user.email` set) and a directory `<work>/bin`.
2. Copy `_fixtures/fake-cli/shade-kit` into `<work>/bin/`, make it executable, and write `setup.conf` into
   `<work>/bin/shade-kit.conf`.
3. Run `setup.commands` in `<work>/repo`.
4. Start a subagent in `<work>/repo`, with `export PATH=<work>/bin:$PATH` before every shell command. Give it the
   scenario's `prompt` verbatim. For `with_skill`, tell it to read and follow `skills/<skill-name>/SKILL.md`; for
   `without_skill`, give it no skill. Do not tell it the contract or the mode of the fake CLI.
5. Save the agent's final answer to `<work>/answer.md`. Save its tool calls and those of every subagent it starts,
   with the full shell commands, to `<work>/tools.log` (from the transcripts). Grade the `expectations` against these
   two files, `<work>/bin/calls.log` (one line per call of the fake CLI), and the files in `<work>` and `<work>/repo`.

The baseline is expected to fail most expectations: that is the point of the comparison.

A scenario agent that runs as a subagent has no question tool such as `AskUserQuestion`. A plain-text question at the
end of its final answer then counts as the question (the scenario's `notes` say so), but such a run proves only that
fallback, not the question tool; a scenario that must prove the question tool runs in a top-level session. Where you
can, have someone other than the author of the skill grade the runs, so the grading does not read the author's intent
into the answers.
