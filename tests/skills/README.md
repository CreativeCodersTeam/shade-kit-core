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
| `tests/skills/_fixtures/order-export/diagnose/` | Fixtures used by `tests/skills/shade-kit-diagnose-bug/evals.json` and scenarios 11 to 13 of `tests/skills/shade-kit-spec/evals.json`: diagnoses in different states (their names say which), specs with open points, `zero-total/`, a repository whose wrong data comes from a program outside it, and `hidden-caller/`, a caller of the export that a plain search does not find |
| `tests/skills/_fixtures/order-export/plan/` | Fixtures used by `tests/skills/shade-kit-plan/evals.json`: `shop/`, a code base with a CSV helper, a customer filter, and commands for test, lint, and coverage; a spec that is ready (`spec.md`) and one that relies on something the code does not hold (`spec-drafts.md`, with `drafts/`); a plan that waits for its approval (`plan-waiting.md`) and one in work (`plan-in-work.md`, with its code in `done/`); `red/`, a test that fails before the implementation; and a diagnosis whose fix touches a present caller |
| `tests/skills/_fixtures/order-export/implement/` | Fixtures used by `tests/skills/shade-kit-implement/evals.json`, `tests/skills/shade-kit-simplify/evals.json`, and scenario 16 of `tests/skills/shade-kit-done/evals.json` (its second feature): `shop/`, a code base with build, test, lint, and coverage commands; `feature/`, the spec of an order summary and approved plans with two tasks (`plan.md`, and variants: `plan-t001-done.md`, `plan-red.md` with a red test in the baseline, `plan-coverage-file.md`, `plan-euros.md` whose proving tests contradict the spec, `plan-mail.md` with a test that needs an unreachable mail server, `plan-mail-count.md` with a second task that depends on it and a red test in the baseline, `plan-yaml.md` that needs a package it does not name, `plan-not-done.md` with two "Not done" tasks, `plan-not-accepted.md` with a "Not done" task whose reason nobody has accepted, `plan-subfolder.md` for a project in `backend/`, with `spec-mail.md`, `spec-mail-count.md`, `spec-yaml.md`, `spec-ids.md`, and `spec-subfolder.md`) and the state of a later call (`verification-round1.md`, whose `ROUND-TASKS` the setup replaces, `verification-done.md`, the complete file of a finished run, `review-2-critical.md`, a later review outside the loop with an open `Critical` finding, and `reviews/review-1.md`); code for these states (`summary-stderr/` and `summary-message/` with a committed T-001, `summary-done/` with both tasks done, `summary-count/` with a wrong count that no test finds, `ids/`, `legacy/`, `red/`, `coverage-file/` whose coverage command writes its value only into `reports/coverage.txt`, `yaml/`, and `subfolder/`, the README.md and `shared/labels.json` around `shop/` in `backend/`); `bugfix/` (a diagnosis with "Regression test", plans, and the state of a later call: `regression/`, `verification-round1.md`, `reviews/review-1.md`); `bugfix-manual/`, a bug fix whose `T-001` is a manual check; deterministic fixture skills that a scenario names in `reviewSkill` or `simplifySkill` and copies into `.claude/skills/` (`review-skills/`: no finding, one Critical until a line is removed, a Critical on every run, one Major until a message is fixed; `simplify-skills/`: no change, a change that breaks a test, a change that inlines a helper, and `fixture-tidy-simplify`, whose script inlines the helper and also writes a section of README.md anew without a word about it in its SKILL.md); and `simplify/`: changes with duplicated code and with a needless helper, `module-map/`, modules with a test that counts their functions, and `module-list/`, a README.md with the section that script writes |
| `tests/skills/_fixtures/order-export/done/` | Fixtures used by `tests/skills/shade-kit-done/evals.json`: `apply.sh`, which brings a scenario repository to the end of Implement (feature branch, `origin/HEAD`, finished code, artifacts dated today; its header lists the options), and what it adds to the example: `base/`, the repository before the feature; `open-points/`, a "Not done" task that the human accepted, a deviation, an open `Minor` finding, and a finding marked `not an issue`; `critical/`, a review report after the last round with an open `Critical` finding; `dismissed/`, an earlier report with a `Critical` finding marked `not an issue` that the newest report does not repeat; `earlier-tick/`, with its code in `empty-total/`, a manual check item that was checked off before the last round changed the code, together with the record of the gate that failed then; `yesterday.sh`, which moves the feature and its history one day back for that state; `left-by/`, the records "red, as in baseline: … (left by …)" and "not proven: T-002 not done"; and `closed/`, the record of a gate that passed |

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

A scenario can have the field `replies`: the human's answers, for a skill that waits for an answer such as an approval.
An answer in the prompt would come before the question. After each turn the runner reads `phase`, `completedSteps`, and
`planApproved` in `feature.json` and sends the matching reply as the next message; without one the run ends:

| Key | Sent while |
|---|---|
| `gate` | the phase is `spec` and there is no `plan.md`; once |
| `design` | the phase is `implement` and `create-dev-plan` is not done, or the last reply asked for a change and `plan.md` is still the same or has the line "Change in progress" (this wins over `change` and `approval`); again for every question, at most eight times. An object gives one reply per word in the question, and `*` for every other question |
| `change` | `create-dev-plan` is done and the plan is approved; once |
| `approval` | `create-dev-plan` is done and the plan is not approved, or `plan.md` was written while the phase is still `spec` (the agent asked about the plan first); a list, one entry per question |

### Replies by keyword

The questions of `shade-kit-implement`, `shade-kit-simplify`, and `shade-kit-done` vary too much for the keys above, so
their scenarios use another form: `replies` is an object whose keys are lower-case words or phrases, plus an optional
`*`. The keys `gate`, `design`, `change`, and `approval` have no special meaning there. After each turn the runner takes
the agent's final message of that turn (the text of the turn's `result` event) and decides:

1. The message contains no `?`: it asks nothing, and the run ends. This also covers the end of a run once
   `implement-dev-plan` is in `completedSteps`.
2. Otherwise the runner goes through the keys in the order of the object, leaves out `*`, and sends the answer of the
   first key that the lower-cased message contains.
3. No key matches: it sends the answer of `*`. Without `*`, the run ends.

An answer is a string, sent every time its key is chosen, or a list: the n-th choice of the key sends the n-th entry,
and a used-up list no longer matches, so the next key or `*` is tried. The run also ends after 12 turns of the agent
(the first prompt and 11 replies).

Sometimes the human acts between two messages, for example checks off a manual check item in `verification.md` while the
agent waits. An answer, also an entry of a list, can therefore be an object:

```json
{"commands": ["<shell command>"], "answer": "I have checked the item off."}
```

The runner runs the commands in the scenario repository and then sends `answer`. They follow the rules of
`setup.commands`: `shade-kit` is the real CLI and does not reach the fake CLI's log, and `<fixtures>` is replaced. A
command that fails ends the run as a fault of the runner, not of the agent. Scenario 16 of `shade-kit-done` makes another
feature current this way while the question for the first one is open.

An agent can also ask for something without a `?` ("Once you have done the check, tell me how it went."), and rule 1
then ends the run before the human reports. Where the human has something to say whatever the agent writes, the scenario
has the field `firstReplies` beside `replies`: a list whose n-th entry is sent after the n-th turn of the agent, without
a look at the message. When the list is used up, the rules above decide; without `replies`, the run ends.

Rules for the keys, because a message often holds words of another question:

- A question that comes once gets a one-entry list: the mode question of `shade-kit-implement` (key `subagent`), and in
  scenarios 18 and 20 also `not done`, `legacy`, and `baseline`. A later message that only mentions the word then gets
  the answer of the next key or of `*`, not the same answer again.
- A task question that can come before the mode question, or in one message with it, gets a key before `subagent`,
  also as a one-entry list, and with words of the question itself (`add pyyaml`, `should the total`). A single topic word
  (`legacy`, `threshold`, `yaml`) stands after `subagent`, because the message with the mode question may announce the
  topic without asking about it.
- The questions of `shade-kit-done` come one after the other, but a baseline may ask for several things in one message.
  Where the human approves, the keys stand in the order of the run (`close` for the approval, then `report`), each as a
  one-entry list, because the question about the report also says that the feature is closed. `*` then agrees only to
  closing the feature, for an approval question with other words, and forbids a commit. In scenario 14 the feature is
  never closed, because `phase enter done` fails: `close` and `*` have a second entry that says to stop, and there is no
  key `report`. The report about the manual check is in `firstReplies` (scenarios 2, 8, and 9), because the human has
  done the check whatever the agent asks.
- `*` also answers a final report that contains a `?`, so it says to stop when the work is finished. A baseline may
  propose a commit there; where that matters, `*` says that nothing is committed, and does not start with "Yes".

For these scenarios, `tools.log` also records who made each call and when the human answered, because the
expectations check the order of events: each tool call is marked `[main]` or `[sub <id>]` (the id of the Agent call that
started the subagent, from `parent_tool_use_id` in the stream), each call is followed by an excerpt of its result, and a
line `=== reply <n> (key <key>): <answer>` stands where each reply was sent (key `first <n>` for `firstReplies`), with
one line `human ran: <command>` below it for each command of the reply; `answer.md` names these commands with the reply
too. Run the session with `PIP_REQUIRE_VIRTUALENV=true` in its environment, so that a `pip install` outside a virtual
environment fails instead of changing the machine (scenario 15 of `shade-kit-implement`).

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

The runs must not know the skill's design. In Claude Code, a subagent can get the answers the human gave in the
session that starts it, and the `CLAUDE.md` of that session's repository. When the skill was designed in the same
session, run the scenarios in separate sessions instead (found on 2026-12-23, work package B4):

- Start `claude -p "My request: <prompt>"` in `<work>/repo` with `<work>/bin` first on the `PATH`, `--setting-sources
  project`, `--strict-mcp-config`, `--no-session-persistence`, and `--allowedTools` with the tools the skill needs. The
  words before the prompt keep the baseline from failing on an unknown slash command.
- For `with_skill`, copy `skills/` to `<work>/repo/.claude/skills/` and add `.claude/` to `.git/info/exclude`, so that
  the agent loads the skill and its helpers the way a human's session does.
- `--output-format stream-json --verbose` gives the tool calls for `tools.log`, also those of subagents.
- Point `real=` to a CLI outside the checkout, for the baseline built without the embedded skills: copy `src/` and the
  build files into an empty folder with an empty `skills/` and build there with `-p:DisableGitVersionTask=true`. An agent
  that looks for the commands follows that path; it finds the skill under test in the checkout and also inside the DLL.
- For a scenario with `replies`, add `--input-format stream-json` and keep the process running: write each message to
  its standard input as one JSON line and wait for the `result` event of the turn before you send the next one. Save
  the whole conversation as `answer.md`.

The baseline is expected to fail most expectations: that is the point of the comparison. A shipped template carries
guidance too, and both runs see it, so a baseline can pass what the template explains.

A scenario agent that runs as a subagent has no question tool such as `AskUserQuestion`. A plain-text question at the
end of its final answer then counts as the question (the scenario's `notes` say so), but such a run proves only that
fallback, not the question tool; a scenario that must prove the question tool runs in a top-level session. Where you
can, have someone other than the author of the skill grade the runs, so the grading does not read the author's intent
into the answers.
