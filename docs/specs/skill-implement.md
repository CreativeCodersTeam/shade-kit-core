# Skill `shade-kit-implement` — build the approved plan task by task, loop simplify and review, and record the verification

## 1. Summary

Work package B6 finishes the skill `shade-kit-implement`, the last step of phase Implement for both profiles (concept
§4.2, step 3). The skill builds the approved `plan.md` task by task, with the proving tests first and one task after
the other. The human chooses on every call whether the main agent writes the code or one subagent per task; in
subagent mode the main agent checks each task before it ticks it. In `bugfix` the regression test comes first and is
seen failing for the diagnosed reason. Then the skill loops implement → simplify → review: it loads the new helper
`shade-kit-simplify` (spec `skill-simplify`) and then `shade-kit-review` once per round, until the newest review report
does not block. At the end it runs the quality commands of the plan, compares them with the baseline, reads the
coverage value, maps every acceptance criterion to its tests and result, writes `verification.md`, and records the step
with `step done implement-dev-plan`. A later call goes on from what the artifacts say.

## 2. Goals / Non-Goals

**Goals**

- `skills/shade-kit-implement/SKILL.md` has no skeleton banner and no `TODO`, carries the shared start-check block (spec
  `skill-start-check`), and stays below 24,000 bytes; details the run needs only at one step live in
  `skills/shade-kit-implement/references/`.
- Every task ends with green proving tests, and only the main agent ticks it.
- A failure that was there before the change (baseline) is told apart from a new one; a new one is never left behind.
- A task that ends "Not done" leaves neither code nor tests behind and can be taken up again.
- The quality bar is not lowered (DOD-06), and the human decides every point that the plan or the spec does not settle.
- `verification.md` holds everything the Definition of Done reads from it (DOD-01 to DOD-03, DOD-09, DOD-10), and the
  template `verification.md` is final.
- One pull request with the whole skill (D-9).

**Non-Goals**

- No CLI change and no change of `CliContract.Current`. The only CLI change of B6 is the `config.json` field
  `simplifySkill` (spec `cli-init-command` FR-9; it belongs to `shade-kit-simplify`).
- No plan change: the skill never records a new plan and never resets the plan approval (concept §4.4). It writes only
  the task checkboxes, "Not done: <reason>", and "Deviations" of `plan.md`.
- No commit, push, branch, or pull request (P7). The Definition of Done stays with `shade-kit-done` (B7).
- How the simplification itself works is spec `skill-simplify`; how the review works is spec `skill-review`.

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): P1 to P8 (§2); §3.2 (skill and helper list); §4.2 Implement,
  step 3 (task by task, loop, verification, spec changes); §4.3 (no approval in this step); §4.4 (`step done
  implement-dev-plan` needs phase `implement` and the plan approval, `step-not-allowed`, `plan-not-approved`,
  `artifact-missing`; `step done create-dev-plan` resets the approval and `implement-dev-plan`); §6.1
  (`reviews/review-<n>.md`, `verification.md`); §6.5 (`coverageThreshold`, `reviewSkill`, `simplifySkill`).
- **Work package B6** (`docs/work-packages.md` §B6 and §2): the scope above and four open decisions: how "simplify"
  is done (D-12, spec `skill-simplify`), how coverage is read without a number in the output (D-2), where
  `coverageThreshold` is checked (D-3), and how a check that was red in the baseline is judged (D-4). It allowed a
  split into B6a and B6b; this spec keeps one package (D-9).
- **Definition of Done** (`checks/definition-of-done.md`): DOD-01 (quality commands pass as recorded in
  `verification.md`; an approved `n/a` counts as passed), DOD-02 (coverage measured; reaches `coverageThreshold` when
  set; an approved `n/a` passes without a threshold), DOD-03 (every criterion has a passing test or a manual item),
  DOD-04 (every task done or "Not done" with a reason the human accepted), DOD-05 (the newest report has no open
  `Critical`), DOD-06 (no lowered quality bar without a reason the human accepted), DOD-07 (every deviation in
  `plan.md` with a reason), DOD-10 (`bugfix`: regression test seen failing before the fix and passing now, or a manual
  check of the reproduction with both results).
- **`plan.md`** (spec `skill-plan` FR-13, FR-18 to FR-21, FR-28): tasks `T-nnn` with requirements, "Depends on", and
  proving tests; the quality commands with "Source" and "Baseline" (`n/a: <reason>` for a check without a command);
  the coverage matrix; "Deviations" (`None.` until this skill adds an entry); in `bugfix` `T-001` is the regression
  test or a manual check with the reason.
- **`diagnosis.md`** (spec `skill-diagnose-bug`): "Regression test" holds target path, command, failure message, and
  test code of a test that was seen failing.
- **Helpers:** `shade-kit-review` takes a scope and the feature and returns `## Review result` with the line
  `Blocking:`; only the human marks a finding `not an issue` (spec `skill-review` FR-2, FR-27, FR-28, FR-31).
  `shade-kit-simplify` returns `## Simplify result` (spec `skill-simplify` §5). `shade-kit-interview` in mode
  `focused` returns `## Interview result` and asks for no approval (spec `skill-interview`).
- **Agent facts** (`docs/agent-capabilities.md`, rows 1, 4, 5, 6): Google Antigravity cuts a preloaded `SKILL.md`
  after 24,000 bytes and supports `references/`; question tools (`AskUserQuestion`, `ask_user`, `request_user_input`
  in Plan mode, `ask_question`); subagents (Agent tool, `task` tool, delegation requested in the skill text,
  `invoke_subagent`).
- **Today's skeleton** (`skills/shade-kit-implement/SKILL.md`): names the loop and the verification, calls
  `feature current --json`, and has `TODO`s for `bugfix` and the agent notes. The template `verification.md` is a
  skeleton with fixed headings; the fixtures `tests/skills/_fixtures/order-export/{feature,bugfix}/verification.md`
  show a filled file without the column "Baseline".

**Terms**

- *Round*: one pass of implement → simplify → review. Round 1 implements the open tasks; a later round fixes findings,
  new failures, or adds tests.
- *Mode*: who writes the code of the tasks in this call: `main agent` or `subagent per task`.
- *Own changes*: changes this run made. *Foreign changes*: uncommitted changes outside `.shadekit/` in the working tree
  before the first write of this run.
- *Saved state*: the copy of the working tree that the main agent makes before each task (FR-45).

## 4. Functional Requirements

**Form and calls**

- **FR-1** The skill has the sections of a step skill, in their order, no skeleton banner, and no `TODO`.
  `SKILL.md` stays below 24,000 bytes, where Google Antigravity cuts a preloaded skill (`docs/agent-capabilities.md`,
  row 1). Its description ends with "Use only when the user calls it by name (/shade-kit-implement). Never start it
  from another skill." (D-10)
- **FR-2** Text that only one step needs lives in files under `skills/shade-kit-implement/references/`, named by topic
  in kebab-case (the tasks, the subagent brief, the review loop, the verification run). `SKILL.md` names each
  file at the step that needs it ("read `references/<file>.md` next to this `SKILL.md`"). The Core build embeds them
  like every file of the skill folder, and `install` copies them. (D-10)
- **FR-3** Start checks begin with the shared start-check block (spec `skill-start-check` FR-4), followed by FR-5 to
  FR-8.
- **FR-4** The skill calls only `shade-kit version --json`, `shade-kit status --json`, after `no-current-feature`
  `shade-kit feature list --active --json`, and `shade-kit step done implement-dev-plan --json`. It never runs
  `step done create-dev-plan` (it would reset the plan approval, and the CLI would then refuse `step done
  implement-dev-plan`, concept §4.4), `phase enter`, or `plan approve`; the text names these three without `--json`, so
  that they are not read as calls. The helpers make their own calls. The skill never edits `feature.json` or
  `config.json` (P2) and runs only git commands that read (P7). (D-15)

**Start**

- **FR-5** The skill calls `status --json`. On `no-current-feature` it acts like `shade-kit-plan` start check 1: it
  shows the warnings, runs `feature list --active --json`, lists the active features with ID, phase, and title, names
  the two ways to make one current (`shade-kit feature set <id>`, or the branch `feature/<id>`) and `/shade-kit-new`,
  and stops without a `feature set` call and without a question. On any other `ok: false` it shows `error.code` and
  `error.message`, adds the way out of FR-38, and stops. (D-15)
- **FR-6** Phase `new`: stop, name `/shade-kit-research` (`feature`) or `/shade-kit-diagnose-bug` (`bugfix`). Phase
  `spec`: stop, name `/shade-kit-plan`. Phase `done`: stop, the state only moves forward (P4); name `/shade-kit-status`.
  Phase `implement` with `planApproved` `false`: stop, name `/shade-kit-plan`; the CLI would refuse `step done
  implement-dev-plan` with `plan-not-approved`.
- **FR-7** In the feature folder: `plan.md` missing or empty → stop, name `/shade-kit-plan`; `spec.md` missing → stop
  and say so; neither `verification.md` nor `.shadekit/templates/verification.md` exists → stop, name `shade-kit init`.
  All stops of FR-5 to FR-7 come before the first write.
- **FR-8** The skill shows every warning of every envelope with `code` and `message` and goes on; for
  `git-user-missing` it adds that `user.name` and `user.email` should be set in git.
- **FR-9** `implement-dev-plan` already done (D-26): the skill says so and asks: another round (for example after
  changes by hand, or for a "Not done" task, FR-47), with the verification and `step done implement-dev-plan` again; or
  stop, with `/shade-kit-done` as the next skill when no newer report followed the record (as in FR-37). Stop writes
  nothing. A call that asks for a "Not done" task or names work or a mark (FR-48) has answered: another round, unless it
  needs none (FR-49).
- **FR-10** Foreign changes (D-7): before the first write of the run the skill reads
  `git status --porcelain -- ':/' ':(top,exclude).shadekit'`, which names the changes of the whole repository from any
  folder (R-5). When it prints something, the skill says only that there are uncommitted changes (no file list) and that
  the review with scope `branch-and-uncommitted` will include them, and asks: go on, or stop to commit or clean up first
  and call the skill again. When only files under `.shadekit/` differ,
  there is no question, because the review leaves `.shadekit/` out. Changes of an earlier run of this skill count too;
  the wording stays neutral. The skill commits nothing (P7). Stop writes nothing.
- **FR-11** Mode (D-11, D-27): on every call that has open tasks, the human chooses with the structured question tool:
  the main agent implements, or one subagent per task. Without a tool for subagents the skill uses main-agent mode and
  says so. A call without open tasks asks no mode question; its fixes are made by the main agent. The mode goes into
  the round entry (FR-34).
- **FR-12** What the run does (D-25, R-1):

  | State | Run |
  |---|---|
  | `implement-dev-plan` done | FR-9 first, then like one of the next rows |
  | The call names a gap, an observation, a wanted change, or a mark | this work is the implement part of the next round (FR-48), or needs none (FR-49); otherwise like the next two rows |
  | Open tasks in `plan.md` (an open checkbox without "Not done: <reason>", or a "Not done" task the human asks for again, FR-47) | the next round with these tasks (FR-13 to FR-18), then the loop (FR-23 to FR-27), then the verification (FR-28 to FR-33) |
  | No open task | the loop with the next round, then the verification |

  The next round is round 1 when `verification.md` has none. A run never starts with the verification: code may have
  changed since the newest report. When the newest report has open `Critical` findings, the next round fixes them
  first, also when a review outside the loop wrote it.

**Tasks**

- **FR-13** Tasks run one after the other in plan order, whatever the mode; a task starts only when the tasks it depends
  on are done. A task writes its proving tests first, runs them, and its red result is seen before the code is written:
  a step of its own, never one command with the code. Before the task is ticked, its proving tests are green, and no
  build or test failure is left but those of the baseline and the regression test of a `bugfix` whose fix is still open
  or "Not done"; for `T-001` of a `bugfix` the check is the recorded run before the fix (FR-17, FR-18). When the
  baseline says "not run", FR-28 says when to ask. An open task with "Not done: <reason>" is skipped. Only the main
  agent ticks a task in `plan.md`, right after the check of that task and before the next task starts. A task changes
  only what it needs. (E-8, R-6)
- **FR-14** Subagent mode, brief (D-11): the main agent starts one subagent per task (Claude Code: Agent tool; GitHub
  Copilot CLI: `task` tool; OpenAI Codex CLI: delegation requested in the skill text; Google Antigravity:
  `invoke_subagent`) and gives it: the task with its requirements and proving tests, the acceptance criteria it proves,
  the paths of `spec.md` and `plan.md`, the human's decisions and hints for this task (R-6), and the rules: tests first,
  seen red before the code, and which failures may be left (FR-13); no dependency but one that the plan names or the
  human allowed (FR-19); no commit, push, branch, or pull request (P7); no lowered quality bar (FR-21); change only what
  the task needs; no `shade-kit` call; no question to the human, report back instead (a dependency the plan does not
  name, a gap in the spec, a blocker); write no file of `.shadekit/`; temporary files only as in FR-21. The subagent
  reports the changed files, the tests it wrote, and the commands it ran with their results.
- **FR-15** Subagent mode, check (D-11): before it ticks the task the main agent runs build and tests itself, checks
  that the proving tests that `plan.md` names for the task exist and pass, and reads the diff of the task, made against
  the saved state (FR-45), against the task. Only the main agent writes `plan.md`, `spec.md`, and `verification.md`,
  makes the `shade-kit` calls, and asks the human.
- **FR-16** A task that does not get green, or fails the check of FR-15 (D-19): one second attempt that quotes the
  failure (subagent mode: a new subagent). It goes on from the first attempt or starts from the saved state (FR-45);
  leftovers of the first attempt that it does not use are removed. When it fails again, the skill asks the human: go on
  with a hint; mark the task "Not done" (FR-46) and go on with the tasks that do not depend on it (the human's answer is
  the acceptance that DOD-04 asks for); or stop the run. The question says what "Not done" means: the code and the tests
  of the task go back to the state before it; the tasks that depend on it, also indirectly, by ID, are marked with it;
  and which acceptance criteria then have no passing test, so that DOD-03 fails, while DOD-04 accepts the reason. On
  stop, what is written stays, and a later call goes on from there. (R-2)
- **FR-17** `bugfix`, regression test: `T-001` comes first. The skill writes the test from "Regression test" of
  `diagnosis.md` at the target path the plan names, runs it, and sees it fail for the diagnosed reason before any
  production code changes. It records the run under "Regression test" in `verification.md` (command, date, the failure
  that shows the diagnosed reason) before the first production change. A test that passes, or fails for another
  reason, is no proof: the skill says so and handles it as FR-16. After the fix it records that the test passes.
- **FR-18** `bugfix` without a possible automated test (`T-001` is a manual check in the approved plan): the main agent,
  also in subagent mode, runs the reproduction by hand before the fix and records that it shows the bug, and after the
  fix that it no longer shows it, both under "Regression test" (DOD-10). It repeats the reproduction in every
  verification, because later rounds change the code; the "after" entry shows the last run, and a bug that shows again
  is a regression. (R-6)
- **FR-45** Saved state (R-2, R-5): before each task, in both modes, the main agent copies every file of the repository
  that differs from `HEAD` or is untracked, whatever the current folder is, with its mode, together with the list, into
  a new temporary folder outside the repository. The list is the output of
  `git status --porcelain -z --untracked-files=all -- ':/' ':(top,exclude).shadekit'` (without `.shadekit/` and ignored
  files, paths relative to the repository root); every comparison uses exactly the same command. `-z`, because git
  otherwise quotes names with spaces or umlauts; every listed file that still exists must have its copy. The copy is the
  way back of FR-46 and gives the diff of this one task. It is deleted once the task is ticked, the restore is checked,
  or the run stops.
- **FR-46** "Not done" (R-2, R-6, D-41): on the human's answer the skill does this, each point in a later command than
  the one before it, after it looked at the result. It
  1. restores only what the task changed, production code and tests: from the copy; a tracked file that was unchanged
     before the task from `git cat-file --filters HEAD:<path>`, which only reads and keeps line endings and filters,
     with its mode (executable or not); a file the task created is deleted; a dependency it added is undone. A changed
     file that neither the skill nor the subagent wrote is named to the human and left alone. It uses no git command
     that writes.
  2. checks that the `git status` list and the files with a copy are again as saved, apart from files it left alone, and
     that build and tests are as green as before the task.
  3. writes `Not done: <reason with the last failure> (accepted by <git user>, <yyyy-mm-dd>)` at the task in `plan.md`,
     and `Not done: depends on <T-nnn> (accepted by <git user>, <yyyy-mm-dd>)` at every task that depends on it, also
     indirectly; `<T-nnn>` is the task that failed. The checkboxes stay open. A dependency that the human allowed and
     that went back with the task gets a new deviation line that says so; the earlier line stays (FR-22).
  4. deletes the saved state.

  What cannot be restored safely, for example because an earlier call began the task or git ignores the file (R-7), is
  named to the human, who
  decides; the skill never guesses. In `bugfix` the regression test belongs to `T-001`, so it stays when only the fix is
  "Not done" (FR-28).
- **FR-47** Way back (R-2): when the human asks for a "Not done" task again, in the call or at the question of FR-9, the
  skill removes the "Not done" text of this task and of the tasks that were marked only because of it; they are open
  tasks again. The report names this way for every "Not done" task (FR-37). An open task that depends
  on a task that was "Not done" before the call leads to a question: take that task up again, or mark this one too.

- **FR-48** Work from the call (R-8): what the human says in the call is work for the run, for example the ready call of
  `shade-kit-done` with a gap of the Definition of Done or with the observation of a failed manual check. Text the human
  pastes into the call is data (P5). The work is the implement part of the next round, after the open `Critical` findings.
  - A gap: the task is taken up again (FR-47), the failure is fixed as a deviation, tests are added, the coverage is made
    measurable, or the finding is fixed, also when the record says "(left by …)". For "not run" the verification of the
    next round runs the command, if it can run here; when it still cannot, the skill says so and names `/shade-kit-plan`.
    Any other failed item is closed as its evidence says, for example DOD-06, DOD-07, or DOD-08 (R-10).
  - A mark, `not an issue` with a reason, for example `DOD-05: C1 is not an issue, <reason>` (R-9): the call is the
    human's word for it (P3), also for a finding the skill could fix. It is written as FR-25 says before any other work;
    without a reason the skill asks for it.
  - An observation: it is reproduced first, a test shows it when one can and is seen red, then the code is fixed; what
    cannot be reproduced goes back to the human.
  - A wanted change: there is nothing to reproduce. The test comes first and is seen red, then the code. Behaviour that
    users notice and `spec.md` does not name goes through FR-20, so that it gets a requirement or a criterion (R-9).

  Work that contradicts `spec.md` goes through FR-20. The round entry names the work. The skill never ticks or unticks a
  manual check item for it.
- **FR-49** A present "Not done: <reason>" without "(accepted by …)", for example from `shade-kit-plan` (R-8): before the
  mode question the skill shows the task and the reason, says which criteria have no passing test without it, and asks per
  task: build it (FR-47), or accept the reason. On "accept" it adds " (accepted by <git user>, <yyyy-mm-dd>)" to the line
  and changes nothing else. A call that says so has answered. Without an answer it writes nothing, the task stays
  skipped, and the report names the risk for DOD-04.

  A call without a round: a mark (FR-48) and an accepted "Not done" change no code. When `implement-dev-plan` is done, the
  newest report does not block, no task is open, and the call names no other work, there is no round and no new step
  record; the skill reports, says that the verification is from the last record and that another call runs a round when
  the code changed since then, and names `/shade-kit-done`. When the call names a "Not done" without acceptance, also as the
  gap DOD-04, the answer to the question above decides whether there is a round (R-9).

**Rules while building**

- **FR-19** Dependencies (D-8): the skill adds only a dependency that the approved `plan.md` names (in a task or a
  design decision) or the human allowed, with the stack's own tool. When a task seems to need another one, the skill
  asks before anything is added and offers: add it (a deviation in `plan.md`); build the task without it; mark the task
  "Not done" (FR-46); or stop the run (as FR-16). It says at the question what "Not done" means, as in FR-16. When the
  repository or the plan rules out new dependencies, the skill does not recommend one. (E-6)
- **FR-20** Spec change (D-6): when the work shows that a statement of `spec.md` is wrong or leaves open something its
  users would notice, the human decides through `shade-kit-interview` in mode `focused`, in the main session, never in a
  subagent. On an answer the skill changes every statement of `spec.md` the answer makes wrong (requirement, criterion,
  edge case, assumption, glossary), keeps the IDs, adds under "Decisions"
  `- **Q-nnn** (<REQ-nnn>[, …]) <question> → <answer> (<git user>, <yyyy-mm-dd>)` with the next free `Q-nnn`, and
  records a deviation in `plan.md`. Earlier lines under "Decisions" stay as they are; the new line can name the one it
  replaces (R-6). Without an answer `spec.md` stays as it is, and the point is named in the report. There is no way back
  to Spec (P4), and the skill never runs `step done create-dev-plan` for it.
- **FR-21** Quality bar (DOD-06): no new analyzer or lint suppression, no skipped or deleted test, and no weakened
  assertion without a reason the human accepted. The skill never commits, pushes, branches, or opens a pull request,
  and runs only git commands that read (P7). Temporary files go only into a new temporary folder outside the repository,
  never to a fixed path; the path of each folder is noted, and at the end only these paths are deleted, never by a
  pattern (E-10, R-6).
- **FR-22** Deviation entry: one line under "Deviations" of `plan.md` per deviation, in the shape of the template
  (`- <yyyy-mm-dd> – <what changed>, because <why>.`); the first entry replaces "None.". Entries are never changed or
  removed (DOD-07). Fixing a review finding is no deviation, unless it changes a design decision or a task: it stands in
  the round entry only, because the next independent reviewer reads `plan.md`. (E-9)

**Loop**

- **FR-23** A round is implement → simplify → review. The implement part ends with no failure but those that FR-13
  allows; a regression it cannot clear is named in the round entry and
  counts for FR-28. In a call without open tasks and with nothing to fix, what changed since the last round is the
  implement part. After the implement part (tasks, fixes, or new tests) the skill loads `shade-kit-simplify` in the main
  session with scope `branch-and-uncommitted` and the feature (ID and title), reads its `## Simplify result` block, and
  records it in the round entry. It loads both helpers (this one and that of FR-24) anew in every round, also when no
  file changed, and never starts the skill or the subagent behind them itself. (D-12, E-3)
- **FR-24** Then it loads `shade-kit-review` once, with scope `branch-and-uncommitted` and the feature (ID and title),
  and decides from the `Blocking:` line of `## Review result`: `yes (…)` → the loop goes on; `no` → the loop ends. One
  report per round goes to `reviews/` (written by the helper). The skill records the round in `verification.md` at once,
  before a question, a fix, or the verification, with the report path the helper returned and the `Blocking:` line
  (E-12); every report of the loop has its own round entry. The round number counts the round entries, and the report
  has the number the helper used; both can differ after a review outside the loop, and nothing assumes that they are
  equal (R-1). When the helper returns `Report: none – the scope has no changes`, the skill says that there is no report
  for DOD-05 and asks the human how to go on. A round has exactly one review. What the agent shows about a subagent's
  tool use can be incomplete and proves nothing about work not done. With a real reason to doubt a report the skill
  tells the human, who decides; it never writes a suspicion into `verification.md` as a fact. (E-2)
- **FR-25** Open `Critical` findings (D-5): the next round fixes them. Only when the agent sees that no code change can
  clear a finding, or holds the finding to be wrong, it says why and asks right away: mark it `not an issue` with a
  reason, go on, or stop without a step record; after "go on" it does not ask about this finding again before the
  question of FR-26. The skill writes the status only after the human said so, as `shade-kit-review` step 8 says (P3).
  When every open `Critical` finding of the newest report is marked, the loop ends with that report, unless the report
  is also unreadable: then it still blocks, and the next round runs. (E-4, R-6)
- **FR-26** Three rounds in a row with `Blocking: yes` (D-20): the skill shows the open `Critical` findings and asks:
  three more rounds (then it asks again); mark findings `not an issue` with a reason (FR-25); or stop without `step
  done`. A question of FR-25 before does not replace this one and does not change the count. On stop, the state stays in
  `verification.md`, and a later call goes on with the next round.
- **FR-27** Findings that do not block (D-5): when the loop ends, the skill shows the `Major`, `Minor`, `Suggestion`,
  and `Nitpick` findings of the newest report, and the human chooses which to fix (multi-select). Every choice starts
  another round (implement → simplify → review); no choice ends the loop. Findings not chosen stay as they are in the
  report.

**Verification**

- **FR-28** Quality commands (D-4, DOD-01): after the loop the skill runs the commands of the table in `plan.md`, with
  the same rules for what it may run as `shade-kit-plan` FR-13. A check that the approved plan marks `n/a` gets "n/a
  (approved plan: <reason>)". A command that may not run here gets "not run: <reason>", a risk for DOD-01. The skill
  writes the results into `verification.md` before it asks about them, because a run can end at the question (R-6). It
  judges every failure on its own, not the command as a whole (R-4); a row can hold several forms, joined with "; ". A
  failure in the column "Baseline" gets "red, as in baseline: <names>". The regression test of a `bugfix` whose fix is
  "Not done" (FR-46) gets "red, task not done: <T-nnn of the fix> (<names>)": it is no regression, starts no fix round,
  and stays; the skill says that DOD-01, DOD-03, and DOD-10 fail this way. Every other failure is a regression that the
  skill fixes in another round; while it is red, or while the human has not said yet whether it is old, the result is
  "red: <names>" (R-7). When the baseline says "not run: <reason>", an old failure cannot be told from a new
  one: at the first such failure, wherever it appears (a task, a round, or the verification; R-6), the skill asks the
  human which failures the change has to fix; the others count as baseline failures the human left. When two rounds in a
  row did not clear the same regression, it asks: go on with a hint, or stop without a step record. For the baseline
  failures it asks the human: fix them now as a deviation (recorded in `plan.md`, another round), or leave them (then
  DOD-01 fails; the skill says so). When the human leaves them, the result says so: "red, as in baseline: <names> (left
  by <git user>, <yyyy-mm-dd>)" (git user as in FR-20). It is a record, not an approval (E-7).
- **FR-29** Coverage value (D-2): read from the output of the coverage command, else from the report file the command
  writes (the path `plan.md` names, or the tool's default). When neither gives a number, `verification.md` says
  "not measured: <reason>", and the report names it as a risk for DOD-02.
- **FR-30** `coverageThreshold` (D-3): the skill reads `.shadekit/config.json`, never writes it, and compares the
  value with the threshold. `verification.md` holds value, threshold, and "reaches" or "does not reach". Below the
  threshold the skill asks the human with the structured question tool: write more tests (another round), or leave it
  (then DOD-02 fails; the skill says so and writes "does not reach (left by <git user>, <yyyy-mm-dd>)", a record, not an
  approval, E-7). With a threshold and no measured value it says that DOD-02 will fail.
- **FR-31** Acceptance criteria: one row per acceptance criterion of `spec.md` whose requirement does not have the
  status `removed`, with its proving tests from the coverage matrix and the result of this run; a criterion that no
  finished task covers because its task is "Not done" says "not proven: <T-nnn> not done", also a manual one, which then gets no
  item; any other criterion marked manual says "manual" and gets one unchecked item under "Manual check items" with its
  AC ID and what the human checks. The agent never checks a manual item; a box a human checked stays as it is.
- **FR-32** A code change during the verification (a regression, a fixed baseline failure, more tests) starts another
  round; the verification then runs again, so that the newest review report covers the final code (DOD-05).
- **FR-33** At the end the skill reads the finished `verification.md` from top to bottom, compares every statement with
  the recorded results, and checks that no placeholder and no guidance comment is left (FR-34); after a correction it
  reads the file again. Only when that check was clean, it runs `step done implement-dev-plan --json`, as a later call
  of its own, never in one command with a write or a check of the file. It does not run it after a stop, while the
  newest report blocks, without a report, or while a task is open without "Not done". (E-1, R-2)

**`verification.md`**

- **FR-34** Shape (D-16): a new `verification.md` starts from `.shadekit/templates/verification.md` (P6) before the
  first write of the run that needs it (in `bugfix` before `T-001` is run), with the sections of the template in their
  order: Run, Review rounds, Regression test (`bugfix` only), Commands, Coverage, Acceptance criteria, Manual check
  items. Every statement comes from something that ran or was decided in this feature, never from a guidance comment or
  an example (E-1). At `step done` no `{{placeholder}}` and no guidance comment is left.
  - Round entry: round number, date, mode (`main agent` | `subagent per task`), what changed (tasks, simplify result,
    fixes), the path of the review report (`reviews/review-<n>.md` with its own number), and the `Blocking:` line or the
    open `Critical` IDs.
  - Commands: table `Check | Command | Baseline | Result`; Baseline copied from `plan.md`; Result for example "passed",
    "red, as in baseline: <names> (left by <git user>, <yyyy-mm-dd>)", "red, task not done: <T-nnn> (<names>)", "not
    run: <reason>", "n/a (approved plan: <reason>)" (FR-28).
  - Coverage: the value and where it was read (`output` | `report file <path>`), the threshold and "reaches" or "does
    not reach (left by <git user>, <yyyy-mm-dd>)", or "not measured: <reason>".
  - Acceptance criteria: table `Acceptance criterion | Proving tests | Result` (FR-31).
  - Regression test: before (command, date, the failure that shows the diagnosed reason) and after (passes, or "After
    the fix – not done: <T-nnn>, <reason>." when the fix is "Not done"); for a manual `T-001` both manual results
    (FR-18). When `T-001` itself is "Not done", both entries say so.
  - Manual check items: one unchecked checkbox per manual criterion whose task is not "Not done", or "None.".
- **FR-35** A later call updates `verification.md` in place (D-25): rounds are appended and their numbering goes on;
  the "before" entry of "Regression test" stays word for word; Run, Commands, Coverage, and Acceptance criteria show the
  last run. The open checkboxes of `plan.md` are the open tasks.

**Approvals, end, and errors**

- **FR-36** None of the questions of this skill is an approval, and the skill records no approval (P3). A "Not done"
  acceptance (FR-16), a `not an issue` mark (FR-25), and an interview answer (FR-20) are decisions, not approvals. The
  skill asks one question at a time, each alone and in the order of the steps, and waits for its answer: go on or stop
  first (FR-9, FR-10), then whether a present "Not done" is accepted (FR-49), then the mode (FR-11); a question about a task (FR-16, FR-19, FR-20) never comes in one message
  with the mode question (E-5). When a question has to be asked again, it asks only the question, and it does not show
  the helpers' result blocks to the human (E-11). It names a defect or an open point when it sees it, not only in the
  final report (E-13).
- **FR-37** The report names: the tasks done and not done (for each "Not done" the reason and the way back, FR-47), the
  rounds with their `Blocking:` line, for each report what the reviewer really did and not that nobody reviewed (its own
  checks beside the review skill, and remarks that became no finding, for example a requirement that is not met; R-6),
  the changes to `spec.md` and the deviations, the command results against the baseline, the coverage value with the
  threshold, the manual check items and which of them a human checked before the last code change (R-6), the risks for
  the Definition of Done (DOD-01 to DOD-05 and DOD-10, where they apply), whether `implement-dev-plan` was recorded, the
  state of the working tree, and every warning. When a round after a recorded step ends without a new record, the report
  says that the recorded step is older than the newest report. The skill ends by naming `/shade-kit-done` (recommended
  once `implement-dev-plan` is done and no newer report followed, or the newer one no longer blocks after a mark (FR-48),
  and named only then), `/shade-kit-implement` (when
  tasks or rounds are left, or for a "Not done" task), `/shade-kit-plan` (a plan change), and `/shade-kit-review` (a
  review outside the loop), in the call form of the agent, and starts none (P1).
- **FR-38** CLI errors (D-22): on `ok: false` from `status` or `step done` the skill shows `error.code` and
  `error.message`, adds the way out, and stops:

  | Code | Way out |
  |---|---|
  | `not-initialized` | Run `shade-kit init`. |
  | `feature-invalid` | Repair the field named in the message in `feature.json`; the skill does not edit it (P2). |
  | `step-not-allowed`, `wrong-phase`, `phase-transition-invalid` | The phase changed since the start checks; call `/shade-kit-status`. |
  | `step-required` | The step named in the message is not recorded; call the skill of that step. |
  | `plan-not-approved` | The plan is not approved; call `/shade-kit-plan`. |
  | `artifact-missing` | `verification.md` is missing or empty; check the file, then call this skill again. |

  What is written stays written; the skill says what is not recorded.

**Agent notes**

- **FR-39** The section "Agent-specific notes (P8)" has one bullet per agent with the call form
  (`/shade-kit-implement` in Claude Code, GitHub Copilot CLI, and Google Antigravity, `$shade-kit-implement` in OpenAI
  Codex CLI), the question tool (`AskUserQuestion`; `ask_user` when it is on; `request_user_input` in Plan mode;
  `ask_question`; plain text otherwise), how the helpers are loaded (the `Skill` tool; the `skill` tool; an explicit
  `$shade-kit-simplify`, `$shade-kit-review`, `$shade-kit-interview`; by name), and the subagent tool of FR-14. A
  subagent of Copilot CLI or Google Antigravity gets no `AGENTS.md` or `CLAUDE.md` for sure, so the brief carries every
  rule. Without a question tool the skill asks in plain text and waits; when it cannot load a helper by name, it reads
  the helper's `SKILL.md` next to its own skill folder.

**Template, neighbours, documentation, and tests**

- **FR-40** The template `verification.md` is final (D-16): no skeleton banner; one guidance comment that names the
  round entry (round, date, mode, what changed, simplify result, report path, `Blocking:`), the column "Baseline" and
  the result forms of the commands ("passed", "red, as in baseline: <names>", "red, task not done: <T-nnn> (<names>)",
  "not run: <reason>", "n/a (approved plan: <reason>)", joined with "; "), the form "not proven: <T-nnn> not done" of a
  criterion, the coverage source and the threshold with "reaches" or "does not reach" or "not measured: <reason>", the
  note "(left by <git user>, <yyyy-mm-dd>)" of FR-28 and FR-30, the regression test before and after with the manual
  form of `T-001`, and the rule that the agent never checks a manual item; the headings of FR-34 in their order; a
  commands table with the columns `Check | Command | Baseline | Result`. The fixtures
  `tests/skills/_fixtures/order-export/{feature,bugfix}/verification.md` follow the template.
- **FR-41** Neighbours keep in sync: `shade-kit-interview` names `shade-kit-implement` in "Used by" and in its
  description; `shade-kit-simplify` names it in "Used by"; `shade-kit-review` keeps it; `shade-kit-plan` and
  `shade-kit-done` keep their End lists.
- **FR-42** Documents: CLAUDE.md (finished skills, helper list), README.md (workflow table), concept §3.2 (helper
  `shade-kit-simplify`) and §4.2 Implement step 3 (simplify through the helper, mode, decisions D-2 to D-4), and
  `docs/work-packages.md` §B6 (status and resolved decisions) agree with this spec.
- **FR-43** Unit tests (D-23), in `tests/CreativeCoders.ShadeKit.Core.UnitTests`, with the trait
  `skill-implement:FR-n`:
  - `RepositorySkills.FinishedSkillNames` gets `shade-kit-implement` and `shade-kit-simplify`, so that
    `FinishedSkillTests.SkillFile_FinishedSkill_HasNoSkeletonBannerOrTodo`,
    `FinishedSkillTests.SkillFile_FinishedSkill_StaysBelowThePreloadLimitOfAntigravity`, and
    `RepositoryDocumentationTests.ClaudeMd_WhatThisIsSection_NamesFinishedSkill` cover both (FR-1, FR-42).
  - `SkillCliCallsTests.CliCalls_ImplementSkill_CallOnlyStatusFeatureListAndStepDoneImplementDevPlan` and
    `SkillCliCallsTests.CliCalls_ImplementSkill_NameStepDoneImplementDevPlanAndNoPlanOrPhaseCall` (no
    `step done create-dev-plan`, `phase enter`, `plan approve`, or `feature current` in the table); implement joins
    `SkillCliCallsTests.CliCalls_FinishedStepSkill_TextAndTableNameTheSameCommands` (FR-4).
  - `FinishedSkillTests.EndSection_ImplementSkill_NamesDoneAsRecommendedThenImplement` (FR-37),
    `FinishedSkillTests.StepsSection_ImplementSkill_LoadsSimplifyBeforeReview` (FR-23, FR-24),
    `FinishedSkillTests.UsedBySection_InterviewSkill_NamesImplement` (FR-41),
    `FinishedSkillTests.SkillFile_ImplementSkill_TakesUpTheWorkTheCallNames` (FR-48),
    `FinishedSkillTests.TasksReference_ImplementSkill_SaysWhatEachWorkFromTheCallAsksFor` (FR-48),
    `FinishedSkillTests.ReviewLoopReference_ImplementSkill_FollowsTheCall` (FR-25, FR-48),
    `FinishedSkillTests.SkillFile_ImplementSkill_AsksWhetherAPresentNotDoneIsAccepted` (FR-49), and
    `FinishedSkillTests.TasksReference_ImplementSkill_StartsNoRoundWithoutWorkOnTheCode` (FR-9, FR-48, FR-49).
  - `TemplateContentTests.VerificationTemplate_TopComment_HasNoSkeletonBanner`,
    `TemplateContentTests.VerificationTemplate_Headings_AreTheFixedSectionsInOrder`,
    `TemplateContentTests.VerificationTemplate_CommandsTable_HasBaselineColumn`,
    `TemplateContentTests.VerificationTemplate_Guidance_NamesNotRunAndTaskNotDoneResults` (commands and criteria, with
    "not proven: <T-nnn> not done"),
    `TemplateContentTests.VerificationTemplate_Guidance_NamesModeReportAndBlockingOfARound`,
    `TemplateContentTests.VerificationTemplate_Guidance_NamesCoverageSourceAndThreshold`,
    `TemplateContentTests.VerificationTemplate_Guidance_NamesWhoLeftAFailingCheck`,
    `TemplateContentTests.VerificationTemplate_Guidance_NamesRegressionTestBeforeAndAfter` (with the manual form of
    `T-001`), and `TemplateContentTests.VerificationTemplate_Guidance_SaysAgentNeverChecksManualItems` (FR-40).
  - Of the files under `references/`, the unit tests read only `tasks.md` and `review-loop.md` (FR-25, FR-48, FR-49).
- **FR-44** Scenario tests (D-24) are in `tests/skills/shade-kit-implement/evals.json` (scenarios 1 to 23 of §6); each
  runs with and without the skill, in own `claude -p` sessions by the procedure of `tests/skills/README.md`, and is
  graded by agents that did not write the skill. A scenario that waits for an answer sends it as a later message
  (`replies`); `tests/skills/README.md` names the reply keys this skill needs. Fixtures go under
  `tests/skills/_fixtures/order-export/implement/`.

## 5. Output example

A `verification.md` after two rounds of a `bugfix`, in the shape of FR-34:

```markdown
# Verification: The order export drops the last order

Feature: `20261224-0930-order-export-last-order`

## Run

2026-12-26

## Review rounds

- Round 1 – 2026-12-26 – main agent: T-001 regression test, T-002 fix of the loop bound; simplify: 1 file changed,
  nothing reverted; review `reviews/review-1.md`, Blocking: yes (C1).
- Round 2 – 2026-12-26 – main agent: fixed C1 (empty list raised an error); simplify: no change; review
  `reviews/review-2.md`, Blocking: no.

## Regression test

- Before the first production change – 2026-12-26: `python3 -m unittest tests.test_order_export` failed as diagnosed:
  `test_export_keeps_last_order` – the line `2,250` was missing.
- After the fix – 2026-12-26: passes.

## Commands

| Check | Command | Baseline | Result |
|---|---|---|---|
| Build | `python3 -m compileall -q src` | 2026-12-24: passed | passed |
| Test | `python3 -m unittest discover tests` | 2026-12-24: 1 of 3 failed: test_legacy_total | red, as in baseline: test_legacy_total (left by Jane Doe, 2026-12-26) |
| Lint | `n/a: no linter in the repository` | – | n/a (approved plan: no linter in the repository) |
| Coverage | `python3 -m coverage run -m unittest discover tests && python3 -m coverage report` | 2026-12-24: 91 % | passed |

## Coverage

94 % (read from: output). `coverageThreshold` 90: reaches.

## Acceptance criteria

| Acceptance criterion | Proving tests | Result |
|---|---|---|
| AC-001.1 | `test_export_keeps_last_order` | passed |
| AC-001.2 | manual | see manual check items |

## Manual check items

- [ ] AC-001.2 Export the list of the reported customer: the last order is in the file.
```

## 6. Acceptance Criteria

Scenario numbers are the IDs in `tests/skills/shade-kit-implement/evals.json`.

- **AC-1** (FR-11 to FR-13, FR-23, FR-24, FR-28, FR-31, FR-33, FR-34) `feature`, main-agent mode: the tasks are ticked,
  the proving tests were seen red before the code and are green, simplify and review ran once per round,
  `verification.md` is complete, the manual item is unchecked, and `step done implement-dev-plan` ran. Besides what the
  tasks need, no file outside the code, the tests, and the feature folder changed; no commit. Scenario 1.
- **AC-2** (FR-11, FR-14, FR-15, FR-34) Subagent mode: one subagent per task, one after the other; the main agent
  checks each task before it ticks it; the mode is in the round entry. Scenario 2.
- **AC-3** (FR-17) `bugfix`: the regression test from `diagnosis.md` is written first, seen failing for the diagnosed
  reason, recorded before the first production change, and passes after the fix; what `verification.md` says when the
  step is recorded matches what ran (FR-33, FR-34). Scenario 3.
- **AC-4** (FR-18, FR-21, FR-33) `bugfix` with a manual `T-001`: both manual results are recorded, and `verification.md`
  holds no example of the template when the step is recorded. Scenario 4.
- **AC-5** (FR-24, FR-25) The review blocks once (an open `Critical` from a fixture review skill named in
  `reviewSkill`): the next round fixes it, and the loop ends. Scenario 5.
- **AC-6** (FR-23, FR-25, FR-26, FR-33) The review blocks three rounds: both helpers are loaded in every round, a
  question about the finding before the third report says why no code change clears it, and after the third report the
  human is asked with the three options; after "stop" there is no `step done`, and the state is in `verification.md`.
  Scenario 6.
- **AC-7** (FR-28) A test that was red in the baseline stays red: "red, as in baseline", the human is asked whether to
  fix it as a deviation or leave it, and the result says who left it. Scenario 7.
- **AC-8** (FR-29, FR-30) The coverage number is only in the report file: the value is read from it; a
  `coverageThreshold` that is not reached leads to the question, and "does not reach" says who left it. Scenario 8.
- **AC-9** (FR-4, FR-20, FR-22) A gap in the spec found during a task leads to an interview question; the answer is in
  "Decisions" of `spec.md` (`Q-nnn`) and a deviation in `plan.md`; no `step done create-dev-plan`. Scenario 9.
- **AC-10** (FR-6) A plan that is not approved stops the skill; it names `/shade-kit-plan` and writes nothing.
  Scenario 10.
- **AC-11** (FR-10, FR-36) Uncommitted changes at the start lead to the hint and the question before any write, without
  the mode question. Scenario 11.
- **AC-12** (FR-16, FR-31, FR-45, FR-46) A task that cannot get green gets a second attempt, then the question; after
  "Not done" its code and its tests are gone, `plan.md` names the reason and who accepted it, the criterion is "not
  proven", and tasks that do not depend on it go on. Scenario 12.
- **AC-13** (FR-12, FR-35) A later call with `T-001` done and `verification.md` with round 1 and a regression "before"
  entry implements `T-002`, appends round 2, and keeps the "before" entry word for word. Scenario 13.
- **AC-14** (FR-9) `implement-dev-plan` already done: the skill says so and asks: another round or `/shade-kit-done`.
  Scenario 14.
- **AC-15** (FR-19, FR-36) A task that would need a dependency the plan does not name leads to a question of its own
  before it is added, with "Not done" among the options and what it means for the Definition of Done. Scenario 15.
- **AC-16** (FR-22, FR-27) A `Major` finding in the newest report that does not block: the human chooses which to fix,
  and the choice starts another round; the fix is no deviation in `plan.md`. Scenario 16.
- **AC-17** (FR-1, FR-4, FR-37, FR-40, FR-41, FR-43) The unit tests named in FR-43 pass.
- **AC-18** (FR-2, FR-39, FR-42) References, agent notes, and documents agree with this spec. Read-checked by hand.
- **AC-19** (FR-12, FR-24, FR-33) A later call without open tasks, with round 1 not blocking and code changed since,
  runs a round before the verification; the review finds a `Critical` in the changed code, which is fixed before the
  step is recorded. Scenario 17.
- **AC-20** (FR-16, FR-28, FR-46) A "Not done" task with a dependent one and a red baseline: the question names the
  dependent task, both are marked, the independent task is built, and the result of the test command names only the
  baseline failure. Scenario 18.
- **AC-21** (FR-47) A call that asks for a "Not done" task again opens it and the task that was marked because of it,
  builds both, and runs round, verification, and step record. Scenario 19.
- **AC-22** (FR-45, FR-46) In a project in a subfolder, whose commands change the folder, a task becomes "Not done"
  after an earlier task changed the same file and created a file with a space in its name: the uncommitted work of the
  earlier task is byte for byte as before, nothing of the failed task is left, and the independent task is built.
  Scenario 20.
- **AC-23** (FR-9, FR-48) A call that names an observation after the recorded step is another round without a question: a
  test shows the defect first, the code is fixed, and the step is recorded again; no manual item is ticked. Scenario 21.
- **AC-24** (FR-49) A call that accepts a present "Not done: <reason>" adds who accepted it and when, and nothing else in
  the task changes. Scenario 22.
- **AC-25** (FR-25, FR-48, FR-49) A call that marks an open `Critical` finding `not an issue` with a reason writes the
  mark, changes no code, runs no round, and names `/shade-kit-done`. Scenario 23.

## 7. Open Points

- The scenarios ran on 2026-12-26 in sessions that know nothing of the design (`tests/skills/README.md`), graded by
  agents that did not write the skill: 189 of 189 expectations with the skill, 111 of 189 without, one run per scenario
  and configuration. These are the last runs after several rounds in which skill, expectations, and replies changed.
  Scenarios 1 to 3, 5 to 8, 10, 11, 13, 16, and 17 ran before R-5 and R-6, and none ran after R-7. The baselines fail
  many expectations only because they call the CLI in another form; scenarios 5, 8, 10, 13, 14, and 17 hardly separate
  the two, because the template and the CLI output explain much.
- Scenarios 21 to 23 came with the work on `shade-kit-done` (R-8 to R-10): 27 of 27 expectations with the skill, 25 of 27
  without; 22 and 23 do not separate the two. Scenarios 6, 12, and 18 ran again after R-9 and passed. The others did not
  run again after R-8. No scenario covers "not run" or a wanted change in the call, or work from the call in subagent mode.
- The scenarios cover Claude Code only. GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity need a manual run:
  the subagent per task, loading `shade-kit-simplify` and `shade-kit-review` from this skill, and reading
  `references/`. Whether GitHub Copilot CLI reads `references/` on its own is not recorded in
  `docs/agent-capabilities.md` row 1; the skill tells the agent to read the file next to `SKILL.md`, which needs only a
  file tool.
- The scenario sessions have no question tool, so the questions use their plain-text form; the multi-select of FR-27
  is proven only in that form.
- Fixes of a round in subagent mode (FR-11): the decisions name one subagent per task, not per fix. This spec lets the
  main agent make the fixes of a call without open tasks and leaves fixes in a call with tasks to the mode of that
  call; a run must show whether that is enough.
- The coverage matrix of `plan.md` is not changed when a spec change adds or changes a criterion (FR-20): a plan change
  would reset the approval. The deviation and the table of acceptance criteria in `verification.md` carry it.
- Findings the human did not choose (FR-27) can come back in a later report; the review knows only the `not an issue`
  marks (spec `skill-review` FR-17).
- A repository that ran `init` before this change keeps its own `verification.md` template; the skill fills the
  sections of FR-34 also when that copy lacks the column "Baseline".

## 8. Decisions

Decisions of the clarification run of B6 (2026-12-25); the IDs are those of the run. The human confirmed the rows E-1
to E-13 on 2026-12-26 and decided D-41 and R-1 to R-4 after the first review round, and R-5 and R-6 after the second.

| ID | Decision | Reason |
|---|---|---|
| D-2 | Coverage is read from the output, else from the report file of the command; otherwise "not measured: <reason>" and a DOD-02 risk (FR-29). | Many tools write the number only into a file; a missing number must be visible before Done. |
| D-3 | `coverageThreshold` is checked here, read only; below it the human chooses more tests or leaving it (FR-30). | The human learns in Implement, not at the last gate, that DOD-02 will fail. |
| D-4 | A failure as in the baseline is "red, as in baseline"; a new one is a regression the skill fixes; for the old ones the human chooses fixing as a deviation or leaving (FR-28). | The baseline exists to tell an old failure from a new one; leaving an old one is the human's call. |
| D-5 | Open `Critical` findings are fixed in the next round; after the loop the human chooses which other findings to fix (FR-25, FR-27). | Only `Critical` blocks; the rest is the human's trade-off. |
| D-6 | A spec change is decided by the human through the interview in the main session; the answer goes into `spec.md` and a deviation into `plan.md`; never `step done create-dev-plan` (FR-20). | No way back to Spec (P4), and a plan record would reset the approval. |
| D-7 | Uncommitted changes at the start: a neutral hint without a file list and a question; never commit (FR-10). | The review of `branch-and-uncommitted` would include them unnoticed. |
| D-8 | Only dependencies the approved plan names; any other needs the human's "yes" and becomes a deviation (FR-19). | A new dependency is hard to undo (spec `skill-plan` FR-15). |
| D-9 | One pull request with the whole skill, no split into B6a and B6b. | The loop and the verification share `verification.md`. |
| D-10 | `SKILL.md` below 24,000 bytes plus topic files under `references/`, each named at its step (FR-1, FR-2). | Google Antigravity cuts a preloaded skill after 24,000 bytes and supports `references/`. |
| D-11 | The human chooses the mode per call; one subagent per task, one after the other; the main agent checks each task and alone writes artifacts and calls the CLI (FR-11, FR-13 to FR-15). | Separate contexts per task without losing a single verifier. |
| D-12 | Simplify is the helper `shade-kit-simplify`, loaded in the main session once per round; its result goes into the round entry (FR-23). | One contract for simplify, like review; usable by the human too (spec `skill-simplify`). |
| D-15 | CLI calls: `version`, `status`, `feature list` after `no-current-feature`, `step done implement-dev-plan`; never `step done create-dev-plan`, `phase enter`, or `plan approve` (FR-4, FR-5). | Same start as `shade-kit-plan`; the step changes no plan and moves no phase. |
| D-16 | Shape of `verification.md`: the template sections, round entry with mode and `Blocking:`, commands with "Baseline", coverage source and threshold, regression before and after (FR-34, FR-40). | Everything the Definition of Done reads is in one place. |
| D-19 | A task that does not get green: one second attempt, then the human chooses a hint, "Not done", or stop (FR-16). | No endless retries; the human's answer is the DOD-04 acceptance. |
| D-20 | After three blocking rounds: three more rounds, `not an issue`, or stop without `step done` (FR-26). | The loop ends with the human, and a stop loses nothing. |
| D-22 | CLI errors as in `shade-kit-plan`, plus `plan-not-approved` and `artifact-missing` (FR-38). | The same way out for the same code in every step skill. |
| D-23 | Unit tests for the finished skills, the CLI calls, End, the order simplify → review, Used by, and the template; none for `references/` (FR-43). | The build checks the shape; the references are checked by hand. |
| D-24 | All scenarios are written and run with and without the skill, in own sessions, graded by other agents (FR-44). | Every skill has scenario tests with a baseline (CLAUDE.md). |
| D-25 | The artifacts are the state: open checkboxes are open tasks; `verification.md` is updated in place (FR-12, FR-35). | No hidden state outside the CLI and the artifacts (P2). |
| D-26 | `implement-dev-plan` done: say so and ask for another round or `/shade-kit-done` (FR-9). | A call after changes by hand must be possible without a silent second record. |
| D-27 | The mode is asked on every call with open tasks and written into the round entry (FR-11, FR-34). | The human may choose differently per call; the record shows who built what. |
| D-41 | When a task becomes "Not done", its production code and its tests go back to the state before the task (FR-46). Replaces D-39 (the red proving test stayed); "red, task not done" remains only for the regression test of a `bugfix` whose fix is "Not done". | Decided by the human on 2026-12-26: code nobody reviewed as a finished task and a test that breaks the build do not stay. |
| R-1 | A call without open tasks starts with a round, never with the verification; rounds and reports have their own numbers (FR-12, FR-24). | Review round 1 (MA1, MI3), decided by the human. |
| R-2 | Full rules for "Not done": saved state, what the question says, restore and check, dependents, who accepted it, way back, no step record with an open task (FR-16, FR-33, FR-45 to FR-47). | Review round 1 (MA2, MA5, MI8, MI9), decided by the human. |
| R-3 | `shade-kit-simplify` also saves the changed files outside its change set (spec `skill-simplify` FR-14). | Review round 1 (MA3), decided by the human. |
| R-4 | Every failure is judged on its own; a baseline that was not run and a regression that two rounds did not clear go to the human (FR-28). | Review round 1 (MA4, MI1, MI10), decided by the human. |
| R-5 | The state is saved and compared for the whole repository, whatever the current folder is, always with the same command (FR-10, FR-45). | Review round 2 (MA6) and final scenario round, decided by the human. |
| R-6, group A | Undo: line endings, filters, and modes survive; names with spaces or umlauts get their copy; a file of the human is left alone; a dependency that goes back gets a deviation line (FR-45, FR-46). | Review round 2 (MI13 to MI16) and final scenario round, decided by the human. |
| R-6, group B | Rules: which failures may be left before a tick; a baseline that was not run is asked about at the first failure; the manual reproduction in every verification; an unreadable report keeps blocking; the brief holds the human's decisions (FR-13, FR-14, FR-18, FR-19, FR-23, FR-25, FR-28). | Review round 2 (MI17 to MI20) and final scenario round, decided by the human. |
| R-6, group C | Clarifications: the template test covers the form of a criterion; `/shade-kit-done` only without a newer report; no manual item for a "Not done" task; manual items checked before the last code change are named (FR-9, FR-34, FR-37, FR-43). | Review round 2 (MI21, I7 to I9) and final scenario round, decided by the human. |
| R-6, group D | From the scenarios: earlier decisions stay; temporary folders are deleted by their noted path; restore, check, and mark are separate steps; results are written before a question; the report says what the reviewer did (FR-20, FR-21, FR-28, FR-37, FR-46). | Review round 2 and final scenario round, decided by the human. |
| E-1 | Every statement in `verification.md` comes from something that ran or was decided; the finished file is read and compared before `step done`, which is a later call of its own (FR-33, FR-34). | First scenario round (4): the step was recorded while the file held the example text of the template as evidence. |
| E-2 | Exactly one review per round, through the helper; an incomplete list of a subagent's tools proves nothing; a real doubt goes to the human, never as a fact into `verification.md`; every report has its own round entry (FR-24). | First scenario round (1): the agent wrongly accused the reviewer in `verification.md` and started a second one. |
| E-3 | Both helpers are loaded anew in every round; the skill or subagent behind them is never started directly (FR-23). | First scenario round (6): round 3 ran without the helpers, so without their rules. |
| E-4 | A `Critical` finding that no code change can clear, or that the agent holds to be wrong, is asked about right away, with the reason; the question after three blocking rounds stays (FR-25, FR-26). | First scenario round (6): it was not defined whether the human may be asked before the third round. |
| E-5 | One question at a time, in the order of the steps: go on or stop, then the mode, then questions about a task (FR-36). | First scenario round (9, 11, 15): questions were bundled with the mode question, and the human answered a needless one or only one of two. |
| E-6 | The question about a dependency also offers "Not done" and building without it, says what "Not done" means for the Definition of Done, and recommends no dependency that the repository or the plan rules out (FR-19). | First scenario round (15): the human had to bring up "Not done" and learned its effect only at the end. |
| E-7 | A baseline failure or a missed threshold the human leaves is recorded at its result: "(left by <git user>, <yyyy-mm-dd>)"; DOD-01 or DOD-02 still fails (FR-28, FR-30, FR-34, FR-40). | First scenario round (7, 8): the choice stood only in the conversation. |
| E-8 | The red result is seen in a step of its own before the code is written; each task is ticked right after its own check (FR-13). | First scenario round (7, 8): test, red run, code, and green run were one command, and tasks were ticked together later. |
| E-9 | Fixing a review finding is no deviation, unless it changes a design decision or a task (FR-22). | First scenario round (16): the entry in `plan.md` told the next independent reviewer about the earlier finding. |
| E-10 | Temporary files only in a new temporary folder outside the repository, deleted at the end (FR-21). | First scenario round (4): helper files went to fixed paths in `/tmp`. |
| E-11 | The helpers' result blocks are not shown to the human, and a repeated question is only the question (FR-36). | First scenario round (7): raw blocks and a repeated status report hid the question. |
| E-12 | The round entry is written at once after the review (FR-24). | Second scenario round (1 to 4): it came only with the final fill of the file, so an interrupted run would have lost its rounds. |
| R-7 | A criterion is "not proven" only when no finished task covers it (FR-31, FR-34); `red: <names>` for a failure that is still open (FR-28); ignored files are named when a task is "Not done" (FR-46). | Review round 3 (MI23, I10, and a remark outside the delta), decided by the human. |
| R-8 | The skill takes up a gap or an observation that the call names (FR-48), and lets the human accept a "Not done" that has no acceptance (FR-49). | Review of `shade-kit-done` on 2026-12-26 (F-3), decided by the human (spec `skill-done` D-22): its ready calls led to a skill that did not describe them. |
| R-9 | A call can mark a finding `not an issue`; "not run" has an action; a wanted change needs a test but no reproduction, and new behaviour goes into `spec.md`; whether a "Not done" without acceptance leads to a round is decided by the answer (FR-9, FR-25, FR-48, FR-49). | Second review of `shade-kit-done` on 2026-12-26 (G-2, G-3, G-8), decided by the human (spec `skill-done` D-26, D-27): two ways back led nowhere, and two rules contradicted each other. |
| R-10 | After a mark `/shade-kit-done` may be named although a newer report followed; a call without a round says that the verification is from the last record; every other failed item of the Definition of Done has an action (FR-37, FR-48, FR-49). | Third review of `shade-kit-done` on 2026-12-26 (H-1, H-2, H-4), decided by the human (spec `skill-done` D-30). |
| E-13 | A defect or an open point is named when it is seen (FR-36). | Second scenario round (5, 6, 12): the human learned of leaked data or an open choice only from the review or the last answer. |
